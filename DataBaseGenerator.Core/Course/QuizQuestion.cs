using System.Collections.Generic;

namespace DataBaseGenerator.Core.Course
{
    public static class QuizQuestionType
    {
        public const string Single = "single";

        public const string Multiple = "multiple";
    }

    /// <summary>
    /// Вопрос пула темы. Правильные ответы не хранятся: только <see cref="AnswerHash"/>,
    /// см. <see cref="QuizAnswerHasher"/>.
    /// </summary>
    public sealed class QuizQuestion
    {
        public string Id { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        /// <summary><see cref="QuizQuestionType"/>: single или multiple.</summary>
        public string Type { get; set; } = QuizQuestionType.Single;

        public List<QuizOption> Options { get; set; } = new List<QuizOption>();

        public string AnswerHash { get; set; } = string.Empty;

        public bool IsMultiple => Type == QuizQuestionType.Multiple;
    }

    public sealed class QuizOption
    {
        public string Id { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;
    }
}
