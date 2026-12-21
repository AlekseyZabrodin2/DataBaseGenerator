using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    /// <summary>
    /// Регистрация студента. Форма вынесена в RegistrationFormUserControl, поэтому
    /// та же форма позже может использоваться как объект для тестирования с другим валидатором.
    /// </summary>
    public partial class RegistrationViewModel : ObservableObject, IRegistrationFormPasswordTarget
    {
        private readonly StudentAccountService _accountService;
        private readonly IRegistrationValidator _validator;

        public RegistrationViewModel(StudentAccountService accountService, IRegistrationValidator validator)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        }

        /// <summary>Студент зарегистрирован и вошёл в систему.</summary>
        public event Action Registered;

        /// <summary>Нажата ссылка «Войти».</summary>
        public event Action LoginRequested;

        [ObservableProperty]
        private string _lastName = string.Empty;

        [ObservableProperty]
        private string _firstName = string.Empty;

        [ObservableProperty]
        private string _middleName = string.Empty;

        [ObservableProperty]
        private string _phone = string.Empty;

        [ObservableProperty]
        private string _groupNumber = string.Empty;

        [ObservableProperty]
        private string _login = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        [ObservableProperty]
        private string _confirmPassword = string.Empty;

        [ObservableProperty]
        private bool _rememberMe = true;

        [ObservableProperty]
        private string _lastNameError = string.Empty;

        [ObservableProperty]
        private string _firstNameError = string.Empty;

        [ObservableProperty]
        private string _middleNameError = string.Empty;

        [ObservableProperty]
        private string _phoneError = string.Empty;

        [ObservableProperty]
        private string _groupNumberError = string.Empty;

        [ObservableProperty]
        private string _loginError = string.Empty;

        [ObservableProperty]
        private string _passwordError = string.Empty;

        [ObservableProperty]
        private string _confirmPasswordError = string.Empty;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isBusy;

        [RelayCommand]
        private async Task SubmitAsync()
        {
            if (IsBusy)
            {
                return;
            }

            StatusMessage = string.Empty;

            var input = new RegistrationFormInput
            {
                LastName = LastName,
                FirstName = FirstName,
                MiddleName = MiddleName,
                Phone = Phone,
                GroupNumber = GroupNumber,
                Login = Login,
                Password = Password,
                ConfirmPassword = ConfirmPassword
            };

            var validation = _validator.Validate(input);
            ApplyValidation(validation);

            if (!validation.IsValid)
            {
                StatusMessage = "Проверьте выделенные поля.";
                return;
            }

            IsBusy = true;
            try
            {
                var registration = new StudentRegistration
                {
                    LastName = input.LastName.Trim(),
                    FirstName = input.FirstName.Trim(),
                    MiddleName = input.MiddleName.Trim(),
                    Phone = validation.NormalizedPhone,
                    GroupNumber = input.GroupNumber.Trim(),
                    Login = input.Login.Trim(),
                    Password = input.Password
                };

                var result = await _accountService.RegisterAsync(registration, RememberMe);
                if (result == RegistrationResult.LoginTaken)
                {
                    LoginError = "Такой логин уже занят.";
                    StatusMessage = "Выберите другой логин.";
                    return;
                }

                Registered?.Invoke();
            }
            catch (Exception ex)
            {
                StatusMessage = $"Не удалось сохранить регистрацию: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void GoToLogin()
        {
            LoginRequested?.Invoke();
        }

        private void ApplyValidation(RegistrationValidationResult validation)
        {
            var errors = validation.FieldErrors;

            LastNameError = ErrorFor(errors, nameof(RegistrationFormInput.LastName));
            FirstNameError = ErrorFor(errors, nameof(RegistrationFormInput.FirstName));
            MiddleNameError = ErrorFor(errors, nameof(RegistrationFormInput.MiddleName));
            PhoneError = ErrorFor(errors, nameof(RegistrationFormInput.Phone));
            GroupNumberError = ErrorFor(errors, nameof(RegistrationFormInput.GroupNumber));
            LoginError = ErrorFor(errors, nameof(RegistrationFormInput.Login));
            PasswordError = ErrorFor(errors, nameof(RegistrationFormInput.Password));
            ConfirmPasswordError = ErrorFor(errors, nameof(RegistrationFormInput.ConfirmPassword));
        }

        private static string ErrorFor(IReadOnlyDictionary<string, string> errors, string fieldName)
        {
            return errors.TryGetValue(fieldName, out var message) ? message : string.Empty;
        }
    }
}
