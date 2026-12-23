using BrickController2.BusinessLogic;
using BrickController2.PlatformServices.FileSave;
using BrickController2.UI.Commands;
using BrickController2.UI.Services.Dialog;
using BrickController2.UI.Services.Navigation;
using BrickController2.UI.Services.Preferences;
using BrickController2.UI.Services.Theme;
using BrickController2.UI.Services.Translation;
using Microsoft.Maui.Storage;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace BrickController2.UI.ViewModels
{
    public class SettingsPageViewModel : PageViewModelBase
    {
        private readonly IThemeService _themeService;
        private readonly IDialogService _dialogService;
        private readonly IConfigurationBackupService _configurationBackupService;
        private readonly IFileSaveService _fileSaveService;

        private CancellationTokenSource? _disappearingTokenSource;

        // The system file pickers fire OnDisappearing and OnAppearing
        private bool _isFilePickerOpen;

        public SettingsPageViewModel(
            INavigationService navigationService,
            ITranslationService translationService,
            IDialogService dialogService,
            IThemeService themeService,
            IConfigurationBackupService configurationBackupService,
            IFileSaveService fileSaveService) : 
            base(navigationService, translationService)
        {
            _themeService = themeService;
            _dialogService = dialogService;
            _configurationBackupService = configurationBackupService;
            _fileSaveService = fileSaveService;

            SelectThemeCommand = new SafeCommand(async () => await SelectThemeAsync());
            SaveConfigurationCommand = new SafeCommand(async () => await SaveConfigurationAsync(), () => !_dialogService.IsDialogOpen);
            LoadConfigurationCommand = new SafeCommand(async () => await LoadConfigurationAsync(), () => !_dialogService.IsDialogOpen);
        }

        public ThemeType CurrentTheme
        {
            get => _themeService.CurrentTheme;
            set
            {
                if (CurrentTheme != value)
                {
                    _themeService.CurrentTheme = value;
                    RaisePropertyChanged();
                }
            }
        }

        public ICommand SelectThemeCommand { get; }
        public ICommand SaveConfigurationCommand { get; }
        public ICommand LoadConfigurationCommand { get; }

        public override void OnAppearing()
        {
            if (_isFilePickerOpen)
            {
                return;
            }

            _disappearingTokenSource?.Cancel();
            _disappearingTokenSource = new CancellationTokenSource();
        }

        public override void OnDisappearing()
        {
            if (_isFilePickerOpen)
            {
                return;
            }

            _disappearingTokenSource?.Cancel();
        }

        private async Task SaveConfigurationAsync()
        {
            try
            {
                var configuration = await _configurationBackupService.SaveAsync();
                var filename = $"BrickController2-{DateTime.Now:yyyy-MM-dd-HHmm}.json";

                if (await WithFilePickerAsync(() => _fileSaveService.SaveAsync(filename, "application/json", configuration)))
                {
                    await ShowMessageAsync("Information", Translate("ConfigurationSaved"));
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception)
            {
                await ShowMessageAsync("Error", Translate("FailedToSaveConfiguration"));
            }
        }

        private async Task LoadConfigurationAsync()
        {
            try
            {
                var file = await WithFilePickerAsync(() => FilePicker.Default.PickAsync());
                if (file is null)
                {
                    return;
                }

                using var stream = await file.OpenReadAsync();
                var result = await _configurationBackupService.LoadAsync(stream);

                await ShowMessageAsync(
                    "Information",
                    string.Format(Translate("ConfigurationLoaded"), result.CreationCount, result.SequenceCount, result.DeviceCount));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception)
            {
                await ShowMessageAsync("Error", Translate("FailedToLoadConfiguration"));
            }
        }

        private async Task<T> WithFilePickerAsync<T>(Func<Task<T>> action)
        {
            _isFilePickerOpen = true;

            try
            {
                return await action();
            }
            finally
            {
                _isFilePickerOpen = false;
            }
        }

        private async Task ShowMessageAsync(string titleKey, string message)
        {
            try
            {
                await _dialogService.ShowMessageBoxAsync(Translate(titleKey), message, Translate("Ok"), _disappearingTokenSource?.Token ?? default);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task SelectThemeAsync()
        {
            var result = await _dialogService.ShowSelectionDialogAsync(
                Enum.GetNames(typeof(ThemeType)),
                Translate("Theme"),
                Translate("Cancel"),
                _disappearingTokenSource?.Token ?? default);

            if (result.IsOk)
            {
                CurrentTheme = (ThemeType)Enum.Parse(typeof(ThemeType), result.SelectedItem);
            }
        }
    }
}
