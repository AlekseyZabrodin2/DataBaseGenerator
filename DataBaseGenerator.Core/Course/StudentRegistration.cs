namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Данные формы регистрации. Валидация выполняется на уровне UI (IRegistrationValidator),
    /// здесь только передача данных в репозиторий.
    /// </summary>
    public sealed class StudentRegistration
    {
        public string LastName { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string MiddleName { get; set; } = string.Empty;

        /// <summary>Нормализованный телефон, например +79991234567.</summary>
        public string Phone { get; set; } = string.Empty;

        public string GroupNumber { get; set; } = string.Empty;

        public string Login { get; set; } = string.Empty;

        /// <summary>Открытый пароль. Сохраняется только как PBKDF2-хеш с солью.</summary>
        public string Password { get; set; } = string.Empty;
    }

    public enum RegistrationResult
    {
        Created,

        LoginTaken
    }
}
