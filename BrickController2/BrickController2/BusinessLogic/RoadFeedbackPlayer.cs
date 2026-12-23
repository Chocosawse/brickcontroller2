using BrickController2.DeviceManagement;
using BrickController2.PlatformServices.Haptics;
using System;
using System.Collections.Generic;

namespace BrickController2.BusinessLogic
{
    /// <summary>
    /// Plays every jolt as a pulse shaped by its strength and prominence, and fills the time until the next one with the roughness of the road.
    /// </summary>
    public class RoadFeedbackPlayer
    {
        // Outlasts the 50ms sample interval, so that late samples do not interrupt the vibration
        private const int FillLengthMs = 150;

        private const int MinPulseMs = 8;
        private const int MaxPulseMs = 60;
        private const int MaxSilenceMs = 220;

        private const float SlowTickIntervalMs = 45;
        private const float FastTickIntervalMs = 16;

        // The rebound of a jolt is about as strong as the jolt itself, only a stronger one is played on its own
        private const float InterruptingStrengthRatio = 1.3f;

        private readonly IHapticService _hapticService;
        private readonly Random _random = new Random();

        private long _pulseEndMs;
        private float _pulseStrength;
        private bool _isPlaying;

        public RoadFeedbackPlayer(IHapticService hapticService)
        {
            _hapticService = hapticService;
        }

        public void Play(RoadFeedback feedback, MotionSample sample, float scale)
        {
            var now = sample.TimestampMs;
            var strength = Math.Min(feedback.Strength * scale, 1f);
            var background = Math.Min(feedback.Background * scale, 1f);

            if (now < _pulseEndMs && strength < _pulseStrength * InterruptingStrengthRatio)
            {
                return;
            }

            if (strength <= 0 && background <= 0)
            {
                Stop();
                return;
            }

            // A prominent jolt becomes a longer pulse with silence around it, the others blend into each other
            var emphasis = strength * feedback.Prominence;
            var pulseLength = MinPulseMs + (int)((MaxPulseMs - MinPulseMs) * emphasis);
            var silence = (int)(MaxSilenceMs * emphasis);

            var ticks = new List<HapticTick>();
            if (strength > 0)
            {
                ticks.Add(new HapticTick(pulseLength, silence + GetPause(sample.Speed), strength));
                _pulseEndMs = now + pulseLength + silence;
                _pulseStrength = strength;
            }

            if (background > 0)
            {
                AddFill(ticks, background, sample.Speed);
            }

            _hapticService.Play(ticks);
            _isPlaying = true;
        }

        public void Stop()
        {
            if (_isPlaying)
            {
                _hapticService.Cancel();
                _isPlaying = false;
            }
        }

        private void AddFill(List<HapticTick> ticks, float strength, float speed)
        {
            for (var length = 0; length < FillLengthMs;)
            {
                var pause = GetPause(speed);
                ticks.Add(new HapticTick(MinPulseMs, pause, strength * (0.6f + 0.4f * _random.NextSingle())));
                length += MinPulseMs + pause;
            }
        }

        private int GetPause(float speed)
        {
            // Bumps of the road follow each other faster at higher speed. Regular ticks would be felt as a hum.
            var interval = SlowTickIntervalMs + (FastTickIntervalMs - SlowTickIntervalMs) * speed;
            return (int)(interval * (0.7f + 0.6f * _random.NextSingle())) - MinPulseMs;
        }
    }
}
