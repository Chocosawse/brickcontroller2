using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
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
        private const int MinDurationMs = 5;
        private const int ImpactDurationMs = 25;

        private readonly Vibrator? _vibrator;
        private readonly AudioAttributes? _audioAttributes;
        private readonly bool _isClickSupported;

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
                _isClickSupported = OperatingSystem.IsAndroidVersionAtLeast(30) &&
                    vibrator.AreAllPrimitivesSupported((int)VibrationEffectCompositionPrimitive.Click);

                // Without the game usage the system treats it as touch feedback, which users often turn off
                _audioAttributes = new AudioAttributes.Builder()
                    .SetUsage(AudioUsageKind.Game)!
                    .SetContentType(AudioContentType.Sonification)!
                    .Build();
            }
        }

        public bool IsSupported => _vibrator is not null;

        public void PlayImpact(float strength)
        {
            if (_vibrator is null)
            {
                return;
            }

            if (_isClickSupported && OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var click = VibrationEffect.StartComposition()
                    .AddPrimitive((int)VibrationEffectCompositionPrimitive.Click, strength)!
                    .Compose();
                Vibrate(click);
                return;
            }

            PlayTexture(new[] { new HapticTick(ImpactDurationMs, 0, strength) });
        }

        public void PlayTexture(IReadOnlyList<HapticTick> ticks)
        {
            if (_vibrator is null)
            {
                return;
            }

            // Pattern of pause and vibration lengths, starting with a pause
            var timings = new long[ticks.Count * 2];
            var amplitudes = new int[ticks.Count * 2];
            var hasAmplitudeControl = OperatingSystem.IsAndroidVersionAtLeast(26) && _vibrator.HasAmplitudeControl;
            var pause = 0;

            for (var i = 0; i < ticks.Count; i++)
            {
                var tick = ticks[i];
                var duration = hasAmplitudeControl ? tick.DurationMs : Math.Max(MinDurationMs, (int)(tick.DurationMs * tick.Strength));

                timings[2 * i] = pause;
                timings[2 * i + 1] = duration;
                amplitudes[2 * i + 1] = MinAmplitude + (int)(tick.Strength * (MaxAmplitude - MinAmplitude));
                pause = tick.PauseMs + tick.DurationMs - duration;
            }

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                Vibrate(hasAmplitudeControl ?
                    VibrationEffect.CreateWaveform(timings, amplitudes, -1) :
                    VibrationEffect.CreateWaveform(timings, -1));
            }
            else
            {
#pragma warning disable CA1422 // Replaced by VibrationEffect in API 26
                _vibrator.Vibrate(timings, -1, _audioAttributes);
#pragma warning restore CA1422
            }
        }

        public void Cancel()
        {
            _vibrator?.Cancel();
        }

        [SupportedOSPlatform("android26.0")]
        private void Vibrate(VibrationEffect? effect)
        {
#pragma warning disable CA1422 // The AudioAttributes overload is the one available on every supported API level
            _vibrator!.Vibrate(effect, _audioAttributes);
#pragma warning restore CA1422
        }
    }
}
