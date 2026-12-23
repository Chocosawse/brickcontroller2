using System.Collections.Generic;

namespace BrickController2.PlatformServices.Haptics
{
    public interface IHapticService
    {
        bool IsSupported { get; }

        /// <summary>Plays a series of pulses, replacing the vibration in progress.</summary>
        void Play(IReadOnlyList<HapticTick> ticks);

        void Cancel();
    }
}
