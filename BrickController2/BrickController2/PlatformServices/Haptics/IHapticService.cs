using System.Collections.Generic;

namespace BrickController2.PlatformServices.Haptics
{
    public interface IHapticService
    {
        bool IsSupported { get; }

        /// <summary>Plays a single sharp pulse, replacing the vibration in progress.</summary>
        /// <param name="strength">Strength in the range of (0..1]</param>
        void PlayImpact(float strength);

        /// <summary>Plays a series of ticks, replacing the vibration in progress.</summary>
        void PlayTexture(IReadOnlyList<HapticTick> ticks);

        void Cancel();
    }
}
