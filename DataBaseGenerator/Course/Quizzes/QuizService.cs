using System;
using System.Collections.Generic;
using System.Linq;
using DataBaseGenerator.Core.Course;

namespace DataBaseGenerator.UI.Wpf.Course.Quizzes
{
    /// <summary>
    /// Формирует случайный набор вопросов для попытки опроса, перемешивает варианты
    /// и проверяет ответы студента по хешу.
    /// </summary>
    public sealed class QuizService
    {
        private readonly Random _random = new Random();

        /// <summary>
        /// Выбирает случайные вопросы из пула (не больше размера пула) и перемешивает варианты в каждом.
        /// Возвращает новые копии объектов, чтобы не менять кэш пула.
        /// </summary>
        public List<QuizQuestion> BuildQuizQuestions(IReadOnlyList<QuizQuestion> pool, int count)
        {
            if (pool == null || pool.Count == 0 || count <= 0)
            {
                return new List<QuizQuestion>();
            }

            var take = Math.Min(count, pool.Count);
            var shuffled = pool.OrderBy(_ => _random.Next()).Take(take);

            return shuffled.Select(q => new QuizQuestion
            {
                Id = q.Id,
                Text = q.Text,
                Type = q.Type,
                AnswerHash = q.AnswerHash,
                Options = q.Options
                    .OrderBy(_ => _random.Next())
                    .Select(o => new QuizOption { Id = o.Id, Text = o.Text })
                    .ToList()
            }).ToList();
        }

        /// <summary>
        /// Подсчитывает результат попытки. Проходной балл берётся из режима (<see cref="QuizDifficultyRules"/>).
        /// </summary>
        public QuizAttemptResult Evaluate(
            CourseTopic topic,
            QuizDifficulty difficulty,
            IReadOnlyList<QuizQuestion> questions,
            IReadOnlyDictionary<string, IReadOnlyCollection<string>> selectedAnswersByQuestionId)
        {
            if (topic == null) throw new ArgumentNullException(nameof(topic));
            if (questions == null) throw new ArgumentNullException(nameof(questions));

            var total = questions.Count;
            var score = 0;

            foreach (var question in questions)
            {
                if (selectedAnswersByQuestionId != null &&
                    selectedAnswersByQuestionId.TryGetValue(question.Id, out var selected) &&
                    selected != null &&
                    QuizAnswerHasher.IsCorrect(question, selected))
                {
                    score++;
                }
            }

            var passPercent = QuizDifficultyRules.PassPercent(difficulty);
            var passed = total > 0 && score * 100 >= total * passPercent;

            return new QuizAttemptResult
            {
                TopicNumber = topic.Number,
                Score = score,
                Total = total,
                Passed = passed,
                Difficulty = difficulty,
                FinishedAt = DateTime.Now
            };
        }
    }
}
