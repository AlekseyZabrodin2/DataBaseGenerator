using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Course.Pages;
using DataBaseGenerator.UI.Wpf.Course.Training;
using DataBaseGenerator.UI.Wpf.Course.Training.BuggyValidators;
using DataBaseGenerator.UI.Wpf.Course.Training.Evaluation;

namespace DataBaseGenerator.UI.Wpf.Course.Training.Exercises
{
    public partial class DiscoveredBugViewModel : ObservableObject
    {
        private readonly BugDefinition _definition;

        [ObservableProperty]
        private bool _isFound;

        public DiscoveredBugViewModel(BugDefinition definition)
        {
            _definition = definition;
        }

        public string Id => _definition.Id;

        public string DisplayText => IsFound
            ? $"✓ Дефект #{_definition.Number} [{_definition.Technique}]: {_definition.Description}"
            : $"🔒 Дефект #{_definition.Number} — пока не найден (протестируйте форму)";

        partial void OnIsFoundChanged(bool value)
        {
            OnPropertyChanged(nameof(DisplayText));
        }
    }

    /// <summary>
    /// Тренажёр для Лекции 4 «Техники тест-дизайна»:
    /// использует ту же RegistrationFormUserControl, но с BuggyRegistrationValidator.
    /// Дефекты открываются автоматически, как только студент воспроизводит их тестовыми данными.
    /// </summary>
    public partial class BuggyRegistrationExerciseViewModel : ObservableObject, IRegistrationFormPasswordTarget
    {
        private readonly IRegistrationValidator _validator = new BuggyRegistrationValidator();
        private readonly RegistrationBugEvaluator _evaluator = new RegistrationBugEvaluator();
        private readonly CourseTopic _topic;
        private readonly QuizDifficulty _difficulty;
        private readonly StudentAccountService _accountService;

        public BuggyRegistrationExerciseViewModel(CourseTopic topic, QuizDifficulty difficulty, StudentAccountService accountService)
        {
            _topic = topic ?? throw new ArgumentNullException(nameof(topic));
            _difficulty = difficulty;
            _accountService = accountService;

            foreach (var bug in _evaluator.Bugs)
            {
                DiscoveredBugs.Add(new DiscoveredBugViewModel(bug));
            }

            UpdateProgress();
        }

        public event Action<CourseTopic, QuizDifficulty> StartQuizRequested;
        public event Action BackToMapRequested;

        public string Heading => $"Тренажёр · Лекция {_topic.Number}. {_topic.Title}";

        public ObservableCollection<DiscoveredBugViewModel> DiscoveredBugs { get; } =
            new ObservableCollection<DiscoveredBugViewModel>();

        // Поля формы (биндинг из RegistrationFormUserControl)
        [ObservableProperty] private string _lastName = string.Empty;
        [ObservableProperty] private string _firstName = string.Empty;
        [ObservableProperty] private string _middleName = string.Empty;
        [ObservableProperty] private string _phone = string.Empty;
        [ObservableProperty] private string _groupNumber = string.Empty;
        [ObservableProperty] private string _login = string.Empty;
        [ObservableProperty] private string _password = string.Empty;
        [ObservableProperty] private string _confirmPassword = string.Empty;
        [ObservableProperty] private bool _rememberMe;

        // Ошибки полей
        [ObservableProperty] private string _lastNameError = string.Empty;
        [ObservableProperty] private string _firstNameError = string.Empty;
        [ObservableProperty] private string _middleNameError = string.Empty;
        [ObservableProperty] private string _phoneError = string.Empty;
        [ObservableProperty] private string _groupNumberError = string.Empty;
        [ObservableProperty] private string _loginError = string.Empty;
        [ObservableProperty] private string _passwordError = string.Empty;
        [ObservableProperty] private string _confirmPasswordError = string.Empty;

        [ObservableProperty] private string _statusMessage = string.Empty;

        // Прогресс автообнаружения дефектов
        [ObservableProperty] private string _progressHeader = string.Empty;
        [ObservableProperty] private string _discoveryMessage = string.Empty;
        [ObservableProperty] private bool _allBugsFound;

        [RelayCommand]
        private void Submit()
        {
            var input = new RegistrationFormInput
            {
                LastName = LastName,
                FirstName = FirstName,
                MiddleName = MiddleName,
                Phone = Phone,
                GroupNumber = GroupNumber,
                Login = Login,
                Password = Password,
                ConfirmPassword = ConfirmPassword,
                RememberMe = RememberMe
            };

            var validation = _validator.Validate(input);
            ApplyValidation(validation);

            StatusMessage = validation.IsValid
                ? "Учебный режим: форма принята без ошибок (запись в БД не создаётся)."
                : "Учебный режим: форма отклонена, проверьте ошибки полей.";

            var triggered = _evaluator.DetectTriggeredBugs(input, validation);
            var newlyFound = 0;

            foreach (var bug in triggered)
            {
                var item = DiscoveredBugs.FirstOrDefault(b => b.Id == bug.Id);
                if (item != null && !item.IsFound)
                {
                    item.IsFound = true;
                    newlyFound++;
                }
            }

            UpdateProgress();

            if (AllBugsFound)
            {
                DiscoveryMessage = $"Отлично! Вы воспроизвели все {DiscoveredBugs.Count} дефектов формы регистрации.";
                if (newlyFound > 0)
                {
                    _ = SaveCompletionAsync();
                }
            }
            else if (newlyFound > 0)
            {
                DiscoveryMessage = newlyFound == 1
                    ? "Найден новый дефект! Продолжайте проверять остальные поля."
                    : $"Найдено новых дефектов: {newlyFound}! Продолжайте проверять остальные поля.";
            }
            else
            {
                DiscoveryMessage = string.Empty;
            }
        }

        [RelayCommand]
        private void ClearForm()
        {
            LastName = string.Empty;
            FirstName = string.Empty;
            MiddleName = string.Empty;
            Phone = string.Empty;
            GroupNumber = string.Empty;
            Login = string.Empty;
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            RememberMe = false;

            LastNameError = string.Empty;
            FirstNameError = string.Empty;
            MiddleNameError = string.Empty;
            PhoneError = string.Empty;
            GroupNumberError = string.Empty;
            LoginError = string.Empty;
            PasswordError = string.Empty;
            ConfirmPasswordError = string.Empty;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private void StartQuiz()
        {
            StartQuizRequested?.Invoke(_topic, _difficulty);
        }

        [RelayCommand]
        private void BackToMap()
        {
            BackToMapRequested?.Invoke();
        }

        private async Task SaveCompletionAsync()
        {
            if (_accountService == null) return;

            try
            {
                await _accountService.SaveCompletedExerciseAsync(ExerciseKeys.BuggyRegistrationAll);
            }
            catch
            {
                // Не ломаем тренажёр, если MySQL недоступен в момент сохранения.
            }
        }

        private void UpdateProgress()
        {
            var found = DiscoveredBugs.Count(b => b.IsFound);
            var total = DiscoveredBugs.Count;
            ProgressHeader = $"Найденные дефекты ({found} из {total})";
            AllBugsFound = found == total && total > 0;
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
