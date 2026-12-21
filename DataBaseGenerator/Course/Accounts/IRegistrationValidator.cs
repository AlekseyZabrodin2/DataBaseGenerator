using System.Collections.Generic;

namespace DataBaseGenerator.UI.Wpf.Course.Accounts
{
    public sealed class RegistrationFormInput
    {
        public string LastName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string MiddleName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string GroupNumber { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;

        /// <summary>Галочка «Запомнить меня» (нужна только учебному валидатору для одного из дефектов).</summary>
        public bool RememberMe { get; set; }
    }

    public sealed class RegistrationValidationResult
    {
        public Dictionary<string, string> FieldErrors { get; } = new Dictionary<string, string>();

        public string NormalizedPhone { get; set; } = string.Empty;

        public bool IsValid => FieldErrors.Count == 0;
    }

    /// <summary>
    /// Валидация формы регистрации. Вынесена в интерфейс, чтобы позже в учебной теме
    /// подменять корректную реализацию на BuggyRegistrationValidator с заложенными дефектами.
    /// </summary>
    public interface IRegistrationValidator
    {
        RegistrationValidationResult Validate(RegistrationFormInput input);
    }
}
