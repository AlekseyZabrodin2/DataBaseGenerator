using System.Collections.Generic;

namespace DataBaseGenerator.UI.Wpf.Course.Training
{
    /// <summary>Ключи выполненных практических заданий в таблице course_exercise.</summary>
    public static class ExerciseKeys
    {
        public const string SdlcPrefix = "sdlc:";
        public const string BuggyRegistrationAll = "buggy-registration:all";

        public static readonly IReadOnlyList<string> SdlcAll = new[]
        {
            SdlcPrefix + "Waterfall",
            SdlcPrefix + "V-Model",
            SdlcPrefix + "Scrum",
            SdlcPrefix + "Kanban"
        };

        /// <summary>Номер лекции → ключи, которые все должны быть выполнены, чтобы практика темы считалась пройденной.</summary>
        public static readonly IReadOnlyDictionary<int, IReadOnlyList<string>> TrainerRequirements =
            new Dictionary<int, IReadOnlyList<string>>
            {
                [2] = SdlcAll,
                [4] = new[] { BuggyRegistrationAll }
            };
    }
}
