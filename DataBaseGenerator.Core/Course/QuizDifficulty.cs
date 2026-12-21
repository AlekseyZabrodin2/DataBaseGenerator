using System;
using System.Collections.Generic;

namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Режим опроса: Джун, Мидл, Сеньор. Порядок значений соответствует возрастанию сложности.
    /// </summary>
    public enum QuizDifficulty
    {
        Junior = 1,
        Middle = 2,
        Senior = 3
    }

    /// <summary>
    /// Правила режимов: число вопросов, проходной процент, подпись и код для хранения в MySQL.
    /// </summary>
    public static class QuizDifficultyRules
    {
        public static IReadOnlyList<QuizDifficulty> All { get; } = new[]
        {
            QuizDifficulty.Junior,
            QuizDifficulty.Middle,
            QuizDifficulty.Senior
        };

        public static string Title(QuizDifficulty difficulty) => difficulty switch
        {
            QuizDifficulty.Middle => "Мидл",
            QuizDifficulty.Senior => "Сеньор",
            _ => "Джун"
        };

        public static int QuestionsCount(QuizDifficulty difficulty) => difficulty switch
        {
            QuizDifficulty.Middle => 20,
            QuizDifficulty.Senior => 25,
            _ => 15
        };

        public static int PassPercent(QuizDifficulty difficulty) => difficulty switch
        {
            QuizDifficulty.Middle => 90,
            QuizDifficulty.Senior => 100,
            _ => 80
        };

        public static string ToCode(QuizDifficulty difficulty) => difficulty switch
        {
            QuizDifficulty.Middle => "middle",
            QuizDifficulty.Senior => "senior",
            _ => "junior"
        };

        /// <summary>Неизвестный или пустой код трактуется как Джун (старые попытки без режима).</summary>
        public static QuizDifficulty FromCode(string code)
        {
            switch (code)
            {
                case "middle":
                    return QuizDifficulty.Middle;
                case "senior":
                    return QuizDifficulty.Senior;
                default:
                    return QuizDifficulty.Junior;
            }
        }
    }
}
