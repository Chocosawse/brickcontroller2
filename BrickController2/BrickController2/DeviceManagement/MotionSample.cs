using System.Collections.Generic;
using System.Numerics;

namespace BrickController2.DeviceManagement
{
    /// <param name="TimestampMs">Monotonic time of arrival</param>
    /// <param name="Acceleration">Acceleration in g, gravity included</param>
    /// <param name="Speed">Estimated driving speed in the range of [0..1]</param>
    /// <param name="MotorVelocities">Raw velocities reported by the motors, 0 for motors without a sensor</param>
    /// <param name="Outputs">Raw output values of all channels</param>
    public record MotionSample(
        long TimestampMs,
        Vector3 Acceleration,
        float Speed,
        IReadOnlyList<sbyte> MotorVelocities,
        IReadOnlyList<sbyte> Outputs);
}
