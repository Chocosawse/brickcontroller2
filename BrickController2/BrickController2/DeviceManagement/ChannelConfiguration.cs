using BrickController2.CreationManagement;

namespace BrickController2.DeviceManagement
{
    public struct ChannelConfiguration
    {
        public int Channel { get; set; }
        public ChannelOutputType ChannelOutputType { get; set; }
        public int MaxServoAngle { get; set; }
        public int ServoBaseAngle { get; set; }
        public int StepperAngle { get; set; }
        public bool IsStepperFeedbackEnabled { get; set; }

        /// <summary>Absolute angle to turn to on connect, null to start from the current position</summary>
        public int? StepperStartAngle { get; set; }
    }
}
