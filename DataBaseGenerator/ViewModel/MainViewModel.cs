using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.UI.Wpf.Licensing;
using DataBaseGenerator.UI.Wpf.Service;
using DataBaseGenerator.UI.Wpf.UserControls;
using DataBaseGenerator.UI.Wpf.View;
using MySqlConnector;
using NLog;

namespace DataBaseGenerator.UI.Wpf.ViewModel
{
    public partial class MainViewModel : ObservableObject
    {
        private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();
        private DialogMessageWindow _dialogMessage;
        private MediaPlayer _mediaPlayer = new MediaPlayer();
        private SpecificationWindow _specificationWindow;
        private readonly IServiceProvider _serviceProvider;
        private readonly ApplicationSettingsService _settingsService;
        private MySqlGeneratorUserControl _mySqlPage;
        private SettingsUserControl _settingsPage;
        private int _statusCheckRunning;

        private string _resourceAudioDir = "MySqlGenerator\\Resources\\NoNo.mp3";
        private string _godFatherAudioDir = "MySqlGenerator\\Resources\\GodFatherAudio.mp3";
        private string _dialogMessageDir = "MySqlGenerator\\Resources\\333.jpg";
        private string _specificationWindowDir = "MySqlGenerator\\Resources\\Specification.jpg";
        private string _iconDir = "MySqlGenerator\\Resources\\DBGenerator.ico";

        [ObservableProperty]
        public partial UserControl CurrentPage { get; set; }

        [ObservableProperty]
        public partial string CurrentPageName { get; set; }

        [ObservableProperty]
        public partial string ExePath { get; set; }

        [ObservableProperty]
        public partial string ExeDirectory { get; set; }

        [ObservableProperty]
        public partial string CurrentDirectory { get; set; }

        [ObservableProperty]
        public partial string PathToResourceAudio { get; set; }

        [ObservableProperty]
        public partial string PathToGodFatherAudio { get; set; }

        [ObservableProperty]
        public partial string PathToResourceForDialogMessage { get; set; }

        [ObservableProperty]
        public partial string PathToResourceForSpecificationWindow { get; set; }

        [ObservableProperty]
        public partial bool IsMySqlMode { get; set; } = true;

        [ObservableProperty]
        public partial string PathToIcon { get; set; }

        [ObservableProperty]
        public partial bool? IsMySqlOnline { get; set; }

        [ObservableProperty]
        public partial bool IsLicenseValid { get; set; }

        [ObservableProperty]
        public partial LicenseCheckResult LicenseResult { get; set; }

        public MainViewModel(IServiceProvider serviceProvider, ApplicationSettingsService settingsService)
        {
            _serviceProvider = serviceProvider;
            _settingsService = settingsService;

            InitializeDirectories();
        }

        public void InitializeApplication(LicenseCheckResult licenseResult)
        {
            LicenseResult = licenseResult;
            IsLicenseValid = licenseResult.IsValid;

            if (!IsLicenseValid)
            {
                var licenseViewModel = new LicenseViewModel(LicenseResult);
                licenseViewModel.LicenseActivated += InitializeApplication;

                CurrentPage = new LicenseUserControl
                {
                    DataContext = licenseViewModel
                };

                CurrentPageName = "Лицензия";
                return;
            }

            _ = SwitchToMySql();
        }

        private async Task RequestServiceStatus()
        {
            await RefreshStatusAsync();
        }

        private async Task RefreshStatusAsync()
        {
            if (Interlocked.Exchange(ref _statusCheckRunning, 1) == 1)
                return;

            try
            {
                IsMySqlOnline = null;

                IsMySqlOnline = await MySqlRespondsAsync();
            }
            finally
            {
                Interlocked.Exchange(ref _statusCheckRunning, 0);
            }
        }

