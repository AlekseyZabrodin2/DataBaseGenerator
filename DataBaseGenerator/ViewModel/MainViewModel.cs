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
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Course.Achievements;
using DataBaseGenerator.UI.Wpf.Course.Pages;
using DataBaseGenerator.UI.Wpf.Course.Progress;
using DataBaseGenerator.UI.Wpf.Course.Training.Exercises;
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
        private readonly StudentAccountService _accountService;
        private QuizDifficulty _courseDifficulty = QuizDifficulty.Junior;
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

        [ObservableProperty]
        public partial bool IsStudentLoggedIn { get; set; }

        public MainViewModel(
            IServiceProvider serviceProvider,
            ApplicationSettingsService settingsService,
            StudentAccountService accountService)
        {
            _serviceProvider = serviceProvider;
            _settingsService = settingsService;
            _accountService = accountService;
            _accountService.CurrentStudentChanged += () => IsStudentLoggedIn = _accountService.IsLoggedIn;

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

            _ = StartCourseEntryAsync();
        }

        /// <summary>
        /// Стартовый маршрут курса: автовход → вход (если студенты уже есть) → приветствие.
        /// </summary>
        public async Task StartCourseEntryAsync()
        {
            if (await TryAutoLoginSafeAsync())
            {
                ShowCourseStart();
                return;
            }

            if (await HasStudentsSafeAsync())
            {
                ShowLogin();
                return;
            }

            ShowWelcome();
        }

        private async Task<bool> TryAutoLoginSafeAsync()
        {
            try
            {
                return await _accountService.TryAutoLoginAsync();
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Автовход не выполнен");
                return false;
            }
        }

        private async Task<bool> HasStudentsSafeAsync()
        {
            try
            {
                return await _accountService.HasAnyStudentAsync();
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Не удалось проверить наличие студентов");
                return false;
            }
        }

        /// <summary>
        /// Переход после приветствия или настройки MySQL: таблицы создаются, дальше регистрация или вход.
        /// </summary>
        private async Task OpenAccountStepAsync()
        {
            if (await HasStudentsSafeAsync())
            {
                ShowLogin();
            }
            else
            {
                ShowRegistration();
            }
        }

        private async Task ProceedFromWelcomeAsync()
        {
            try
            {
                await _accountService.EnsureSchemaAsync();
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "MySQL для курса недоступен, открываем настройку подключения");
                ShowMySqlSetup();
                return;
            }

            await OpenAccountStepAsync();
        }

        private void ShowWelcome()
        {
            var viewModel = App.GetService<WelcomeViewModel>();
            viewModel.StartRequested += () => _ = ProceedFromWelcomeAsync();

            SetPage(new WelcomeUserControl { DataContext = viewModel }, "Добро пожаловать");
        }

        private void ShowMySqlSetup()
        {
            var viewModel = App.GetService<MySqlSetupViewModel>();
            viewModel.Connected += () => _ = OpenAccountStepAsync();

            SetPage(new MySqlSetupUserControl { DataContext = viewModel }, "Подключение к MySQL");
        }

        private void ShowRegistration()
        {
            var viewModel = App.GetService<RegistrationViewModel>();
            viewModel.Registered += ShowCourseStart;
            viewModel.LoginRequested += ShowLogin;

            SetPage(new RegistrationUserControl { DataContext = viewModel }, "Регистрация");
        }

        private void ShowLogin()
        {
            var viewModel = App.GetService<LoginViewModel>();
            viewModel.LoggedIn += ShowCourseStart;
            viewModel.RegistrationRequested += ShowRegistration;

            SetPage(new LoginUserControl { DataContext = viewModel }, "Вход");
        }

        private void ShowCourseStart()
        {
            ShowCourseMap();
        }

        [RelayCommand]
        private void ShowCourse()
        {
            if (_accountService.IsLoggedIn)
            {
                ShowCourseMap();
            }
            else
            {
                _ = StartCourseEntryAsync();
            }
        }

        [RelayCommand]
        private async Task LogoutAsync()
        {
            await _accountService.LogoutAsync();
            ShowLogin();
        }

        private void ShowCourseMap()
        {
            var viewModel = App.GetService<CourseMapViewModel>();
            // Режим запоминается между переходами на карту и обратно.
            viewModel.SelectedDifficulty = _courseDifficulty;
            viewModel.DifficultyChanged += difficulty => _courseDifficulty = difficulty;
            viewModel.OpenTopicRequested += OpenTopic;
            viewModel.StartQuizRequested += StartQuiz;
            viewModel.LogoutRequested += () => _ = LogoutAsync();
            viewModel.AchievementsRequested += ShowAchievements;
            viewModel.ProgressRequested += ShowProgress;

            SetPage(new CourseMapUserControl { DataContext = viewModel }, "Карта курса");
            _ = viewModel.LoadAsync();
        }

        private void ShowAchievements()
        {
            var viewModel = App.GetService<AchievementsViewModel>();
            viewModel.BackToMapRequested += ShowCourseMap;

            SetPage(new AchievementsUserControl { DataContext = viewModel }, "Достижения");
            _ = viewModel.LoadAsync();
        }

        private void ShowProgress()
        {
            var viewModel = App.GetService<ProgressViewModel>();
            viewModel.BackToMapRequested += ShowCourseMap;

            SetPage(new ProgressUserControl { DataContext = viewModel }, "Мой прогресс");
            _ = viewModel.LoadAsync();
        }

        private void StartQuiz(CourseTopic topic, QuizDifficulty difficulty)
        {
            var viewModel = App.GetService<QuizViewModel>();
            viewModel.BackToMapRequested += ShowCourseMap;
            viewModel.Start(topic, difficulty);

            SetPage(new QuizUserControl { DataContext = viewModel }, $"Опрос · Лекция {topic.Number}");
        }

        private void OpenTopic(CourseTopic topic, QuizDifficulty difficulty)
        {
            if (topic == null)
            {
                return;
            }

            switch (topic.PageKey)
            {
                case "mysql-generator":
                    _ = SwitchToMySql();
                    break;
                case "sdlc-methodology":
                    var sdlcVm = new SdlcMethodologyExerciseViewModel(topic, difficulty, _accountService);
                    sdlcVm.StartQuizRequested += StartQuiz;
                    sdlcVm.BackToMapRequested += ShowCourseMap;
                    SetPage(new SdlcMethodologyExerciseUserControl { DataContext = sdlcVm }, $"Тренажёр · Лекция {topic.Number}");
                    break;
                case "buggy-registration":
                    var exerciseVm = new BuggyRegistrationExerciseViewModel(topic, difficulty, _accountService);
                    exerciseVm.StartQuizRequested += StartQuiz;
                    exerciseVm.BackToMapRequested += ShowCourseMap;
                    SetPage(new BuggyRegistrationExerciseUserControl { DataContext = exerciseVm }, $"Тренажёр · Лекция {topic.Number}");
                    break;
                default:
                    var placeholderVm = new TopicPlaceholderViewModel(topic, difficulty);
                    placeholderVm.StartQuizRequested += StartQuiz;
                    placeholderVm.BackToMapRequested += ShowCourseMap;
                    SetPage(new TopicPlaceholderUserControl { DataContext = placeholderVm }, $"Лекция {topic.Number}");
                    break;
            }
        }

        private void SetPage(UserControl page, string pageName)
        {
            CurrentPage = page;
            CurrentPageName = pageName;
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
