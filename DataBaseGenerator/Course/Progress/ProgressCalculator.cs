using System;
using System.Collections.Generic;
using System.Linq;
using DataBaseGenerator.Core.Course;

namespace DataBaseGenerator.UI.Wpf.Course.Progress
{
    /// <summary>Сводка по одной теме, рассчитанная по истории попыток.</summary>
    public sealed class TopicProgress
    {
        public int TopicNumber { get; init; }
        public int Attempts { get; init; }
        public bool Passed { get; init; }
        public int BestPercent { get; init; }
        public int AveragePercent { get; init; }
        public int FailedAttempts { get; init; }
        public bool FirstAttemptPassed { get; init; }
        public bool FailedThenPassed { get; init; }
        public bool HasPerfectAttempt { get; init; }
        public bool HasCarefulPass { get; init; }
        public QuizDifficulty? BestDifficulty { get; init; }
    }

    /// <summary>Общая статистика студента по всем темам.</summary>
    public sealed class ProgressSnapshot
    {
        public int TopicCount { get; init; }
        public int PassedTopics { get; init; }
        public int TotalAttempts { get; init; }
        public int PassedAttempts { get; init; }
        public int AveragePassedPercent { get; init; }
        public int CurrentStreak { get; init; }
        public int BestStreak { get; init; }
        public int GoldTopics { get; init; }
        public int PerfectAttempts { get; init; }
        public int PerfectTopics { get; init; }
        public int CarefulTopics { get; init; }
        public int FirstTryPasses { get; init; }
        public int FailedThenPassedTopics { get; init; }
        public bool HadAnyFailure { get; init; }
        public IReadOnlyList<TopicProgress> Topics { get; init; } = Array.Empty<TopicProgress>();

        /// <summary>Тема с самым высоким лучшим результатом.</summary>
        public TopicProgress Best { get; init; }

        /// <summary>Тема с самым низким средним результатом (нужно хотя бы две начатые темы).</summary>
        public TopicProgress NeedsAttention { get; init; }
    }

    /// <summary>
    /// Чистый расчёт прогресса по истории попыток. Ничего не пишет и не ходит в базу.
    /// Серия — это подряд идущие по номеру пройденные темы (1, 2, 3 …).
    /// </summary>
    public static class ProgressCalculator
    {
        public static int PercentOf(QuizAttemptResult attempt)
        {
            return attempt.Total > 0 ? (int)Math.Round(attempt.Score * 100.0 / attempt.Total) : 0;
        }

        public static ProgressSnapshot Build(IReadOnlyList<QuizAttemptResult> attempts, int topicCount)
        {
            var byTopic = attempts
                .GroupBy(a => a.TopicNumber)
                .ToDictionary(g => g.Key, g => g.OrderBy(a => a.FinishedAt).ToList());

            var topics = new List<TopicProgress>();
            for (var number = 1; number <= topicCount; number++)
            {
                byTopic.TryGetValue(number, out var list);
                topics.Add(BuildTopic(number, list ?? new List<QuizAttemptResult>()));
            }

            var passedTopics = topics.Where(t => t.Passed).ToList();
            var passedNumbers = passedTopics.Select(t => t.TopicNumber).ToHashSet();
            var passedAttempts = attempts.Where(a => a.Passed).ToList();

            var bestRun = 0;
            var run = 0;
            for (var n = 1; n <= topicCount; n++)
            {
                run = passedNumbers.Contains(n) ? run + 1 : 0;
                bestRun = Math.Max(bestRun, run);
            }

            var currentRun = 0;
            if (passedNumbers.Count > 0)
            {
                for (var n = passedNumbers.Max(); n >= 1 && passedNumbers.Contains(n); n--)
                {
                    currentRun++;
                }
            }

            var attempted = topics.Where(t => t.Attempts > 0).ToList();

            return new ProgressSnapshot
            {
                TopicCount = topicCount,
                PassedTopics = passedTopics.Count,
                TotalAttempts = attempts.Count,
                PassedAttempts = passedAttempts.Count,
                AveragePassedPercent = passedAttempts.Count > 0
                    ? (int)Math.Round(passedAttempts.Average(a => PercentOf(a)))
                    : 0,
                CurrentStreak = currentRun,
                BestStreak = bestRun,
                GoldTopics = topics.Count(t => t.BestDifficulty == QuizDifficulty.Senior),
                PerfectAttempts = attempts.Count(a => a.Total > 0 && a.Score == a.Total),
                PerfectTopics = topics.Count(t => t.HasPerfectAttempt),
                CarefulTopics = topics.Count(t => t.HasCarefulPass),
                FirstTryPasses = topics.Count(t => t.FirstAttemptPassed),
                FailedThenPassedTopics = topics.Count(t => t.FailedThenPassed),
                HadAnyFailure = attempts.Any(a => !a.Passed),
                Topics = topics,
                Best = attempted.Count > 0
                    ? attempted.OrderByDescending(t => t.BestPercent).ThenBy(t => t.TopicNumber).First()
                    : null,
                NeedsAttention = attempted.Count >= 2
                    ? attempted.OrderBy(t => t.AveragePercent).ThenByDescending(t => t.FailedAttempts).ThenBy(t => t.TopicNumber).First()
                    : null
            };
        }

        private static TopicProgress BuildTopic(int number, IReadOnlyList<QuizAttemptResult> list)
        {
            var failedSeen = false;
            var failedThenPassed = false;
            foreach (var attempt in list)
            {
                if (!attempt.Passed)
                {
                    failedSeen = true;
                }
                else if (failedSeen)
                {
                    failedThenPassed = true;
                }
            }

            QuizDifficulty? best = null;
            foreach (var attempt in list.Where(a => a.Passed))
            {
                if (!best.HasValue || attempt.Difficulty > best.Value)
                {
                    best = attempt.Difficulty;
                }
            }

            return new TopicProgress
            {
                TopicNumber = number,
                Attempts = list.Count,
                Passed = best.HasValue,
                BestPercent = list.Count > 0 ? list.Max(a => PercentOf(a)) : 0,
                AveragePercent = list.Count > 0 ? (int)Math.Round(list.Average(a => PercentOf(a))) : 0,
                FailedAttempts = list.Count(a => !a.Passed),
                FirstAttemptPassed = list.Count > 0 && list[0].Passed,
                FailedThenPassed = failedThenPassed,
                HasPerfectAttempt = list.Any(a => a.Total > 0 && a.Score == a.Total),
                HasCarefulPass = list.Any(a => a.Passed && a.Total - a.Score <= 1),
                BestDifficulty = best
            };
        }
    }
}
