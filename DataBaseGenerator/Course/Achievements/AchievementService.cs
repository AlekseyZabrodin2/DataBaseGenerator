using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Course.Content;
using DataBaseGenerator.UI.Wpf.Course.Progress;
using DataBaseGenerator.UI.Wpf.Course.Training;

namespace DataBaseGenerator.UI.Wpf.Course.Achievements
{
    public enum TopicMedal
    {
        None = 0,
        Bronze = 1,
        Silver = 2,
        Gold = 3
    }

    public sealed class AchievementDefinition
    {
        public AchievementDefinition(string key, string icon, string title, string description, TopicMedal tier)
        {
            Key = key;
            Icon = icon;
            Title = title;
            Description = description;
            Tier = tier;
        }

        public string Key { get; }
        public string Icon { get; }
        public string Title { get; }
        public string Description { get; }
        public TopicMedal Tier { get; }
    }

    public sealed class AchievementState
    {
        public AchievementState(AchievementDefinition definition, DateTime? unlockedAt)
        {
            Definition = definition;
            UnlockedAt = unlockedAt;
        }

        public AchievementDefinition Definition { get; }
        public DateTime? UnlockedAt { get; }
        public bool IsUnlocked => UnlockedAt.HasValue;
        public string Icon => Definition.Icon;
        public string Title => Definition.Title;
        public string Description => Definition.Description;
        public string ToolTipText => IsUnlocked
            ? $"{Title} — {Description} (получено {UnlockedAt:dd.MM.yyyy})"
            : $"{Title} — {Description} (ещё не получено)";
        public string UnlockedText => IsUnlocked ? $"Получено {UnlockedAt:dd.MM.yyyy}" : "🔒 Ещё не получено";
    }

    public sealed class RankInfo
    {
        public string Title { get; init; } = string.Empty;
        public string NextRankText { get; init; } = string.Empty;
        public double Progress { get; init; }
    }

    public sealed class AchievementSnapshot
    {
        public IReadOnlyList<AchievementState> Achievements { get; init; } = Array.Empty<AchievementState>();
        public IReadOnlyList<AchievementState> NewlyUnlocked { get; init; } = Array.Empty<AchievementState>();
        public IReadOnlyDictionary<int, TopicMedal> Medals { get; init; } = new Dictionary<int, TopicMedal>();
        public IReadOnlySet<int> PracticeCompletedTopics { get; init; } = new HashSet<int>();
        public RankInfo Rank { get; init; } = new RankInfo();
        public ProgressSnapshot Progress { get; init; } = ProgressCalculator.Build(Array.Empty<QuizAttemptResult>(), 0);
        public IReadOnlyList<TitleState> Titles { get; init; } = Array.Empty<TitleState>();
        public TitleState SelectedTitle { get; init; }

        /// <summary>Название ранга, полученного с прошлого обновления; пусто, если ранг не менялся.</summary>
        public string NewRankTitle { get; init; } = string.Empty;

        public int UnlockedCount => Achievements.Count(a => a.IsUnlocked);
    }

    /// <summary>
    /// Медали за темы, ранг, серии, достижения и титулы. Всё считается по course_attempt и course_exercise,
    /// даты получения достижений хранятся в course_achievement, выбранный титул — в course_profile.
    /// </summary>
    public sealed class AchievementService
    {
        public const string FirstStep = "first-step";
        public const string Sniper = "sniper";
        public const string Persistent = "persistent";
        public const string ProcessArchitect = "process-architect";
        public const string BugHunter = "bug-hunter";
        public const string SeniorStreak = "senior-streak";
        public const string Equator = "equator";
        public const string Graduate = "graduate";
        public const string GoldCollection = "gold-collection";
        public const string StreakTwo = "streak-2";
        public const string StreakThree = "streak-3";
        public const string StreakFive = "streak-5";
        public const string Flawless = "flawless";
        public const string Perfectionist = "perfectionist";
        public const string Careful = "careful";
        public const string Unbreakable = "unbreakable";

        /// <summary>Достигнутые ранги хранятся в course_achievement с этим префиксом, чтобы поздравлять один раз.</summary>
        public const string RankKeyPrefix = "rank:";
        public const string StartRankTitle = "Стажёр";

