using System;
using Android.Content;
using Android.Media;
using Android.OS;
using BrickController2.PlatformServices.Haptics;

namespace BrickController2.Droid.PlatformServices.Haptics
{
    public class HapticService : IHapticService
    {
        // Vibration motors do not start to move below this amplitude
        private const int MinAmplitude = 30;
        private const int MaxAmplitude = 255;
        private const int MinDurationMs = 10;

        private readonly Vibrator? _vibrator;
        private readonly AudioAttributes? _audioAttributes;

        public HapticService(Context context)
        {
            var vibrator = OperatingSystem.IsAndroidVersionAtLeast(31) ?
                ((VibratorManager?)context.GetSystemService(Context.VibratorManagerService))?.DefaultVibrator :
#pragma warning disable CA1422 // Replaced by VibratorManager in API 31
                (Vibrator?)context.GetSystemService(Context.VibratorService);
#pragma warning restore CA1422

            if (vibrator is not null && vibrator.HasVibrator)
            {
                _vibrator = vibrator;

                // Without the game usage the system treats it as touch feedback, which users often turn off
                _audioAttributes = new AudioAttributes.Builder()
                    .SetUsage(AudioUsageKind.Game)!
                    .SetContentType(AudioContentType.Sonification)!
                    .Build();
            }
        }

        public bool IsSupported => _vibrator is not null;

        public void Vibrate(float intensity, TimeSpan duration)
        {
            if (_vibrator is null)
            {
                return;
            }

            var durationMs = (long)duration.TotalMilliseconds;

#pragma warning disable CA1422 // The AudioAttributes overloads are the ones available on every supported API level
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var hasAmplitudeControl = _vibrator.HasAmplitudeControl;
                var amplitude = hasAmplitudeControl ?
                    MinAmplitude + (int)(intensity * (MaxAmplitude - MinAmplitude)) :
                    VibrationEffect.DefaultAmplitude;

                var effect = VibrationEffect.CreateOneShot(
                    hasAmplitudeControl ? durationMs : ScaleDuration(durationMs, intensity),
                    amplitude);

                _vibrator.Vibrate(effect, _audioAttributes);
            }
            else
            {
                _vibrator.Vibrate(ScaleDuration(durationMs, intensity), _audioAttributes);
            }
#pragma warning restore CA1422
        }

        public void Cancel()
        {
            _vibrator?.Cancel();
        }

        private static long ScaleDuration(long durationMs, float intensity)
        {
            return Math.Max(MinDurationMs, (long)(durationMs * intensity));
        }
    }
}
