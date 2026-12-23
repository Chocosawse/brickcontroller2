using System;
using System.Numerics;

namespace BrickController2.BusinessLogic
{
    /// <summary>
    /// Converts accelerometer samples to vibration intensity by removing gravity and slow manoeuvres from the signal.
    /// </summary>
    public class RoadFeedbackProcessor
    {
        // Tuned for the 20Hz sample rate of BuWizz 3
        private const float BaselineSmoothing = 0.2f;
        private const float JoltThreshold = 0.08f;
        private const float JoltFullScale = 1.0f;

        private Vector3? _baseline;

        /// <returns>Intensity in the range of [0..1], 0 when the road is smooth.</returns>
        public float Process(Vector3 acceleration)
        {
            if (_baseline is not Vector3 baseline)
            {
                _baseline = acceleration;
                return 0;
            }

            var jolt = Vector3.Distance(acceleration, baseline);
            _baseline = Vector3.Lerp(baseline, acceleration, BaselineSmoothing);

            var normalized = Math.Clamp((jolt - JoltThreshold) / (JoltFullScale - JoltThreshold), 0f, 1f);

            // Square root keeps the small bumps perceptible
            return MathF.Sqrt(normalized);
        }
    }
}
