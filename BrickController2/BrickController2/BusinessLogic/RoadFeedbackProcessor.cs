using BrickController2.DeviceManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace BrickController2.BusinessLogic
{
    /// <param name="Level">Roughness in g</param>
    /// <param name="Background">Vibration strength of the roughness in the range of [0..1]</param>
    /// <param name="Strength">Vibration strength of the current jolt in the range of [0..1]</param>
    /// <param name="Prominence">How much the current jolt stands out of the roughness in the range of [0..1]</param>
    public readonly record struct RoadFeedback(float Level, float Background, float Strength, float Prominence);

    /// <summary>
    /// Measures jolts and their surroundings. Works on the change between samples, which contains neither gravity nor slow manoeuvres.
    /// </summary>
    public class RoadFeedbackProcessor
    {
        // Tuned for the 20Hz sample rate of BuWizz 3
        private const float LevelSmoothing = 0.15f;
        private const long MaxSampleGapMs = 500;

        // Long enough that the series of jolts of a crash stays a minority
        private const int RecentJoltCount = 15;

        // Jolt to median ratios where a jolt starts to stand out, and where it does so completely
        private const float MinProminentRatio = 1.5f;
        private const float MaxProminentRatio = 4.0f;

        // The jolt played at full strength. The exponent keeps the small ones perceptible.
        private const float FullScale = 1.0f;
        private const float StrengthExponent = 0.7f;

        private readonly Queue<float> _recentJolts = new Queue<float>();

        private MotionSample? _lastSample;
        private float _meanSquare;

        public RoadFeedback Process(MotionSample sample, float threshold)
        {
            var lastSample = _lastSample;
            _lastSample = sample;

            if (lastSample is null || sample.TimestampMs - lastSample.TimestampMs > MaxSampleGapMs)
            {
                _meanSquare = 0;
                _recentJolts.Clear();
                return default;
            }

            var jolt = Vector3.Distance(sample.Acceleration, lastSample.Acceleration);

            // The median ignores single jolts, which must not be felt as rough road afterwards, but follows sustained roughness
            var median = _recentJolts.Count > 0 ? _recentJolts.OrderBy(j => j).ElementAt(_recentJolts.Count / 2) : jolt;
            var ratio = jolt / Math.Max(median, 0.001f);
            var prominence = Math.Clamp((ratio - MinProminentRatio) / (MaxProminentRatio - MinProminentRatio), 0f, 1f);

            if (_recentJolts.Count == RecentJoltCount)
            {
                _recentJolts.Dequeue();
            }
            _recentJolts.Enqueue(jolt);

            var limitedJolt = Math.Min(jolt, MaxProminentRatio / 2 * median);
            _meanSquare += LevelSmoothing * (limitedJolt * limitedJolt - _meanSquare);
            var level = MathF.Sqrt(_meanSquare);

            return new RoadFeedback(level, GetStrength(level, threshold), GetStrength(jolt, threshold), prominence);
        }

        private static float GetStrength(float jolt, float threshold)
        {
            return MathF.Pow(Math.Clamp((jolt - threshold) / (FullScale - threshold), 0f, 1f), StrengthExponent);
        }
    }
}
