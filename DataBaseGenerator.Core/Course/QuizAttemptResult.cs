using System;

namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Итог одной попытки опроса (строка таблицы course_attempt).
    /// </summary>
    public sealed class QuizAttemptResult
    {
        public int TopicNumber { get; set; }

        public int Score { get; set; }

        public int Total { get; set; }

        public bool Passed { get; set; }

        /// <summary>Режим, в котором проходился опрос.</summary>
        public QuizDifficulty Difficulty { get; set; } = QuizDifficulty.Junior;

        public DateTime FinishedAt { get; set; }
    }
}
