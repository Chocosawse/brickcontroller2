using BrickController2.CreationManagement;
using BrickController2.DeviceManagement;
using System.Collections.Generic;

namespace BrickController2.BusinessLogic
{
    internal class ConfigurationBackup
    {
        public string? Format { get; set; }
        public int Version { get; set; }
        public List<Creation>? Creations { get; set; }
        public List<Sequence>? Sequences { get; set; }
        public List<DeviceDTO>? Devices { get; set; }
    }
}
