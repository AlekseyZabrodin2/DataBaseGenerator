using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DataBaseGenerator.UI.Wpf.Course.Accounts;

namespace DataBaseGenerator.UI.Wpf.Course.Training.Evaluation
{
    public sealed class BugDefinition
    {
        public int Number { get; }
        public string Id { get; }
        public string Description { get; }
        public string Technique { get; }

        public BugDefinition(int number, string id, string description, string technique)
        {
            Number = number;
            Id = id;
            Description = description;
            Technique = technique;
        }
    }

    /// <summary>
    /// Автоматически определяет, какие из 10 заложенных дефектов студент воспроизвёл
    /// при отправке учебной формы регистрации.
    /// </summary>
    public sealed class RegistrationBugEvaluator
    {
        public const string EquivalenceClasses = "Классы эквивалентности";
        public const string BoundaryValues = "Граничные значения";
        public const string ErrorGuessing = "Предугадывание ошибок";
        public const string DecisionTable = "Таблица решений";

        private static readonly Regex PhoneSeparatorsRegex = new Regex(@"[\s\-\(\)]+", RegexOptions.Compiled);
        private static readonly Regex BuggyPhoneLenRegex = new Regex(@"^\+375(\d{8}|\d{10})$", RegexOptions.Compiled);
        private static readonly Regex CyrillicRegex = new Regex(@"[А-Яа-яЁё]", RegexOptions.Compiled);

        public IReadOnlyList<BugDefinition> Bugs { get; } = new[]
        {
            new BugDefinition(1, "bug-name-digits", "Фамилия / Имя / Отчество принимают цифры (должны быть только буквы, пробел и дефис)", EquivalenceClasses),
            new BugDefinition(2, "bug-phone-length", "Телефон принимает 8 или 10 цифр после +375 вместо строго 9", BoundaryValues),
            new BugDefinition(3, "bug-login-min", "Логин из 2 символов принимается (по спецификации минимум 3)", BoundaryValues),
            new BugDefinition(4, "bug-login-cyrillic", "Логин принимает кириллицу (по спецификации только латиница, цифры, _ и .)", EquivalenceClasses),
            new BugDefinition(5, "bug-password-8", "Пароль ровно из 8 символов отклоняется (граничная ошибка <= 8 вместо < 8)", BoundaryValues),
            new BugDefinition(6, "bug-confirm-mismatch", "Не проверяется совпадение поля «Повторите пароль» с паролем", ErrorGuessing),
            new BugDefinition(7, "bug-group-spaces", "Номер группы из одних пробелов принимается как заполненный", ErrorGuessing),
            new BugDefinition(8, "bug-group-max", "Номер группы из 33 символов принимается (максимум по спецификации 32)", BoundaryValues),
            new BugDefinition(9, "bug-remember-middle", "При включённой «Запомнить меня» и пустом Отчестве форма требует его заполнить", DecisionTable),
            new BugDefinition(10, "bug-password-nodigit", "Пароль из одних букв без цифр принимается (проверка через «ИЛИ» вместо «И»)", EquivalenceClasses)
        };

        public List<BugDefinition> DetectTriggeredBugs(RegistrationFormInput input, RegistrationValidationResult buggyResult)
        {
            var triggered = new List<BugDefinition>();
            if (input == null || buggyResult == null)
            {
                return triggered;
            }

            var errors = buggyResult.FieldErrors;
            var pwd = input.Password ?? string.Empty;
            var rawGroup = input.GroupNumber ?? string.Empty;
            var trimmedGroup = rawGroup.Trim();
            var trimmedLogin = (input.Login ?? string.Empty).Trim();
            var hasPasswordError = errors.ContainsKey(nameof(RegistrationFormInput.Password));
            var hasGroupError = errors.ContainsKey(nameof(RegistrationFormInput.GroupNumber));
            var hasLoginError = errors.ContainsKey(nameof(RegistrationFormInput.Login));

            // 1. Цифры в ФИО приняты без ошибки
            if ((HasDigits(input.LastName) && !errors.ContainsKey(nameof(RegistrationFormInput.LastName))) ||
                (HasDigits(input.FirstName) && !errors.ContainsKey(nameof(RegistrationFormInput.FirstName))) ||
                (HasDigits(input.MiddleName) && !errors.ContainsKey(nameof(RegistrationFormInput.MiddleName))))
            {
                Add(triggered, 1);
            }

            // 2. Телефон с 8 или 10 цифрами после +375 принят без ошибки
            var normalizedPhone = PhoneSeparatorsRegex.Replace((input.Phone ?? string.Empty).Trim(), string.Empty);
            if (BuggyPhoneLenRegex.IsMatch(normalizedPhone) && !errors.ContainsKey(nameof(RegistrationFormInput.Phone)))
            {
                Add(triggered, 2);
            }

            // 3. Логин из 2 символов принят без ошибки
            if (trimmedLogin.Length == 2 && !hasLoginError)
            {
                Add(triggered, 3);
            }

            // 4. Логин с кириллицей принят без ошибки
            if (CyrillicRegex.IsMatch(trimmedLogin) && !hasLoginError)
            {
                Add(triggered, 4);
            }

            // 5. Корректный пароль ровно из 8 символов (с буквой и цифрой) отклонён
            if (pwd.Length == 8 && pwd.Any(char.IsLetter) && pwd.Any(char.IsDigit) && hasPasswordError)
            {
                Add(triggered, 5);
            }

            // 6. Несовпадающий ConfirmPassword принят без ошибки
            if (!string.IsNullOrEmpty(pwd) &&
                pwd != (input.ConfirmPassword ?? string.Empty) &&
                !errors.ContainsKey(nameof(RegistrationFormInput.ConfirmPassword)))
            {
                Add(triggered, 6);
            }

            // 7. Группа из одних пробелов принята без ошибки
            if (rawGroup.Length > 0 && trimmedGroup.Length == 0 && !hasGroupError)
            {
                Add(triggered, 7);
            }

            // 8. Группа из 33 символов принята без ошибки
            if (trimmedGroup.Length == 33 && !hasGroupError)
            {
                Add(triggered, 8);
            }

            // 9. «Запомнить меня» + пустое Отчество: форма ошибочно требует Отчество
            if (input.RememberMe &&
                string.IsNullOrWhiteSpace(input.MiddleName) &&
                errors.ContainsKey(nameof(RegistrationFormInput.MiddleName)))
            {
                Add(triggered, 9);
            }

            // 10. Пароль из букв без цифр (длиннее 8) принят без ошибки
            if (pwd.Length > 8 && pwd.Any(char.IsLetter) && !pwd.Any(char.IsDigit) && !hasPasswordError)
            {
                Add(triggered, 10);
            }

            return triggered;
        }

        private void Add(List<BugDefinition> triggered, int number)
        {
            triggered.Add(Bugs.First(b => b.Number == number));
        }

        private static bool HasDigits(string value)
        {
            return !string.IsNullOrEmpty(value) && value.Any(char.IsDigit);
        }
    }
}
