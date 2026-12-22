using System;
using System.Windows;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Course.Achievements;
using DataBaseGenerator.UI.Wpf.Course.Content;
using DataBaseGenerator.UI.Wpf.Course.Pages;
using DataBaseGenerator.UI.Wpf.Course.Progress;
using DataBaseGenerator.UI.Wpf.Course.Quizzes;
using DataBaseGenerator.UI.Wpf.Licensing;
using DataBaseGenerator.UI.Wpf.Service;
using DataBaseGenerator.UI.Wpf.UserControls;
using DataBaseGenerator.UI.Wpf.View;
using DataBaseGenerator.UI.Wpf.ViewModel;
using DataBaseGenerator.UI.Wpf.ViewModel.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NLog;

namespace DataBaseGenerator.UI.Wpf
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();
        private readonly IHost _host;
        private readonly ApplicationSettingsService _settingsService;

        public static T GetService<T>()
        where T : class
        {
            if ((App.Current as App)!._host.Services.GetService(typeof(T)) is not T service)
            {
                throw new ArgumentException($"{typeof(T)} needs to be registered in ConfigureServices within App.xaml.cs.");
            }

            return service;
        }

        public App()
        {
            this.InitializeComponent();

            _settingsService = new ApplicationSettingsService();

            var hostBuilder = Host.CreateDefaultBuilder()
                .ConfigureServices((_, services) =>
                {
                    services.AddSingleton(this);
                    services.AddSingleton<GenerationOptionsStore>();
                    services.AddSingleton<MainViewModel>();
                    services.AddSingleton<MySqlGeneratorViewModel>();
                    services.AddTransient<DialogMessageWindow>();
                    services.AddTransient<MainWindow>();
                    services.AddTransient<SpecificationWindow>();
                    services.AddSingleton(_settingsService);
                    services.AddSingleton<SettingsViewModel>();
                    services.AddSingleton<SettingsUserControl>();

                    // Курс: сервисы
                    services.AddSingleton<StudentAccountService>();
                    services.AddSingleton<CourseContentService>();
                    services.AddSingleton<QuizService>();
                    services.AddSingleton<AchievementService>();
                    services.AddSingleton<IRegistrationValidator, RegistrationValidator>();

                    // Курс: страницы входа и регистрации (новый экземпляр на каждый показ)
                    services.AddTransient<WelcomeViewModel>();
                    services.AddTransient<MySqlSetupViewModel>();
                    services.AddTransient<RegistrationViewModel>();
                    services.AddTransient<LoginViewModel>();
                    services.AddTransient<CourseMapViewModel>();
                    services.AddTransient<QuizViewModel>();
                    services.AddTransient<AchievementsViewModel>();
                    services.AddTransient<ProgressViewModel>();
                });

            _host = hostBuilder.Build();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                var licenseService = new LicenseService();
                var licenseResult = licenseService.Check();

                var mainViewModel = _host.Services.GetRequiredService<MainViewModel>();
                mainViewModel.InitializeApplication(licenseResult);

                if (licenseResult.IsValid)
                {
                    _logger.Info($"Лицензия проверена: {licenseResult.State}");
                }
                else
                {
                    _logger.Warn($"Лицензия недействительна: {licenseResult.State}");
                }

                var mainWindow = _host.Services.GetRequiredService<MainWindow>();
                MainWindow = mainWindow;
                mainWindow.Show();

                mainWindow.Closed += (_, _) => Shutdown();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Ошибка при запуске приложения.");
                MessageBox.Show($"Ошибка при запуске приложения:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

                Shutdown();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _host.Dispose();
            base.OnExit(e);
        }
    }
}
