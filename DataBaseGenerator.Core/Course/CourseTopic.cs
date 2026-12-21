namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Лекция (уровень курса). Загружается из Course/Content/topics.json.
    /// Число вопросов и проходной балл задаются режимом опроса, см. <see cref="QuizDifficultyRules"/>.
    /// </summary>
    public sealed class CourseTopic
    {
        public int Number { get; set; }

        public string Title { get; set; } = string.Empty;

        /// <summary>Ключ страницы темы в реестре UI (например, mysql-generator).</summary>
        public string PageKey { get; set; } = string.Empty;

        /// <summary>SHA-256 хеш ключа доступа к теме (пусто для лекции 1).</summary>
        public string UnlockKeyHash { get; set; } = string.Empty;
    }
}
