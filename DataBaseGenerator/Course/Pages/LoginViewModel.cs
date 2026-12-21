using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Service;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly StudentAccountService _accountService;

        public LoginViewModel(StudentAccountService accountService, ApplicationSettingsService settingsService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));

            Login = settingsService.Settings.StudentLogin;
            RememberMe = settingsService.Settings.RememberMe;
        }

        /// <summary>Вход выполнен.</summary>
        public event Action LoggedIn;

        /// <summary>Нажата ссылка «Регистрация».</summary>
        public event Action RegistrationRequested;

        [ObservableProperty]
        private string _login = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        [ObservableProperty]
        private bool _rememberMe;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        [ObservableProperty]
        private bool _isBusy;

        [RelayCommand]
        private async Task LoginAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrEmpty(Password))
            {
                ErrorMessage = "Введите логин и пароль.";
                return;
            }

            IsBusy = true;
            try
            {
                var isValid = await _accountService.LoginAsync(Login, Password, RememberMe);
                if (!isValid)
                {
                    Password = string.Empty;
                    ErrorMessage = "Неверный логин или пароль.";
                    return;
                }

                LoggedIn?.Invoke();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка подключения к MySQL: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void GoToRegistration()
        {
            RegistrationRequested?.Invoke();
        }
    }
}
