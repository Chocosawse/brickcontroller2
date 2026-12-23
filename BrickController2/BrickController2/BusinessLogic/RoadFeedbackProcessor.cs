using BrickController2.DeviceManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace BrickController2.BusinessLogic
{
    /// <param name="Level">Roughness in g</param>
    /// <param name="Impact">Strength of the impact in the range of [0..1], 0 when there was none</param>
    /// <param name="Texture">Strength of the road texture in the range of [0..1]</param>
    public readonly record struct RoadFeedback(float Level, float Impact, float Texture);

    /// <summary>
    /// Separates impacts from road texture. Works on the change between samples, which contains neither gravity nor slow manoeuvres.
    /// </summary>
    public class RoadFeedbackProcessor
    {
        // Tuned for the 20Hz sample rate of BuWizz 3
        private const float LevelSmoothing = 0.15f;

        // Long enough that the series of jolts of a crash stays a minority
        private const int RecentJoltCount = 15;
        private const long MaxSampleGapMs = 500;

        // A bump is at least two changes, up and down, and has to be felt as one
        private const long ImpactHoldOffMs = 250;
        private const float ImpactMargin = 0.25f;
        private const float ImpactToMedianRatio = 2.5f;
        private const float ImpactFullScale = 1.0f;
        private const float ImpactMinStrength = 0.6f;

        // Texture stays weaker than any impact, otherwise impacts would not stand out
        private const float TextureFullScale = 0.4f;
        private const float TextureMinStrength = 0.1f;
        private const float TextureMaxStrength = 0.45f;
        private const float TextureHysteresis = 0.8f;

        private readonly Queue<float> _recentJolts = new Queue<float>();

        private MotionSample? _lastSample;
        private float _meanSquare;
        private long _lastImpactMs = long.MinValue / 2;
        private bool _isTextureActive;

        public RoadFeedback Process(MotionSample sample, float threshold)
        {
            var lastSample = _lastSample;
            _lastSample = sample;

            if (lastSample is null || sample.TimestampMs - lastSample.TimestampMs > MaxSampleGapMs)
            {
                _meanSquare = 0;
                _recentJolts.Clear();
                _isTextureActive = false;
                return default;
            }

            var jolt = Vector3.Distance(sample.Acceleration, lastSample.Acceleration);

            // The median ignores single impacts, which must not be felt as rough road afterwards, but follows sustained roughness
            var median = _recentJolts.Count > 0 ? _recentJolts.OrderBy(j => j).ElementAt(_recentJolts.Count / 2) : jolt;
            var isJoltOutstanding = jolt > ImpactToMedianRatio * median;
            var isImpact = isJoltOutstanding &&
                jolt > threshold + ImpactMargin &&
                sample.TimestampMs - _lastImpactMs >= ImpactHoldOffMs;

            if (_recentJolts.Count == RecentJoltCount)
            {
                _recentJolts.Dequeue();
            }
            _recentJolts.Enqueue(jolt);

            var limitedJolt = isJoltOutstanding ? ImpactToMedianRatio * median : jolt;
            _meanSquare += LevelSmoothing * (limitedJolt * limitedJolt - _meanSquare);

            var level = MathF.Sqrt(_meanSquare);
            _isTextureActive = level > threshold * (_isTextureActive ? TextureHysteresis : 1f);

            var impact = 0f;
            if (isImpact)
            {
                _lastImpactMs = sample.TimestampMs;
                impact = Math.Clamp(ImpactMinStrength + (1 - ImpactMinStrength) * jolt / ImpactFullScale, 0f, 1f);
            }

            var texture = _isTextureActive ?
                TextureMinStrength + (TextureMaxStrength - TextureMinStrength) * Math.Min(level / TextureFullScale, 1f) :
                0f;

            return new RoadFeedback(level, impact, texture);
        }
    }
}
