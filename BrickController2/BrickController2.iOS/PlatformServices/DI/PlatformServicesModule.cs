using Autofac;
using BrickController2.iOS.PlatformServices.BluetoothLE;
using BrickController2.iOS.PlatformServices.FileSave;
using BrickController2.iOS.PlatformServices.GameController;
using BrickController2.iOS.PlatformServices.Haptics;
using BrickController2.iOS.PlatformServices.Infrared;
using BrickController2.iOS.PlatformServices.Localization;
using BrickController2.iOS.PlatformServices.Permission;
using BrickController2.iOS.PlatformServices.SharedFileStorage;
using BrickController2.iOS.PlatformServices.Versioning;
using BrickController2.PlatformServices.BluetoothLE;
using BrickController2.PlatformServices.FileSave;
using BrickController2.PlatformServices.GameController;
using BrickController2.PlatformServices.Haptics;
using BrickController2.PlatformServices.Infrared;
using BrickController2.PlatformServices.Localization;
using BrickController2.PlatformServices.Permission;
using BrickController2.PlatformServices.SharedFileStorage;
using BrickController2.PlatformServices.Versioning;

namespace BrickController2.iOS.PlatformServices.DI
{
    public class PlatformServicesModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterType<FileSaveService>().As<IFileSaveService>().SingleInstance();
            builder.RegisterType<HapticService>().As<IHapticService>().SingleInstance();
            builder.RegisterType<InfraredService>().As<IInfraredService>().SingleInstance();
            builder.RegisterType<GameControllerService>().AsSelf().As<IGameControllerService>().SingleInstance();
            builder.RegisterType<VersionService>().As<IVersionService>().SingleInstance();
            builder.RegisterType<BluetoothLEService>().As<IBluetoothLEService>().SingleInstance();
            builder.RegisterType<LocalizationService>().As<ILocalizationService>().SingleInstance();
            builder.RegisterType<SharedFileStorageService>().As<ISharedFileStorageService>().SingleInstance();
            builder.RegisterType<ReadWriteExternalStoragePermission>().As<IReadWriteExternalStoragePermission>().InstancePerDependency();
            builder.RegisterType<BluetoothPermission>().As<IBluetoothPermission>().InstancePerDependency();
        }
    }
}