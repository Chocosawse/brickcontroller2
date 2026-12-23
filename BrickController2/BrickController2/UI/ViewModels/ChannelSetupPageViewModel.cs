using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using BrickController2.CreationManagement;
using BrickController2.DeviceManagement;
using BrickController2.UI.Commands;
using BrickController2.UI.Services.Dialog;
using BrickController2.UI.Services.Navigation;
using BrickController2.UI.Services.Translation;

namespace BrickController2.UI.ViewModels
{
    public class ChannelSetupPageViewModel : PageViewModelBase
    {
        private readonly IDeviceManager _deviceManager;
        private readonly IDialogService _dialogService;

        private CancellationTokenSource? _connectionTokenSource;
        private Task? _connectionTask;
        private CancellationTokenSource? _disappearingTokenSource;
        private bool _isDisappearing = false;

        private int _servoBaseAngle;
        private bool _isStepperFeedbackEnabled;
        private bool _isStepperStartAngleEnabled;
        private int _stepperStartAngle;
        private int _stepperRange;

        public ChannelSetupPageViewModel(
            INavigationService navigationService,
            ITranslationService translationService,
            IDeviceManager deviceManager,
            IDialogService dialogService,
            NavigationParameters parameters)
            : base(navigationService, translationService)
        {
            _deviceManager = deviceManager;
            _dialogService = dialogService;

            Device = parameters.Get<Device>("device");
            Action = parameters.Get<ControllerAction>("controlleraction");
            ServoBaseAngle = Action.ServoBaseAngle;
            IsStepperFeedbackEnabled = Action.IsStepperFeedbackEnabled;
            IsStepperStartAngleEnabled = Action.StepperStartAngle.HasValue;
            StepperStartAngle = Action.StepperStartAngle ?? 0;
            StepperRange = Action.StepperRange;

            SaveChannelSettingsCommand = new SafeCommand(async () => await SaveChannelSettingsAsync(), () => !_dialogService.IsDialogOpen);
            AutoCalibrateServoCommand = new SafeCommand(async () => await AutoCalibrateServoAsync(), () => Device.CanAutoCalibrateOutput(Action.Channel));
            ResetServoBaseCommand = new SafeCommand(async () => await ResetServoBaseAngleAsync(), () => Device.CanResetOutput(Action.Channel));
            ReadStepperStartAngleCommand = new SafeCommand(async () => await ReadStepperStartAngleAsync(), () => Device.CanSetStepperStartAngle(Action.Channel));
            TurnToStepperStartAngleCommand = new SafeCommand(async () => await TurnToStepperStartAngleAsync(), () => Device.CanSetStepperStartAngle(Action.Channel));
            ResyncStepperPositionCommand = new SafeCommand(async () => await ResyncStepperPositionAsync(), () => Device.CanResyncStepperPosition(Action.Channel));
        }

        public Device Device { get; }
        public ControllerAction Action { get; }

        public int ServoBaseAngle
        {
            get { return _servoBaseAngle; }
            set { _servoBaseAngle = value; RaisePropertyChanged(); }
        }

        public bool IsStepperFeedbackEnabled
        {
            get { return _isStepperFeedbackEnabled; }
            set { _isStepperFeedbackEnabled = value; RaisePropertyChanged(); }
        }

        public bool IsStepperStartAngleEnabled
        {
            get { return _isStepperStartAngleEnabled; }
            set { _isStepperStartAngleEnabled = value; RaisePropertyChanged(); }
        }

        public int StepperStartAngle
        {
            get { return _stepperStartAngle; }
            set { _stepperStartAngle = value; RaisePropertyChanged(); }
        }

        public int StepperRange
        {
            get { return _stepperRange; }
            set { _stepperRange = value; RaisePropertyChanged(); }
        }

        public ICommand SaveChannelSettingsCommand { get; }
        public ICommand AutoCalibrateServoCommand { get; }
        public ICommand ResetServoBaseCommand { get; }
        public ICommand ReadStepperStartAngleCommand { get; }
        public ICommand TurnToStepperStartAngleCommand { get; }
        public ICommand ResyncStepperPositionCommand { get; }

        public override async void OnAppearing()
        {
            _isDisappearing = false;
            _disappearingTokenSource?.Cancel();
            _disappearingTokenSource = new CancellationTokenSource();

            if (Device.DeviceType != DeviceType.Infrared)
            {
                if (!_deviceManager.IsBluetoothOn)
                {
                    await _dialogService.ShowMessageBoxAsync(
                        Translate("Warning"),
                        Translate("TurnOnBluetoothToConnect"),
                        Translate("Ok"),
                        _disappearingTokenSource?.Token ?? default);

                    if (!_isDisappearing)
                    {
                        await NavigationService.NavigateBackAsync();
                    }
                    return;
                }
            }

            _connectionTokenSource = new CancellationTokenSource();
            _connectionTask = ConnectAsync();
        }

