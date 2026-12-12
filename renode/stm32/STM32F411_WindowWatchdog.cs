using Antmicro.Renode.Core;
using Antmicro.Renode.Peripherals.Bus;
using Antmicro.Renode.Time;

namespace Antmicro.Renode.Peripherals.Timers
{
    // RM0383 chapter 16. The platform supplies the fixed APB1 clock.
    [AllowedTranslations(AllowedTranslation.ByteToDoubleWord | AllowedTranslation.WordToDoubleWord)]
    public sealed class STM32F411_WindowWatchdog : IDoubleWordPeripheral, IKnownSize
    {
        public STM32F411_WindowWatchdog(IMachine machine, ulong frequency)
        {
            this.machine = machine;
            IRQ = new GPIO();
            divider = new LimitTimer(machine.ClockSource, frequency, this, "watchdog clock",
                limit: ClockDivider, direction: Direction.Ascending, eventEnabled: true);
            divider.LimitReached += Tick;
            Reset();
        }

        public GPIO IRQ { get; }

        public long Size => 0x400;

        public void Reset()
        {
            divider.Reset();
            counter = CounterMask;
            configuration = CounterMask;
            earlyWakeup = false;
            IRQ.Unset();
        }

        public uint ReadDoubleWord(long offset)
        {
            switch(offset)
            {
                case 0x0:
                    return counter | (divider.Enabled ? Enable : 0);
                case 0x4:
                    return configuration;
                case 0x8:
                    return earlyWakeup ? 1u : 0u;
                default:
                    return 0;
            }
        }

        public void WriteDoubleWord(long offset, uint value)
        {
            switch(offset)
            {
                case 0x0:
                    Refresh(value);
                    break;
                case 0x4:
                    configuration = (value & 0x3FF) | (configuration & EarlyWakeupEnable);
                    divider.Limit = ClockDivider << (int)((configuration >> 7) & 3);
                    UpdateInterrupt();
                    break;
                case 0x8:
                    earlyWakeup &= (value & 1) != 0;
                    UpdateInterrupt();
                    break;
            }
        }

        private void Refresh(uint value)
        {
            var next = value & CounterMask;
            if((divider.Enabled && counter > (configuration & CounterMask))
                || ((divider.Enabled || (value & Enable) != 0) && next < EarlyWakeupCount))
            {
                RequestReset();
                return;
            }
            counter = next;
            divider.Enabled |= (value & Enable) != 0;
        }

        private void Tick()
        {
            --counter;
            if(counter < EarlyWakeupCount)
            {
                RequestReset();
            }
            else if(counter == EarlyWakeupCount)
            {
                earlyWakeup = true;
                UpdateInterrupt();
            }
        }

        private void RequestReset()
        {
            divider.Enabled = false;
            // The shared RCC model does not track reset causes.
            machine.RequestReset();
        }

        private void UpdateInterrupt()
        {
            IRQ.Set(earlyWakeup && (configuration & EarlyWakeupEnable) != 0);
        }

        private readonly IMachine machine;
        private readonly LimitTimer divider;
        private uint counter;
        private uint configuration;
        private bool earlyWakeup;

        private const ulong ClockDivider = 4096;
        private const uint CounterMask = 0x7F;
        private const uint Enable = 0x80;
        private const uint EarlyWakeupCount = 0x40;
        private const uint EarlyWakeupEnable = 0x200;
    }
}
