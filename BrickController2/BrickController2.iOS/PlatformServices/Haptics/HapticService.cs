using System;
using System.Collections.Generic;
using System.Linq;
using BrickController2.PlatformServices.Haptics;
using CoreFoundation;
using CoreHaptics;
using Foundation;

namespace BrickController2.iOS.PlatformServices.Haptics
{
    public class HapticService : IHapticService
    {
        private const float ImpactSharpness = 1.0f;
        private const float TextureSharpness = 0.6f;

        private CHHapticEngine? _engine;
        private ICHHapticPatternPlayer? _player;

        public bool IsSupported { get; } =
            OperatingSystem.IsIOSVersionAtLeast(13) && CHHapticEngine.GetHardwareCapabilities().SupportsHaptics;

        public void PlayImpact(float strength)
        {
            Play(new[] { new HapticTick(0, 0, strength) }, ImpactSharpness);
        }

        public void PlayTexture(IReadOnlyList<HapticTick> ticks)
        {
            Play(ticks, TextureSharpness);
        }

        public void Cancel()
        {
            DispatchQueue.MainQueue.DispatchAsync(StopPlayer);
        }

        private void Play(IReadOnlyList<HapticTick> ticks, float sharpness)
        {
            if (!IsSupported)
            {
                return;
            }

            DispatchQueue.MainQueue.DispatchAsync(() =>
            {
                StopPlayer();

                if (_engine is null)
                {
                    _engine = new CHHapticEngine(out var engineError);
                    if (engineError is not null)
                    {
                        _engine = null;
                        return;
                    }

                    _engine.AutoShutdownEnabled = true;
                }

                var time = 0.0;
                var events = new List<CHHapticEvent>();
                foreach (var tick in ticks)
                {
                    events.Add(new CHHapticEvent(
                        CHHapticEventType.HapticTransient,
                        new[]
                        {
                            new CHHapticEventParameter(CHHapticEventParameterId.HapticIntensity, tick.Strength),
                            new CHHapticEventParameter(CHHapticEventParameterId.HapticSharpness, sharpness)
                        },
                        time));
                    time += (tick.DurationMs + tick.PauseMs) / 1000.0;
                }

                var pattern = new CHHapticPattern(events.ToArray(), Array.Empty<CHHapticDynamicParameter>(), out var patternError);
                if (patternError is null && _engine.Start(out _))
                {
                    _player = _engine.CreatePlayer(pattern, out _);
                    _player?.Start(0, out _);
                }
            });
        }

        private void StopPlayer()
        {
            _player?.Stop(0, out _);
            _player = null;
        }
    }
}
