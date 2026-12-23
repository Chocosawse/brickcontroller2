using BrickController2.DeviceManagement;
using BrickController2.PlatformServices.Haptics;
using System;
using System.Collections.Generic;

namespace BrickController2.BusinessLogic
{
    /// <summary>
    /// Plays a sharp pulse for impacts and a continuous stream of irregular ticks for road texture.
    /// </summary>
    public class RoadFeedbackPlayer
    {
        // The pattern outlasts its refresh, so that late samples do not interrupt the texture
        private const int PatternLengthMs = 400;
        private const int PatternRefreshMs = 200;
        private const float RefreshStrengthChange = 0.15f;

        // Silence after an impact, so that it is not perceived as one of the ticks
        private const int ImpactIsolationMs = 220;

        private const int TickLengthMs = 8;
        private const float SlowTickIntervalMs = 50;
        private const float FastTickIntervalMs = 18;

        private readonly IHapticService _hapticService;
        private readonly Random _random = new Random();

        private long _impactEndMs;
        private long _patternStartMs;
        private float _patternStrength;

        public RoadFeedbackPlayer(IHapticService hapticService)
        {
            _hapticService = hapticService;
        }

        public void Play(RoadFeedback feedback, MotionSample sample, float scale)
        {
            var now = sample.TimestampMs;
            var impact = Math.Min(feedback.Impact * scale, 1f);
            var texture = Math.Min(feedback.Texture * scale, 1f);

            if (impact > 0)
            {
                _hapticService.PlayImpact(impact);
                _impactEndMs = now + ImpactIsolationMs;
                _patternStrength = 0;
                return;
            }

            if (now < _impactEndMs)
            {
                return;
            }

            if (texture <= 0)
            {
                Stop();
                return;
            }

            if (_patternStrength <= 0 ||
                now - _patternStartMs >= PatternRefreshMs ||
                Math.Abs(texture - _patternStrength) > RefreshStrengthChange)
            {
                _hapticService.PlayTexture(CreateTexture(texture, sample.Speed));
                _patternStartMs = now;
                _patternStrength = texture;
            }
        }

        public void Stop()
        {
            if (_patternStrength > 0)
            {
                _hapticService.Cancel();
                _patternStrength = 0;
            }
        }

        private IReadOnlyList<HapticTick> CreateTexture(float strength, float speed)
        {
            // Bumps of the road follow each other faster at higher speed
            var interval = SlowTickIntervalMs + (FastTickIntervalMs - SlowTickIntervalMs) * speed;
            var ticks = new List<HapticTick>();

            for (var length = 0; length < PatternLengthMs;)
            {
                // Regular ticks would be felt as a hum
                var pause = (int)(interval * (0.7f + 0.6f * _random.NextSingle())) - TickLengthMs;
                ticks.Add(new HapticTick(TickLengthMs, pause, strength * (0.6f + 0.4f * _random.NextSingle())));
                length += TickLengthMs + pause;
            }

            return ticks;
        }
    }
}
