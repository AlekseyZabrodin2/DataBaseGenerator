using System.Linq;
using System.Text.RegularExpressions;

namespace DataBaseGenerator.UI.Wpf.Course.Accounts
{
    /// <summary>
    /// Корректная валидация формы регистрации студента.
    /// </summary>
    public sealed class RegistrationValidator : IRegistrationValidator
    {
        private static readonly Regex NameRegex = new Regex(@"^[\p{L}\s-]+$", RegexOptions.Compiled);
        private static readonly Regex LoginRegex = new Regex(@"^[A-Za-z0-9_.]{3,32}$", RegexOptions.Compiled);

        public RegistrationValidationResult Validate(RegistrationFormInput input)
        {
            var result = new RegistrationValidationResult();
            if (input == null)
            {
                result.FieldErrors[nameof(RegistrationFormInput.LastName)] = "Заполните форму.";
                return result;
            }

            ValidateName(input.LastName, nameof(RegistrationFormInput.LastName), "Фамилия", required: true, result);
            ValidateName(input.FirstName, nameof(RegistrationFormInput.FirstName), "Имя", required: true, result);
            ValidateName(input.MiddleName, nameof(RegistrationFormInput.MiddleName), "Отчество", required: false, result);

            ValidatePhone(input.Phone, result);
            ValidateGroup(input.GroupNumber, result);
            ValidateLogin(input.Login, result);
            ValidatePassword(input.Password, input.ConfirmPassword, result);

            return result;
        }

        private static void ValidateName(
            string value,
            string fieldKey,
            string label,
            bool required,
            RegistrationValidationResult result)
        {
            var trimmed = (value ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(trimmed))
            {
                if (required)
                {
                    result.FieldErrors[fieldKey] = $"Поле «{label}» обязательно.";
                }
                return;
            }

            if (trimmed.Length > 64)
            {
                result.FieldErrors[fieldKey] = $"Поле «{label}» не длиннее 64 символов.";
                return;
            }

            if (!NameRegex.IsMatch(trimmed))
            {
                result.FieldErrors[fieldKey] = $"Поле «{label}» может содержать только буквы, пробел и дефис.";
            }
        }

        private static void ValidatePhone(string value, RegistrationValidationResult result)
        {
            var raw = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(raw))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Phone)] = "Укажите номер телефона.";
                return;
            }

            // Убираем пробелы, скобки и дефисы
            var cleaned = Regex.Replace(raw, @"[\s\-()]", string.Empty);

            if (!Regex.IsMatch(cleaned, @"^\+375\d{9}$"))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Phone)] = "Формат телефона: +375XXXXXXXXX.";
                return;
            }

            result.NormalizedPhone = cleaned;
        }

        private static void ValidateGroup(string value, RegistrationValidationResult result)
        {
            var trimmed = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                result.FieldErrors[nameof(RegistrationFormInput.GroupNumber)] = "Укажите номер группы.";
                return;
            }

            if (trimmed.Length > 32)
            {
                result.FieldErrors[nameof(RegistrationFormInput.GroupNumber)] = "Номер группы не длиннее 32 символов.";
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

            if (!LoginRegex.IsMatch(trimmed))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Login)] = "Логин: 3–32 символа (латиница, цифры, _ или .).";
            }
        }

        private static void ValidatePassword(string password, string confirmPassword, RegistrationValidationResult result)
        {
            var pwd = password ?? string.Empty;
            if (pwd.Length < 8)
            {
                result.FieldErrors[nameof(RegistrationFormInput.Password)] = "Пароль должен быть не короче 8 символов.";
            }
            else if (!pwd.Any(char.IsLetter) || !pwd.Any(char.IsDigit))
            {
                result.FieldErrors[nameof(RegistrationFormInput.Password)] = "Пароль должен содержать хотя бы одну букву и одну цифру.";
            }

            if (pwd != (confirmPassword ?? string.Empty))
            {
                result.FieldErrors[nameof(RegistrationFormInput.ConfirmPassword)] = "Пароли не совпадают.";
            }
        }
    }
}