        public static readonly IReadOnlyList<AchievementDefinition> Definitions = new[]
        {
            new AchievementDefinition(FirstStep, "👣", "Первый шаг", "Сдать первый опрос", TopicMedal.Bronze),
            new AchievementDefinition(Sniper, "🎯", "Снайпер", "Пройти любой опрос без единой ошибки", TopicMedal.Silver),
            new AchievementDefinition(Persistent, "💪", "Не сдаюсь", "Сдать тему после проваленной попытки", TopicMedal.Bronze),
            new AchievementDefinition(ProcessArchitect, "🧩", "Архитектор процессов", "Собрать все 4 методологии в тренажёре Лекции 2", TopicMedal.Silver),
            new AchievementDefinition(BugHunter, "🐞", "Охотник за багами", "Найти все дефекты в тренажёре Лекции 4", TopicMedal.Silver),
            new AchievementDefinition(SeniorStreak, "🏅", "Сеньор-серия", "Сдать 3 темы в режиме «Сеньор»", TopicMedal.Gold),
            new AchievementDefinition(Equator, "🌓", "Экватор", "Пройти 6 тем курса", TopicMedal.Silver),
            new AchievementDefinition(Graduate, "🎓", "Выпускник QA", "Пройти все 12 тем курса", TopicMedal.Gold),
            new AchievementDefinition(GoldCollection, "🏆", "Золотая коллекция", "Получить золото во всех 12 темах", TopicMedal.Gold),
            new AchievementDefinition(StreakTwo, "🔥", "На подъёме", "Две успешные темы подряд", TopicMedal.Bronze),
            new AchievementDefinition(StreakThree, "📈", "Стабильный результат", "Три успешные темы подряд", TopicMedal.Silver),
            new AchievementDefinition(StreakFive, "🚀", "Без остановки", "Пять успешных тем подряд", TopicMedal.Gold),
            new AchievementDefinition(Flawless, "💎", "Идеальная дистанция", "Все 12 тем сданы без единого провала", TopicMedal.Gold),
            new AchievementDefinition(Perfectionist, "💯", "Перфекционист", "Получить 100% в трёх разных темах", TopicMedal.Gold),
            new AchievementDefinition(Careful, "🔍", "Внимательный тестировщик", "Сдать тему, допустив не более одной ошибки", TopicMedal.Bronze),
            new AchievementDefinition(Unbreakable, "🛡", "Непробиваемый", "Сдать пять тем с первой попытки", TopicMedal.Silver)
        };

        private readonly StudentAccountService _accountService;
        private readonly CourseContentService _contentService;

        public AchievementService(StudentAccountService accountService, CourseContentService contentService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
        }

        public static TopicMedal MedalFor(QuizDifficulty? passedDifficulty) => passedDifficulty switch
        {
            QuizDifficulty.Senior => TopicMedal.Gold,
            QuizDifficulty.Middle => TopicMedal.Silver,
            QuizDifficulty.Junior => TopicMedal.Bronze,
            _ => TopicMedal.None
        };

        public static TopicMedal TierForRank(string rankTitle) => rankTitle switch
        {
            "Junior QA" => TopicMedal.Bronze,
            "Middle QA" => TopicMedal.Silver,
            "Senior QA" or "QA Lead" => TopicMedal.Gold,
            _ => TopicMedal.Bronze
        };

