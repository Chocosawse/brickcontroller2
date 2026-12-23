using BrickController2.DeviceManagement;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace BrickController2.BusinessLogic
{
    /// <summary>Collects motion samples as CSV to help tuning the road feedback.</summary>
    public class MotionRecorder
    {
        // 10 minutes at 20Hz
        private const int MaxSampleCount = 12000;

        private readonly List<(MotionSample Sample, RoadFeedback Feedback)> _samples = new List<(MotionSample, RoadFeedback)>();
        private readonly object _lock = new object();

        private bool _isRecording;

        public bool IsRecording
        {
            get { lock (_lock) { return _isRecording; } }
        }

        public bool HasSamples
        {
            get { lock (_lock) { return _samples.Count > 0; } }
        }

        public void Start()
        {
            lock (_lock)
            {
                _samples.Clear();
                _isRecording = true;
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                _isRecording = false;
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _samples.Clear();
            }
        }

        public void Add(MotionSample sample, RoadFeedback feedback)
        {
            lock (_lock)
            {
                if (_isRecording && _samples.Count < MaxSampleCount)
                {
                    _samples.Add((sample, feedback));
                }
            }
        }

        public byte[] ToCsv()
        {
            lock (_lock)
            {
                var csv = new StringBuilder("time_ms,acc_x_g,acc_y_g,acc_z_g,speed,velocity_1,velocity_2,velocity_3,velocity_4,output_1,output_2,output_3,output_4,output_a,output_b,level_g,background,strength,prominence\n");

                foreach (var (sample, feedback) in _samples)
                {
                    var values = new List<object>
                    {
                        sample.TimestampMs - _samples[0].Sample.TimestampMs,
                        sample.Acceleration.X,
                        sample.Acceleration.Y,
                        sample.Acceleration.Z,
                        sample.Speed
                    };
                    values.AddRange(sample.MotorVelocities.Cast<object>());
                    values.AddRange(sample.Outputs.Cast<object>());
                    values.AddRange(new object[] { feedback.Level, feedback.Background, feedback.Strength, feedback.Prominence });

                    csv.Append(string.Join(',', values.Select(v => string.Format(CultureInfo.InvariantCulture, "{0:0.####}", v)))).Append('\n');
                }

                return Encoding.UTF8.GetBytes(csv.ToString());
            }
        }
    }
}
