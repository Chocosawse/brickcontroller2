using System;

namespace BrickController2.DeviceManagement
{
    /// <summary>
    /// Range is the signed angle from the start where a stepper is allowed to turn, 0 means there is no limit.
    /// </summary>
    internal static class StepperRange
    {
        /// <summary>
        /// Gets how far the motor is from the start. When the range is limited, the way back never leaves it,
        /// as there can be a hard stop on the other, possibly shorter way.
        /// </summary>
        public static int GetOffset(int absoluteAngle, int startAngle, int range)
        {
            if (range < 0)
            {
                return -GetOffset(-absoluteAngle, -startAngle, -range);
            }

            var offset = ((absoluteAngle - startAngle) % 360 + 360) % 360;

            // An angle out of the range belongs to the closer end of it
            var maxOffset = range == 0 ? 180 : range + (360 - range) / 2;
            return offset > maxOffset ? offset - 360 : offset;
        }

        public static int Limit(int offset, int range)
        {
            return range == 0 ? offset : Math.Clamp(offset, Math.Min(0, range), Math.Max(0, range));
        }
    }
}
