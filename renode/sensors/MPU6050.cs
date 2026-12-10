using System;
using Antmicro.Renode.Peripherals.I2C;

namespace Antmicro.Renode.Peripherals.Sensors
{
    public sealed class MPU6050 : II2CPeripheral
    {
        public MPU6050() { Reset(); }

        // Simulated orientation at rest: +1 g on Z. Adjust from the Monitor.
        public double AccelXG { get; set; }
        public double AccelYG { get; set; }
        public double AccelZG { get; set; } = 1;
        public double GyroXDps { get; set; }
        public double GyroYDps { get; set; }
        public double GyroZDps { get; set; }
        public double TemperatureC { get; set; } = 25;

        public void Reset()
        {
            Array.Clear(registers, 0, registers.Length);
            registers[PowerManagement] = 0x40;
            pointer = 0;
        }

        public void FinishTransmission() { } // Keep the pointer across STOP.

        public void Write(byte[] data)
        {
            if(data.Length == 0) return;
            pointer = data[0];
            for(int i = 1; i < data.Length; ++i)
            {
                byte address = pointer++;
                if(address == PowerManagement && (data[i] & 0x80) != 0)
                {
                    Reset();
                }
                else if(address == PowerManagement || (address >= 0x19 && address <= 0x1C))
                {
                    registers[address] = data[i];
                }
            }
        }

        public byte[] Read(int count = 1)
        {
            var result = new byte[count];
            for(int i = 0; i < count; ++i)
            {
                byte address = pointer++;
                if(address == 0x75) result[i] = 0x68;
                else if(address >= 0x3B && address <= 0x48) result[i] = MotionByte(address - 0x3B);
                else result[i] = registers[address];
            }
            return result;
        }

        private byte MotionByte(int offset)
        {
            if((registers[PowerManagement] & 0x40) != 0) return 0;
            double accelScale = 16384 >> ((registers[0x1C] >> 3) & 3);
            double gyroScale = gyroSensitivity[(registers[0x1B] >> 3) & 3];
            double value;
            switch(offset / 2)
            {
                case 0: value = AccelXG * accelScale; break;
                case 1: value = AccelYG * accelScale; break;
                case 2: value = AccelZG * accelScale; break;
                case 3: value = (registers[PowerManagement] & 8) == 0 ? (TemperatureC - 36.53) * 340 : 0; break;
                case 4: value = GyroXDps * gyroScale; break;
                case 5: value = GyroYDps * gyroScale; break;
                default: value = GyroZDps * gyroScale; break;
            }
            int raw = (int)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(value)));
            return (byte)((offset & 1) == 0 ? raw >> 8 : raw);
        }

        private const byte PowerManagement = 0x6B;
        private byte pointer;
        private readonly byte[] registers = new byte[256];
        private static readonly double[] gyroSensitivity = { 131.0, 65.5, 32.8, 16.4 };
    }
}
