using System;
using System.Collections.Generic;
using BrickController2.PlatformServices.Haptics;
using CoreFoundation;
using CoreHaptics;
using Foundation;

namespace BrickController2.iOS.PlatformServices.Haptics
{
    public class HapticService : IHapticService
    {
        private const float Sharpness = 0.8f;

        private CHHapticEngine? _engine;
        private ICHHapticPatternPlayer? _player;

        public bool IsSupported { get; } =
            OperatingSystem.IsIOSVersionAtLeast(13) && CHHapticEngine.GetHardwareCapabilities().SupportsHaptics;

        public void Cancel()
        {
            DispatchQueue.MainQueue.DispatchAsync(StopPlayer);
        }

        public void Play(IReadOnlyList<HapticTick> ticks)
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
                            new CHHapticEventParameter(CHHapticEventParameterId.HapticSharpness, Sharpness)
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
