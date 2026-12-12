using System;
using System.Collections.Generic;

using Antmicro.Renode.Core;
using Antmicro.Renode.Peripherals.I2C;
using Antmicro.Renode.Peripherals.Timers;
using Antmicro.Renode.Time;

namespace Antmicro.Renode.Peripherals.Sensors
{
    // RM-MPU-6000A-00 rev. 4.2. Inputs are ideal sensor readings. The DLPF
    // setting affects the sample clock only. DMP, self-test response, motion
    // detection, FSYNC and the auxiliary I2C bus are outside this model.
    public sealed class MPU6050 : II2CPeripheral
    {
        public MPU6050(IMachine machine)
        {
            Interrupt = new GPIO();
            sampleTimer = new LimitTimer(machine.ClockSource, 8000, this, "samples",
                limit: 1, direction: Direction.Ascending, eventEnabled: true);
            interruptTimer = new LimitTimer(machine.ClockSource, 1000000, this, "interrupt pulse",
                limit: 50, direction: Direction.Ascending, workMode: WorkMode.OneShot, eventEnabled: true);
            sampleTimer.LimitReached += Sample;
            interruptTimer.LimitReached += UpdateInterrupt;
            Reset();
        }

        public GPIO Interrupt { get; }

        public double AccelXG { get; set; }
        public double AccelYG { get; set; }
        public double AccelZG { get; set; } = 1;
        public double GyroXDps { get; set; }
        public double GyroYDps { get; set; }
        public double GyroZDps { get; set; }
        public double TemperatureC { get; set; } = 25;

        public void Reset()
        {
            sampleTimer.Reset();
            interruptTimer.Reset();
            Array.Clear(registers, 0, registers.Length);
            Array.Clear(readSample, 0, readSample.Length);
            registers[PowerManagement1] = Sleep;
            registers[WhoAmI] = 0x68; // AD0 changes the bus address only.
            ResetFifo();
            pointer = 0;
            readingSample = false;
            UpdateInterrupt();
        }

        public void FinishTransmission()
        {
            readingSample = false;
        }

        public void Write(byte[] data)
        {
            if(data.Length == 0)
            {
                return;
            }
            readingSample = false;
            pointer = data[0];
            for(var i = 1; i < data.Length; i++)
            {
                var address = NextAddress();
                if(address == PowerManagement1 && (data[i] & 0x80) != 0)
                {
                    Reset();
                    break;
                }
                WriteRegister(address, data[i]);
            }
        }

        public byte[] Read(int count = 1)
        {
            var data = new byte[count];
            if(count > 0 && !readingSample)
            {
                Array.Copy(registers, AccelData, readSample, 0, readSample.Length);
                readingSample = true;
            }

            for(var i = 0; i < count; i++)
            {
                var address = NextAddress();
                data[i] = ReadRegister(address);
                if(address == InterruptStatus || (registers[InterruptConfig] & 0x10) != 0)
                {
                    registers[InterruptStatus] = 0;
                    UpdateInterrupt();
                }
            }
            return data;
        }

        private byte NextAddress()
        {
            var address = pointer;
            if(address != FifoData)
            {
                pointer++;
            }
            return address;
        }

        private byte ReadRegister(byte address)
        {
            if(address >= AccelData && address < AccelData + readSample.Length)
            {
                return readSample[address - AccelData];
            }

            switch(address)
            {
                case FifoCountHigh:
                    fifoCount = fifo.Count;
                    return (byte)(fifoCount >> 8);
                case FifoCountLow:
                    return (byte)fifoCount;
                case FifoData:
                    if(fifo.Count > 0)
                    {
                        lastFifoByte = fifo.Dequeue();
                    }
                    return lastFifoByte;
                default:
                    return registers[address];
            }
        }

        private void WriteRegister(byte address, byte value)
        {
            switch(address)
            {
                case SampleRateDivider:
                    registers[address] = value;
                    UpdateSampleTimer();
                    break;
                case Config:
                    registers[address] = (byte)(value & 0x3F);
                    UpdateSampleTimer();
                    break;
                case GyroConfig:
                    registers[address] = (byte)(value & 0xF8);
                    break;
                case AccelConfig:
                case FifoSources:
                    registers[address] = value;
                    break;
                case InterruptConfig:
                    registers[address] = (byte)(value & 0xFE);
                    UpdateInterrupt();
                    break;
                case InterruptEnable:
                    registers[address] = (byte)(value & 0x19);
                    UpdateInterrupt();
                    break;
                case SignalPathReset:
                    // Self-clearing. Idealized signal paths have no filter state.
                    break;
                case UserControl:
                    registers[address] = (byte)(value & 0x60);
                    if((value & 0x44) == 0x04)
                    {
                        ResetFifo();
                    }
                    if((value & 1) != 0)
                    {
                        Array.Clear(registers, AccelData, readSample.Length);
                    }
                    break;
                case PowerManagement1:
                    registers[address] = (byte)(value & 0x6F);
                    UpdateSampleTimer();
                    break;
                case PowerManagement2:
                    registers[address] = value;
                    UpdateSampleTimer();
                    break;
                case FifoData:
                    PushFifo(value);
                    break;
            }
        }