        public override async void OnDisappearing()
        {
            _isDisappearing = true;
            _disappearingTokenSource?.Cancel();

            if (_connectionTokenSource is not null && _connectionTask is not null)
            {
                _connectionTokenSource.Cancel();
                await _connectionTask;
            }

            await Device.DisconnectAsync();
        }

        private async Task ConnectAsync()
        {
            while (!(_connectionTokenSource?.IsCancellationRequested ?? false))
            {
                if (Device.DeviceState != DeviceState.Connected)
                {
                    var connectionResult = DeviceConnectionResult.Ok;

                    var dialogResult = await _dialogService.ShowProgressDialogAsync(
                        false,
                        async (progressDialog, token) =>
                        {
                            using (token.Register(() => _connectionTokenSource?.Cancel()))
                            {
                                var channelConfigs = new[]
                                {
                                    new ChannelConfiguration
                                    {
                                        Channel = Action.Channel,
                                        ChannelOutputType = Action.ChannelOutputType,
                                        MaxServoAngle = Action.MaxServoAngle,
                                        ServoBaseAngle = Action.ServoBaseAngle,
                                        StepperAngle = Action.StepperAngle,
                                        IsStepperFeedbackEnabled = Action.IsStepperFeedbackEnabled
                                    }
                                };

                                await Device.ConnectAsync(
                                    false,
                                    OnDeviceDisconnected,
                                    channelConfigs,
                                    false,
                                    false,
                                    token);
                            }
                        },
                        Translate("ConnectingTo"),
                        Device.Name,
                        Translate("Cancel"),
                        _connectionTokenSource?.Token ?? default);

                    if (dialogResult.IsCancelled)
                    {
                        await Device.DisconnectAsync();

                        if (!_isDisappearing)
                        {
                            await NavigationService.NavigateBackAsync();
                        }

                        return;
                    }
                    else
                    {
                        if (connectionResult == DeviceConnectionResult.Error)
                        {
                            await _dialogService.ShowMessageBoxAsync(
                                Translate("Warning"),
                                Translate("FailedToConnect"),
                                Translate("Ok"),
                                _disappearingTokenSource?.Token ?? default);

                            if (!_isDisappearing)
                            {
                                await NavigationService.NavigateBackAsync();
                            }

                            return;
                        }
                    }
                }
                else
                {
                    await Task.Delay(50);
                }
            }
        }

        private void OnDeviceDisconnected(Device device)
        {
        }

        private async Task SaveChannelSettingsAsync()
        {
            Action.ServoBaseAngle = ServoBaseAngle;
            Action.IsStepperFeedbackEnabled = IsStepperFeedbackEnabled;
            Action.StepperStartAngle = IsStepperStartAngleEnabled ? StepperStartAngle : null;
            Action.StepperRange = StepperRange;
            await NavigationService.NavigateModalBackAsync();
        }

        private async Task AutoCalibrateServoAsync()
        {
            await _dialogService.ShowProgressDialogAsync(
                false,
                async (progressDialog, token) =>
                {
                    var result = await Device.AutoCalibrateOutputAsync(Action.Channel, token);
                    if (result.Success)
                    {
                        ServoBaseAngle = (int)(result.BaseServoAngle * 180);
                    }
                },
                Translate("Calibrating"),
                null,
                Translate("Cancel"),
                _disappearingTokenSource?.Token ?? default);
        }

        private async Task ResetServoBaseAngleAsync()
        {
            await _dialogService.ShowProgressDialogAsync(
                false,
                async (progressDialog, token) =>
                {
                    await Device.ResetOutputAsync(Action.Channel, ServoBaseAngle / 180F, token);
                },
                Translate("Reseting"),
                null,
                Translate("Cancel"),
                _disappearingTokenSource?.Token ?? default);
        }

        private async Task ReadStepperStartAngleAsync()
        {
            await _dialogService.ShowProgressDialogAsync(
                false,
                async (progressDialog, token) =>
                {
                    StepperStartAngle = await Device.ReadAngleAsync(Action.Channel, token) ?? StepperStartAngle;
                },
                Translate("Loading"),
                null,
                Translate("Cancel"),
                _disappearingTokenSource?.Token ?? default);
        }

        private async Task TurnToStepperStartAngleAsync()
        {
            await _dialogService.ShowProgressDialogAsync(
                false,
                async (progressDialog, token) =>
                {
                    await Device.TurnStepperToStartAngleAsync(Action.Channel, StepperStartAngle, StepperRange, token);
                },
                Translate("Reseting"),
                null,
                Translate("Cancel"),
                _disappearingTokenSource?.Token ?? default);
        }

        private async Task ResyncStepperPositionAsync()
        {
            await _dialogService.ShowProgressDialogAsync(
                false,
                async (progressDialog, token) =>
                {
                    await Device.ResyncStepperPositionAsync(Action.Channel, token);
                },
                Translate("Reseting"),
                null,
                Translate("Cancel"),
                _disappearingTokenSource?.Token ?? default);
        }
    }
}
