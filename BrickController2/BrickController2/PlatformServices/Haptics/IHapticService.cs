using System;

namespace BrickController2.PlatformServices.Haptics
{
    public interface IHapticService
    {
        bool IsSupported { get; }

        /// <summary>Starts a vibration, replacing the one in progress.</summary>
        /// <param name="intensity">Strength in the range of (0..1]</param>
        void Vibrate(float intensity, TimeSpan duration);

        void Cancel();
    }
}
