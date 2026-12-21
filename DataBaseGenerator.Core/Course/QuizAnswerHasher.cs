using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Хеш правильного ответа: SHA256(questionId + "|" + отсортированные id верных вариантов через "," + "|" + соль).
    /// Одна и та же логика используется в приложении и в утилите tools/QuizHashTool.
    /// Изменение соли или формата требует пересчёта всех answerHash.
    /// </summary>
    public static class QuizAnswerHasher
    {
        public const string Salt = "dbg-course-quiz-v1";

        public static string Compute(string questionId, IEnumerable<string> correctOptionIds)
        {
            if (questionId == null) throw new ArgumentNullException(nameof(questionId));
            if (correctOptionIds == null) throw new ArgumentNullException(nameof(correctOptionIds));

            var ids = string.Join(",", correctOptionIds
                .Distinct()
                .OrderBy(id => id, StringComparer.Ordinal));

            var payload = questionId + "|" + ids + "|" + Salt;
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// Проверяет выбор студента. Вопрос считается верным, только если выбраны все правильные варианты и ничего лишнего.
        /// </summary>
        public static bool IsCorrect(QuizQuestion question, IEnumerable<string> selectedOptionIds)
        {
            if (question == null) throw new ArgumentNullException(nameof(question));
            if (selectedOptionIds == null) throw new ArgumentNullException(nameof(selectedOptionIds));

            var candidate = Compute(question.Id, selectedOptionIds);
            if (string.IsNullOrEmpty(question.AnswerHash)) return false;

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(candidate),
                Encoding.UTF8.GetBytes(question.AnswerHash.ToLowerInvariant()));
        }
    }
}
