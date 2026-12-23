using System;
using BrickController2.PlatformServices.Haptics;
using CoreFoundation;
using CoreHaptics;
using UIKit;

namespace BrickController2.iOS.PlatformServices.Haptics
{
    public class HapticService : IHapticService
    {
        private UIImpactFeedbackGenerator? _generator;

        public bool IsSupported { get; } =
            OperatingSystem.IsIOSVersionAtLeast(13) && CHHapticEngine.GetHardwareCapabilities().SupportsHaptics;

        // The length of an impact is fixed on iOS, so the duration is not used
        public void Vibrate(float intensity, TimeSpan duration)
        {
            if (!IsSupported)
            {
                return;
            }

            DispatchQueue.MainQueue.DispatchAsync(() =>
            {
                if (OperatingSystem.IsIOSVersionAtLeast(13))
                {
                    _generator ??= new UIImpactFeedbackGenerator(UIImpactFeedbackStyle.Heavy);
                    _generator.ImpactOccurred(intensity);
                    _generator.Prepare();
                }
            });
        }

        public void Cancel()
        {
        }
    }
}
