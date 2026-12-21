using System;
using System.Linq;

namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Зарегистрированный студент (строка таблицы course_student).
    /// Пароль и его хеш сюда намеренно не выводятся.
    /// </summary>
    public sealed class CourseStudent
    {
        public int Id { get; set; }

        public string Login { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string MiddleName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string GroupNumber { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public string FullName => string.Join(" ", new[] { LastName, FirstName, MiddleName }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }
}
