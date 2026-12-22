using System;
using System.Collections.Generic;
using System.Linq;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Progress;

namespace DataBaseGenerator.UI.Wpf.Course.Achievements
{
    /// <summary>Титул с состоянием для экрана «Мой прогресс».</summary>
    public sealed class TitleState
    {
        public TitleState(string key, string name, string description, bool isUnlocked)
        {
            Key = key;
            Name = name;
            Description = description;
            IsUnlocked = isUnlocked;
        }

        public string Key { get; }
        public string Name { get; }
        public string Description { get; }
        public bool IsUnlocked { get; }
        public bool IsSelected { get; set; }

        public string ToolTipText => IsUnlocked
            ? $"{Name}: {Description}"
            : $"🔒 {Name}: {Description}";

        public string ButtonText => IsSelected ? "Снять" : IsUnlocked ? "Выбрать" : "🔒 Закрыт";
    }

    /// <summary>Что известно о студенте, нужное для проверки титулов.</summary>
    public sealed record TitleContext(
        ProgressSnapshot Progress,
        bool BugHunterDone,
        bool AllTrainersDone,
        bool ProcessTrainerDone);

    /// <summary>Титулы, которые студент открывает по результатам и может выбрать рядом с именем.</summary>
    public static class TitleCatalog
    {
        public const string Analyst = "analyst";
        public const string Detective = "detective";
        public const string Pedant = "pedant";
        public const string Persistent = "persistent-title";
        public const string PracticeMaster = "practice-master";
        public const string QaSpecialist = "qa-specialist";
        public const string QuickStart = "quick-start";
        public const string Strategist = "strategist";

        private sealed class Definition
        {
            public string Key { get; init; }
            public string Name { get; init; }
            public string Description { get; init; }
            public Func<TitleContext, bool> IsUnlocked { get; init; }
        }

        private static readonly IReadOnlyList<Definition> Definitions = new[]
        {
            new Definition
            {
                Key = Analyst,
                Name = "Аналитик",
                Description = "Сдать 5 тем в режиме «Мидл» или «Сеньор»",
                IsUnlocked = c => c.Progress.Topics.Count(t => t.BestDifficulty >= QuizDifficulty.Middle) >= 5
            },
            new Definition
            {
                Key = Detective,
                Name = "Детектив",
                Description = "Найти все дефекты в тренажёре Лекции 4",
                IsUnlocked = c => c.BugHunterDone
            },
            new Definition
            {
                Key = Pedant,
                Name = "Педант",
                Description = "Получить 100% в пяти опросах",
                IsUnlocked = c => c.Progress.PerfectAttempts >= 5
            },
            new Definition
            {
                Key = Persistent,
                Name = "Упорный",
                Description = "Сдать три темы после проваленной попытки",
                IsUnlocked = c => c.Progress.FailedThenPassedTopics >= 3
            },
            new Definition
            {
                Key = PracticeMaster,
                Name = "Мастер практики",
                Description = "Выполнить все тренажёры курса",
                IsUnlocked = c => c.AllTrainersDone
            },
            new Definition
            {
                Key = QaSpecialist,
                Name = "QA Specialist",
                Description = "Получить золото в шести темах",
                IsUnlocked = c => c.Progress.GoldTopics >= 6
            },
            new Definition
            {
                Key = QuickStart,
                Name = "Быстрый старт",
                Description = "Сдать первые три темы с первой попытки",
                IsUnlocked = c => Enumerable.Range(1, 3).All(n =>
                    c.Progress.Topics.Any(t => t.TopicNumber == n && t.FirstAttemptPassed))
            },
            new Definition
            {
                Key = Strategist,
                Name = "Стратег",
                Description = "Выполнить тренажёр Лекции 2 и сдать не меньше 6 тем",
                IsUnlocked = c => c.ProcessTrainerDone && c.Progress.PassedTopics >= 6
            }
        };

        public static IReadOnlyList<TitleState> Evaluate(
            ProgressSnapshot progress,
            bool bugHunterDone,
            bool allTrainersDone,
            bool processTrainerDone,
            string selectedKey)
        {
            var context = new TitleContext(progress, bugHunterDone, allTrainersDone, processTrainerDone);

            return Definitions
                .Select(d =>
                {
                    var unlocked = d.IsUnlocked(context);
                    return new TitleState(d.Key, d.Name, d.Description, unlocked)
                    {
                        IsSelected = unlocked && string.Equals(d.Key, selectedKey, StringComparison.Ordinal)
                    };
                })
                .ToList();
        }
    }
}