        private async Task<bool> MySqlRespondsAsync()
        {
            var settings = _settingsService.Settings;

            if (string.IsNullOrWhiteSpace(settings.MySqlServer) ||
                string.IsNullOrWhiteSpace(settings.MySqlDatabase) ||
                string.IsNullOrWhiteSpace(settings.MySqlUser))
            {
                return false;
            }

            try
            {
                var builder = new MySqlConnectionStringBuilder
                {
                    Server = settings.MySqlServer,
                    Port = settings.MySqlPort,
                    Database = settings.MySqlDatabase,
                    UserID = settings.MySqlUser,
                    Password = settings.MySqlPassword,
                    ConnectionTimeout = 2
                };

                await using var connection = new MySqlConnection(builder.ConnectionString);
                await connection.OpenAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "MySQL status check failed");
                return false;
            }
        }

        private void InitializeDirectories()
        {
            ExePath = Process.GetCurrentProcess().MainModule.FileName;
            _logger.Trace("ExePath - {0}", ExePath);

            ExeDirectory = Path.GetDirectoryName(ExePath) ?? string.Empty;
            _logger.Trace("Exe directory - {0}", ExeDirectory);

            PathToResourceAudio = Path.Combine(ExeDirectory, _resourceAudioDir);
            _logger.Trace("PathToResourceAudio - {0}", PathToResourceAudio);

            PathToGodFatherAudio = Path.Combine(ExeDirectory, _godFatherAudioDir);
            _logger.Trace("PathToGodFatherAudio - {0}", PathToGodFatherAudio);

            PathToResourceForDialogMessage = Path.Combine(ExeDirectory, _dialogMessageDir);
            _logger.Trace("PathToResourceForDialogMessage - {0}", PathToResourceForDialogMessage);

            PathToResourceForSpecificationWindow = Path.Combine(ExeDirectory, _specificationWindowDir);
            _logger.Trace("PathToResourceForSpecificationWindow - {0}", PathToResourceForSpecificationWindow);

            PathToIcon = Path.Combine(ExeDirectory, _iconDir);
            _logger.Trace("PathToIcon - {0}", PathToIcon);
        }

        [RelayCommand]
        public void AboutProgram()
        {
            _dialogMessage = new DialogMessageWindow { DataContext = this };
            _dialogMessage.ShowDialog();
        }

        [RelayCommand]
        public void ClosingDialogWindow()
        {
            _mediaPlayer.Open(new Uri(PathToResourceAudio));
            _mediaPlayer.Play();
            _dialogMessage?.Close();
        }

        [RelayCommand]
        public void HotkeyForDialogWindow()
        {
            MessageBox.Show("Отличная попытка ДРУЖИЩЕ", "ага )))", MessageBoxButton.OK, MessageBoxImage.Stop);
        }

        [RelayCommand]
        public void HotkeyExitFromProgram()
        {
            Application.Current.Shutdown();
        }

        [RelayCommand]
        public void OpenSpecificationWindow()
        {
            _specificationWindow = new SpecificationWindow { DataContext = this };
            _specificationWindow.Show();
        }

        [RelayCommand]
        public void CloseSpecificationWindow()
        {
            _specificationWindow?.Close();
        }

        [RelayCommand]
        public void ToolMessage()
        {
            MessageBox.Show("Ну я же просил !!!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        [RelayCommand]
        private async Task SwitchToMySql()
        {
            _mySqlPage ??= new MySqlGeneratorUserControl();

            var viewModel = App.GetService<MySqlGeneratorViewModel>();
            viewModel.ConnectionCheckRequested -= OnConnectionCheckRequested;
            viewModel.ConnectionCheckRequested += OnConnectionCheckRequested;

            CurrentPage = _mySqlPage;
            CurrentPageName = "MySql Generator";
            IsMySqlMode = true;
            await RequestServiceStatus();

            if (IsMySqlOnline == true)
            {
                await viewModel.RefreshDatabaseDataAsync();
            }
        }

        private void OnConnectionCheckRequested()
        {
            _ = RefreshStatusAsync();
        }

        [RelayCommand]
        private void ShowSettings()
        {
            _settingsPage ??= new SettingsUserControl();

            _settingsPage.ViewModel.ResetSaveStatus();

            CurrentPage = _settingsPage;
            CurrentPageName = "Settings";
        }
    }
}
