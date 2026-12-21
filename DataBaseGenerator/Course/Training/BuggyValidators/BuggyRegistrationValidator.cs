using System.Text.RegularExpressions;
using DataBaseGenerator.UI.Wpf.Course.Accounts;

namespace DataBaseGenerator.UI.Wpf.Course.Training.BuggyValidators
{
    /// <summary>
    /// Учебный валидатор формы регистрации с 10 намеренно заложенными дефектами
    /// для отработки техник тест-дизайна. Спецификация — в корректном RegistrationValidator.
    /// </summary>
    public sealed class BuggyRegistrationValidator : IRegistrationValidator
    {
        // БАГ 1: допускает цифры в ФИО (вместо только букв, пробела и дефиса)
        private static readonly Regex BuggyNameRegex = new Regex(@"^[\p{L}\d\s-]+$", RegexOptions.Compiled);

        // БАГ 2: принимает 8–10 цифр после +375 вместо ровно 9
        private static readonly Regex BuggyPhoneRegex = new Regex(@"^\+375\d{8,10}$", RegexOptions.Compiled);

        // БАГ 3 и БАГ 4: логин от 2 символов (вместо 3) и допускает кириллицу
        private static readonly Regex BuggyLoginRegex = new Regex(@"^[A-Za-zА-Яа-яЁё0-9_.]{2,32}$", RegexOptions.Compiled);

        private static readonly Regex PhoneSeparatorsRegex = new Regex(@"[\s\-\(\)]+", RegexOptions.Compiled);

        public RegistrationValidationResult Validate(RegistrationFormInput input)
        {
            var result = new RegistrationValidationResult();
            if (input == null)
            {
                return result;
            }

            ValidateName(input.LastName, nameof(RegistrationFormInput.LastName), "Фамилия", required: true, result);
            ValidateName(input.FirstName, nameof(RegistrationFormInput.FirstName), "Имя", required: true, result);
            ValidateName(input.MiddleName, nameof(RegistrationFormInput.MiddleName), "Отчество", required: false, result);

            // БАГ 9: при включённой «Запомнить меня» пустое Отчество ошибочно считается обязательным
            if (input.RememberMe && string.IsNullOrWhiteSpace(input.MiddleName))
            {
                result.FieldErrors[nameof(RegistrationFormInput.MiddleName)] = "Укажите отчество.";
            }

            ValidatePhone(input.Phone, result);
            ValidateGroup(input.GroupNumber, result);
            ValidateLogin(input.Login, result);
            ValidatePassword(input.Password, result);

            // БАГ 6: проверка совпадения ConfirmPassword намеренно отсутствует

            return result;
        }

        private static void ValidateName(
            string value,
            string fieldName,
            string label,
            bool required,
            RegistrationValidationResult result)
        {
            var trimmed = (value ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(trimmed))
            {
                if (required)
                {
                    result.FieldErrors[fieldName] = $"Укажите {label.ToLowerInvariant()}.";
                }
                return;
            }

            if (trimmed.Length > 64)
            {
                result.FieldErrors[fieldName] = $"{label}: не более 64 символов.";
                return;
            }

            if (!BuggyNameRegex.IsMatch(trimmed))
            {
                result.FieldErrors[fieldName] = $"{label}: допускаются только буквы, пробел и дефис.";
            }
        }

        private static void ValidatePhone(string value, RegistrationValidationResult result)
        {
            var normalized = PhoneSeparatorsRegex.Replace((value ?? string.Empty).Trim(), string.Empty);

            if (string.IsNullOrEmpty(normalized))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Phone)] = "Укажите номер телефона.";
                return;
            }

            if (!BuggyPhoneRegex.IsMatch(normalized))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Phone)] = "Формат телефона: +375XXXXXXXXX.";
                return;
            }

            result.NormalizedPhone = normalized;
        }

        private static void ValidateGroup(string value, RegistrationValidationResult result)
        {
            var raw = value ?? string.Empty;

            // БАГ 7: строка из одних пробелов проходит проверку (проверяется только пустота без Trim)
            if (raw.Length == 0)
            {
                result.FieldErrors[nameof(RegistrationFormInput.GroupNumber)] = "Укажите номер группы.";
                return;
            }

            var trimmed = raw.Trim();

            // БАГ 8: граница длины сдвинута на единицу (33 символа принимаются вместо максимум 32)
            if (trimmed.Length > 33)
            {
                result.FieldErrors[nameof(RegistrationFormInput.GroupNumber)] = "Номер группы: не более 32 символов.";
            }
        }

        private static void ValidateLogin(string value, RegistrationValidationResult result)
        {
            var trimmed = (value ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(trimmed))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Login)] = "Укажите логин.";
                return;
            }

            if (!BuggyLoginRegex.IsMatch(trimmed))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Login)] =
                    "Логин: 3–32 символа, латиница, цифры, _ и .";
            }
        }

        private static void ValidatePassword(string password, RegistrationValidationResult result)
        {
            if (string.IsNullOrEmpty(password))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Password)] = "Введите пароль.";
                return;
            }

            // БАГ 5: граничная ошибка <= 8 вместо < 8 (отклоняет пароль ровно из 8 символов)
            if (password.Length <= 8)
            {
                result.FieldErrors[nameof(RegistrationFormInput.Password)] = "Пароль должен быть не короче 8 символов.";
                return;
            }

            var hasLetter = false;
            var hasDigit = false;
            foreach (var ch in password)
            {
                if (char.IsLetter(ch)) hasLetter = true;
                if (char.IsDigit(ch)) hasDigit = true;
            }

            // БАГ 10: проверка через «И» вместо «ИЛИ» — пароль только из букв (без цифр) проходит
            if (!hasLetter && !hasDigit)
            {
                result.FieldErrors[nameof(RegistrationFormInput.Password)] =
                    "Пароль должен содержать минимум одну букву и одну цифру.";
            }
        }
    }
}
