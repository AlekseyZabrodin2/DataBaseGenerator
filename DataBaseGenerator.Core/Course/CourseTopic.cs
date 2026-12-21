namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Лекция (уровень курса). Загружается из Course/Content/topics.json.
    /// </summary>
    public sealed class CourseTopic
    {
        public int Number { get; set; }

        public string Title { get; set; } = string.Empty;

        /// <summary>Проходной процент правильных ответов.</summary>
        public int PassPercent { get; set; } = 80;

        /// <summary>Сколько вопросов выбирается в один опрос.</summary>
        public int QuestionsCount { get; set; } = 15;

        /// <summary>Ключ страницы темы в реестре UI (например, mysql-generator).</summary>
        public string PageKey { get; set; } = string.Empty;
    }
}