        private void UpdateSampleTimer()
        {
            var power = registers[PowerManagement1];
            var filter = registers[Config] & 7;
            sampleTimer.Enabled = false;
            sampleTimer.Limit = (power & Cycle) != 0
                ? wakePeriods[registers[PowerManagement2] >> 6]
                : (ulong)(registers[SampleRateDivider] + 1) * (filter == 0 || filter == 7 ? 1UL : 8UL);
            sampleTimer.Value = 0;
            sampleTimer.Enabled = (power & Sleep) == 0 && (power & 7) != 7;
            accelTicks = 0;
        }

        private void Sample()
        {
            var accelScale = 16384 >> ((registers[AccelConfig] >> 3) & 3);
            var gyroScale = gyroSensitivity[(registers[GyroConfig] >> 3) & 3];
            var standby = registers[PowerManagement2];
            var power = registers[PowerManagement1];
            accelTicks += sampleTimer.Limit;
            if(accelTicks >= 8)
            {
                StoreSample(AccelData, AccelXG * accelScale, (standby & 0x20) == 0);
                StoreSample(AccelData + 2, AccelYG * accelScale, (standby & 0x10) == 0);
                StoreSample(AccelData + 4, AccelZG * accelScale, (standby & 0x08) == 0);
                accelTicks %= 8;
            }

            if((power & Cycle) == 0)
            {
                StoreSample(TemperatureData, (TemperatureC - 36.53) * 340, (power & 8) == 0);
                StoreSample(GyroData, GyroXDps * gyroScale, (standby & 4) == 0);
                StoreSample(GyroData + 2, GyroYDps * gyroScale, (standby & 2) == 0);
                StoreSample(GyroData + 4, GyroZDps * gyroScale, (standby & 1) == 0);
            }

            if((registers[UserControl] & 0x40) != 0)
            {
                StoreFifoSample();
            }
            RaiseInterrupt(DataReady);
        }

        private void StoreSample(int address, double value, bool enabled)
        {
            if(enabled)
            {
                var raw = (short)Math.Clamp(Math.Round(value), short.MinValue, short.MaxValue);
                registers[address] = (byte)(raw >> 8);
                registers[address + 1] = (byte)raw;
            }
        }

        private void StoreFifoSample()
        {
            var sources = registers[FifoSources];
            CopyFifoBytes(AccelData, 6, (sources & 0x08) != 0);
            CopyFifoBytes(TemperatureData, 2, (sources & 0x80) != 0);
            CopyFifoBytes(GyroData, 2, (sources & 0x40) != 0);
            CopyFifoBytes(GyroData + 2, 2, (sources & 0x20) != 0);
            CopyFifoBytes(GyroData + 4, 2, (sources & 0x10) != 0);
        }

        private void CopyFifoBytes(int address, int count, bool enabled)
        {
            if(!enabled)
            {
                return;
            }
            for(var i = 0; i < count; i++)
            {
                PushFifo(registers[address + i]);
            }
        }

        private void PushFifo(byte value)
        {
            if(fifo.Count == FifoCapacity)
            {
                fifo.Dequeue();
                RaiseInterrupt(FifoOverflow);
            }
            fifo.Enqueue(value);
        }

        private void ResetFifo()
        {
            fifo.Clear();
            fifoCount = 0;
            lastFifoByte = 0;
        }

        private void RaiseInterrupt(byte source)
        {
            registers[InterruptStatus] |= source;
            if((registers[InterruptEnable] & source) != 0 && (registers[InterruptConfig] & 0x20) == 0)
            {
                interruptTimer.Value = 0;
                interruptTimer.Enabled = true;
            }
            UpdateInterrupt();
        }

        private void UpdateInterrupt()
        {
            var config = registers[InterruptConfig];
            var pending = (config & 0x20) != 0
                ? (registers[InterruptStatus] & registers[InterruptEnable]) != 0
                : interruptTimer.Enabled && interruptTimer.Value < interruptTimer.Limit;
            Interrupt.Set(pending ^ ((config & 0x80) != 0));
        }

        private readonly byte[] registers = new byte[256];
        private readonly byte[] readSample = new byte[14];
        private readonly Queue<byte> fifo = new Queue<byte>(FifoCapacity);
        private readonly LimitTimer sampleTimer;
        private readonly LimitTimer interruptTimer;
        private byte pointer;
        private byte lastFifoByte;
        private int fifoCount;
        private bool readingSample;
        private ulong accelTicks;

        private static readonly double[] gyroSensitivity = { 131, 65.5, 32.8, 16.4 };
        private static readonly ulong[] wakePeriods = { 6400, 1600, 400, 200 };
        private const int FifoCapacity = 1024;
        private const byte DataReady = 0x01;
        private const byte FifoOverflow = 0x10;
        private const byte Cycle = 0x20;
        private const byte Sleep = 0x40;
        private const byte SampleRateDivider = 0x19;
        private const byte Config = 0x1A;
        private const byte GyroConfig = 0x1B;
        private const byte AccelConfig = 0x1C;
        private const byte FifoSources = 0x23;
        private const byte InterruptConfig = 0x37;
        private const byte InterruptEnable = 0x38;
        private const byte InterruptStatus = 0x3A;
        private const byte AccelData = 0x3B;
        private const byte TemperatureData = 0x41;
        private const byte GyroData = 0x43;
        private const byte SignalPathReset = 0x68;
        private const byte UserControl = 0x6A;
        private const byte PowerManagement1 = 0x6B;
        private const byte PowerManagement2 = 0x6C;
        private const byte FifoCountHigh = 0x72;
        private const byte FifoCountLow = 0x73;
        private const byte FifoData = 0x74;
        private const byte WhoAmI = 0x75;
    }
}
