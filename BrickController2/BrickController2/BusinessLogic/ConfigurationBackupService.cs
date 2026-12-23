using BrickController2.CreationManagement;
using BrickController2.DeviceManagement;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BrickController2.BusinessLogic
{
    internal class ConfigurationBackupService : IConfigurationBackupService
    {
        private const string BackupFormat = "BrickController2Configuration";
        private const int BackupVersion = 1;
        private const int MaxBackupSize = 20 * 1024 * 1024;

        private readonly ICreationManager _creationManager;
        private readonly IDeviceManager _deviceManager;
        private readonly IDeviceRepository _deviceRepository;

        public ConfigurationBackupService(ICreationManager creationManager, IDeviceManager deviceManager, IDeviceRepository deviceRepository)
        {
            _creationManager = creationManager;
            _deviceManager = deviceManager;
            _deviceRepository = deviceRepository;
        }

        public async Task<byte[]> SaveAsync()
        {
            var backup = new ConfigurationBackup
            {
                Format = BackupFormat,
                Version = BackupVersion,
                Creations = _creationManager.Creations.ToList(),
                Sequences = _creationManager.Sequences.ToList(),
                Devices = (await _deviceRepository.GetDevicesAsync()).ToList()
            };

            return Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(backup, Formatting.Indented));
        }

        public async Task<(int CreationCount, int SequenceCount, int DeviceCount)> LoadAsync(Stream stream)
        {
            var backup = Parse(await ReadTextAsync(stream));

            var deviceCount = 0;
            var existingDevices = (await _deviceRepository.GetDevicesAsync()).ToList();
            foreach (var device in backup.Devices!)
            {
                if (!existingDevices.Any(d => d.DeviceType == device.DeviceType && d.Address == device.Address))
                {
                    await _deviceRepository.InsertDeviceAsync(device.DeviceType, device.Name, device.Address, device.DeviceData);
                    existingDevices.Add(device);
                    deviceCount++;
                }
            }

            if (deviceCount > 0)
            {
                await _deviceManager.LoadDevicesAsync();
            }

            var (creationCount, sequenceCount) = await _creationManager.AddMissingCreationsAndSequencesAsync(backup.Creations!, backup.Sequences!);

            return (creationCount, sequenceCount, deviceCount);
        }

        private static async Task<string> ReadTextAsync(Stream stream)
        {
            using var content = new MemoryStream();
            var buffer = new byte[81920];
            int count;

            while ((count = await stream.ReadAsync(buffer)) > 0)
            {
                if (content.Length + count > MaxBackupSize)
                {
                    throw new InvalidDataException("The file is too large.");
                }

                content.Write(buffer, 0, count);
            }

            content.Position = 0;
            using var reader = new StreamReader(content);
            return await reader.ReadToEndAsync();
        }

        private static ConfigurationBackup Parse(string json)
        {
            ConfigurationBackup? backup;

            try
            {
                backup = JsonConvert.DeserializeObject<ConfigurationBackup>(json);
            }
            catch (JsonException e)
            {
                throw new InvalidDataException("The file is not a valid JSON.", e);
            }

            // Invalid device types and ids would make the app fail later, even at startup
            var isValid = backup is { Format: BackupFormat, Version: BackupVersion, Creations: not null, Sequences: not null, Devices: not null } &&
                backup.Devices.All(d => d is { Name: not null, DeviceData: not null } && IsValidDevice(d.DeviceType, d.Address)) &&
                backup.Sequences.All(s => s is { Name: not null } && s.ControlPoints.All(cp => cp is not null)) &&
                backup.Creations.All(IsValidCreation);

            return isValid ? backup! : throw new InvalidDataException("The file is not a valid configuration.");
        }

        private static bool IsValidCreation(Creation creation)
        {
            return creation is { Name: not null, ControllerProfiles: not null } &&
                creation.ControllerProfiles.All(p => p is { Name: not null, ControllerEvents: not null } &&
                    p.ControllerEvents.All(e => e is { EventCode: not null, ControllerActions: not null } &&
                        e.ControllerActions.All(a => a is not null && IsValidDeviceId(a.DeviceId))));
        }

        private static bool IsValidDeviceId(string? deviceId)
        {
            if (string.IsNullOrEmpty(deviceId))
            {
                return true;
            }

            var parts = deviceId.Split('#');
            return parts.Length == 2 && Enum.TryParse<DeviceType>(parts[0], out var deviceType) && IsValidDevice(deviceType, parts[1]);
        }

        private static bool IsValidDevice(DeviceType deviceType, string? address)
        {
            return deviceType != DeviceType.Unknown && Enum.IsDefined(deviceType) && !string.IsNullOrEmpty(address);
        }
    }
}
