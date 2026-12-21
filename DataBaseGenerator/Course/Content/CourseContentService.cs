using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using DataBaseGenerator.Core.Course;

namespace DataBaseGenerator.UI.Wpf.Course.Content
{
    /// <summary>
    /// Загружает список лекций (topics.json) и пулы вопросов (questions/topicNN.json)
    /// из встроенных ресурсов UI-сборки.
    /// </summary>
    public sealed class CourseContentService
    {
        private const string TopicsResourceName = "DataBaseGenerator.UI.Wpf.Course.Content.topics.json";
        private const string QuestionsResourcePrefix = "DataBaseGenerator.UI.Wpf.Course.Content.questions.topic";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly Assembly _assembly = typeof(CourseContentService).Assembly;
        private IReadOnlyList<CourseTopic> _topicsCache;
        private readonly Dictionary<int, IReadOnlyList<QuizQuestion>> _questionsCache = new Dictionary<int, IReadOnlyList<QuizQuestion>>();

        public IReadOnlyList<CourseTopic> GetTopics()
        {
            if (_topicsCache != null)
            {
                return _topicsCache;
            }

            var json = ReadEmbeddedText(TopicsResourceName);
            var topics = JsonSerializer.Deserialize<List<CourseTopic>>(json, JsonOptions) ?? new List<CourseTopic>();
            _topicsCache = topics.OrderBy(t => t.Number).ToList();
            return _topicsCache;
        }

        public CourseTopic GetTopic(int topicNumber)
        {
            return GetTopics().FirstOrDefault(t => t.Number == topicNumber);
        }

        public IReadOnlyList<QuizQuestion> GetQuestionPool(int topicNumber)
        {
            if (_questionsCache.TryGetValue(topicNumber, out var cached))
            {
                return cached;
            }

            var resourceName = $"{QuestionsResourcePrefix}{topicNumber:D2}.json";
            var json = ReadEmbeddedText(resourceName);
            var questions = JsonSerializer.Deserialize<List<QuizQuestion>>(json, JsonOptions) ?? new List<QuizQuestion>();
            _questionsCache[topicNumber] = questions;
            return questions;
        }

        private string ReadEmbeddedText(string resourceName)
        {
            using var stream = _assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new InvalidOperationException($"Не найден встроенный ресурс курса: {resourceName}");
            }

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