        /// <summary>
        /// Пересчитывает всё, сохраняет новые достижения в MySQL и возвращает снимок с новыми и титулами.
        /// </summary>
        public async Task<AchievementSnapshot> RefreshAsync()
        {
            var topicCount = _contentService.GetTopics().Count;
            var attempts = await _accountService.GetAttemptsAsync();
            var exerciseKeys = await _accountService.GetCompletedExerciseKeysAsync();
            var stored = await _accountService.GetUnlockedAchievementsAsync();
            var selectedKey = await _accountService.GetSelectedTitleAsync();

            var progress = ProgressCalculator.Build(attempts, topicCount);

            var practiceTopics = new HashSet<int>(
                ExerciseKeys.TrainerRequirements
                    .Where(kv => kv.Value.All(exerciseKeys.Contains))
                    .Select(kv => kv.Key));

            var bugHunterDone = practiceTopics.Contains(4);
            var allTrainersDone = practiceTopics.Count == ExerciseKeys.TrainerRequirements.Count;

            var medals = new Dictionary<int, TopicMedal>();
            foreach (var topic in progress.Topics.Where(t => t.BestDifficulty.HasValue))
            {
                medals[topic.TopicNumber] = MedalFor(topic.BestDifficulty);
            }

            var earned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (progress.PassedTopics >= 1) earned.Add(FirstStep);
            if (progress.PerfectAttempts >= 1) earned.Add(Sniper);
            if (progress.FailedThenPassedTopics >= 1) earned.Add(Persistent);
            if (practiceTopics.Contains(2)) earned.Add(ProcessArchitect);
            if (bugHunterDone) earned.Add(BugHunter);
            if (progress.GoldTopics >= 3) earned.Add(SeniorStreak);
            if (progress.PassedTopics >= 6) earned.Add(Equator);
            if (topicCount > 0 && progress.PassedTopics >= topicCount) earned.Add(Graduate);
            if (topicCount > 0 && progress.GoldTopics >= topicCount) earned.Add(GoldCollection);
            if (progress.BestStreak >= 2) earned.Add(StreakTwo);
            if (progress.BestStreak >= 3) earned.Add(StreakThree);
            if (progress.BestStreak >= 5) earned.Add(StreakFive);
            if (topicCount > 0 && progress.PassedTopics == topicCount && !progress.HadAnyFailure) earned.Add(Flawless);
            if (progress.PerfectTopics >= 3) earned.Add(Perfectionist);
            if (progress.CarefulTopics >= 1) earned.Add(Careful);
            if (progress.FirstTryPasses >= 5) earned.Add(Unbreakable);

            var now = DateTime.Now;
            var newlyUnlocked = new List<AchievementState>();
            var states = new List<AchievementState>();

            foreach (var definition in Definitions)
            {
                DateTime? unlockedAt = null;
                if (stored.TryGetValue(definition.Key, out var date))
                {
                    unlockedAt = date;
                }
                else if (earned.Contains(definition.Key))
                {
                    unlockedAt = now;
                    try
                    {
                        await _accountService.SaveUnlockedAchievementAsync(definition.Key, now);
                    }
                    catch
                    {
                        // Достижение всё равно покажем; сохранится при следующем обновлении.
                    }
                }

                var state = new AchievementState(definition, unlockedAt);
                states.Add(state);
                if (unlockedAt.HasValue && !stored.ContainsKey(definition.Key))
                {
                    newlyUnlocked.Add(state);
                }
            }

            var titles = TitleCatalog.Evaluate(
                progress,
                bugHunterDone,
                allTrainersDone,
                practiceTopics.Contains(2),
                selectedKey);
            var rank = BuildRank(progress.PassedTopics, progress.GoldTopics, topicCount, allTrainersDone);

            var newRankTitle = string.Empty;
            var rankKey = RankKeyPrefix + rank.Title;
            if (rank.Title != StartRankTitle && !stored.ContainsKey(rankKey))
            {
                try
                {
                    await _accountService.SaveUnlockedAchievementAsync(rankKey, now);
                    newRankTitle = rank.Title;
                }
                catch
                {
                    // Без сохранения не поздравляем, иначе поздравление повторялось бы при каждом входе.
                }
            }

            return new AchievementSnapshot
            {
                Achievements = states,
                NewlyUnlocked = newlyUnlocked,
                Medals = medals,
                PracticeCompletedTopics = practiceTopics,
                NewRankTitle = newRankTitle,
                Rank = rank,
                Progress = progress,
                Titles = titles,
                SelectedTitle = titles.FirstOrDefault(t => t.IsSelected)
            };
        }

        private static RankInfo BuildRank(int passed, int gold, int topicCount, bool allTrainersDone)
        {
            if (topicCount > 0 && gold >= topicCount && allTrainersDone)
            {
                return new RankInfo { Title = "QA Lead", NextRankText = "Максимальный ранг. Курс пройден идеально!", Progress = 1 };
            }

            (string Title, int From, int To, string Next)[] ranks =
            {
                (StartRankTitle, 0, 3, "Junior QA"),
                ("Junior QA", 3, 6, "Middle QA"),
                ("Middle QA", 6, 10, "Senior QA"),
            };

            foreach (var rank in ranks)
            {
                if (passed < rank.To)
                {
                    var left = rank.To - passed;
                    return new RankInfo
                    {
                        Title = rank.Title,
                        NextRankText = $"До ранга {rank.Next}: ещё {left} {TopicsWord(left)}",
                        Progress = (double)(passed - rank.From) / (rank.To - rank.From)
                    };
                }
            }

            var goldLeft = Math.Max(0, topicCount - gold);
            return new RankInfo
            {
                Title = "Senior QA",
                NextRankText = allTrainersDone
                    ? $"До ранга QA Lead: тем без золота — {goldLeft}"
                    : $"До ранга QA Lead: тем без золота — {goldLeft}, плюс все тренажёры",
                Progress = topicCount > 0 ? (double)gold / topicCount : 0
            };
        }

        private static string TopicsWord(int n)
        {
            var mod10 = n % 10;
            var mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return "тема";
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return "темы";
            return "тем";
        }
    }
}
