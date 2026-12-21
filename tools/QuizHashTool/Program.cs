using System.Text.Encodings.Web;
using System.Text.Json;
using DataBaseGenerator.Core.Course;

namespace QuizHashTool
{
    /// <summary>
    /// Превращает исходники вопросов (CourseSources/topicNN.source.json, с открытыми правильными ответами)
    /// в файлы для приложения (DataBaseGenerator/Course/Content/questions/topicNN.json, только answerHash).
    ///
    /// Использование:
    ///   QuizHashTool                 - папки определяются автоматически по папке CourseSources в репозитории
    ///   QuizHashTool &lt;source&gt; &lt;output&gt;  - явные пути
    ///
    /// Все файлы валидируются до записи: если хотя бы в одном найдена ошибка, ничего не записывается.
    /// </summary>
    internal static class Program
    {
        private const string SourceSuffix = ".source.json";

        private static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private static readonly JsonSerializerOptions WriteOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public static int Main(string[] args)
        {
            string sourceDir;
            string outputDir;

            try
            {
                if (args.Length >= 2)
                {
                    sourceDir = args[0];
                    outputDir = args[1];
                }
                else
                {
                    var root = FindRepositoryRoot();
                    sourceDir = Path.Combine(root, "CourseSources");
                    outputDir = Path.Combine(root, "DataBaseGenerator", "Course", "Content", "questions");
                }
            }
            catch (DirectoryNotFoundException ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 2;
            }

            if (!Directory.Exists(sourceDir))
            {
                Console.Error.WriteLine($"Папка с исходниками не найдена: {sourceDir}");
                return 2;
            }

            var files = Directory.GetFiles(sourceDir, "topic*" + SourceSuffix)
                .OrderBy(file => file, StringComparer.Ordinal)
                .ToList();

            if (files.Count == 0)
            {
                Console.Error.WriteLine($"В папке {sourceDir} нет файлов topic*{SourceSuffix}");
                return 2;
            }

            var errors = new List<string>();
            var results = new List<(string FileName, List<OutputQuestion> Questions)>();
            var totalQuestions = 0;
            var correctIsLongest = 0;

            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                List<SourceQuestion> questions;

                try
                {
                    questions = JsonSerializer.Deserialize<List<SourceQuestion>>(File.ReadAllText(file), ReadOptions)
                                ?? new List<SourceQuestion>();
                }
                catch (JsonException ex)
                {
                    errors.Add($"{fileName}: невалидный JSON: {ex.Message}");
                    continue;
                }

                errors.AddRange(Validate(fileName, questions));

                totalQuestions += questions.Count;
                correctIsLongest += questions.Count(IsCorrectTheLongest);

                results.Add((fileName, questions.Select(ToOutput).ToList()));
            }

            if (errors.Count > 0)
            {
                foreach (var error in errors)
                {
                    Console.Error.WriteLine(error);
                }

                Console.Error.WriteLine($"Ошибок: {errors.Count}. Файлы не записаны.");
                return 1;
            }

            Directory.CreateDirectory(outputDir);

            foreach (var (fileName, questions) in results)
            {
                var targetName = fileName.Replace(SourceSuffix, ".json");
                var target = Path.Combine(outputDir, targetName);

                File.WriteAllText(target, JsonSerializer.Serialize(questions, WriteOptions));
                Console.WriteLine($"{targetName}: вопросов {questions.Count}");
            }

            Console.WriteLine($"Готово. Записано в {outputDir}");

            // Если правильный вариант чаще самого длинного, студент угадает ответ по длине.
            if (totalQuestions > 0 && correctIsLongest * 4 > totalQuestions)
            {
                Console.WriteLine(
                    $"ВНИМАНИЕ: правильный вариант самый длинный в {correctIsLongest} из {totalQuestions} вопросов " +
                    "(ожидаемо не больше четверти). Выровняйте длины вариантов в CourseSources.");
            }

            return 0;
        }

        /// <summary>
        /// True, если самый длинный по тексту вариант (или один из самых длинных при равенстве) входит в правильные ответы.
        /// </summary>
        private static bool IsCorrectTheLongest(SourceQuestion question)
        {
            if (question.Options == null || question.Options.Count == 0 || question.Correct == null)
            {
                return false;
            }

            var maxLength = question.Options.Max(o => (o.Text ?? string.Empty).Trim().Length);
            return question.Options.Any(o => question.Correct.Contains(o.Id) && (o.Text ?? string.Empty).Trim().Length == maxLength);
        }

        private static IEnumerable<string> Validate(string fileName, List<SourceQuestion> questions)
        {
            var questionIds = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < questions.Count; i++)
            {
                var question = questions[i];
                var where = $"{fileName} [{i + 1}] {question.Id}";

                if (string.IsNullOrWhiteSpace(question.Id))
                {
                    yield return $"{fileName} [{i + 1}]: пустой id вопроса";
                    continue;
                }

                if (!questionIds.Add(question.Id))
                {
                    yield return $"{where}: повторяющийся id вопроса";
                }

                if (string.IsNullOrWhiteSpace(question.Text))
                {
                    yield return $"{where}: пустой текст вопроса";
                }

                if (question.Type != QuizQuestionType.Single && question.Type != QuizQuestionType.Multiple)
                {
                    yield return $"{where}: type должен быть \"single\" или \"multiple\"";
                }

                var options = question.Options ?? new List<SourceOption>();
                if (options.Count < 2 || options.Count > 6)
                {
                    yield return $"{where}: вариантов должно быть от 2 до 6, сейчас {options.Count}";
                    continue;
                }

                var optionIds = options.Select(o => o.Id).ToList();
                if (optionIds.Any(string.IsNullOrWhiteSpace) || optionIds.Distinct().Count() != optionIds.Count)
                {
                    yield return $"{where}: id вариантов пустые или повторяются";
                }

                if (options.Any(o => string.IsNullOrWhiteSpace(o.Text)))
                {
                    yield return $"{where}: пустой текст варианта";
                }

                var correct = question.Correct ?? new List<string>();
                if (correct.Count == 0)
                {
                    yield return $"{where}: не указан правильный ответ (correct)";
                    continue;
                }

                if (correct.Distinct().Count() != correct.Count)
                {
                    yield return $"{where}: повторяются правильные ответы";
                }

                if (correct.Any(c => !optionIds.Contains(c)))
                {
                    yield return $"{where}: в correct есть id, которого нет в options";
                }

                if (question.Type == QuizQuestionType.Single && correct.Count != 1)
                {
                    yield return $"{where}: для single нужен ровно один правильный ответ, сейчас {correct.Count}";
                }

                if (question.Type == QuizQuestionType.Multiple && (correct.Count < 2 || correct.Count >= optionIds.Count))
                {
                    yield return $"{where}: для multiple нужно от 2 до {optionIds.Count - 1} правильных ответов, сейчас {correct.Count}";
                }
            }
        }

        private static OutputQuestion ToOutput(SourceQuestion question)
        {
            return new OutputQuestion
            {
                Id = question.Id.Trim(),
                Text = question.Text.Trim(),
                Type = question.Type,
                Options = question.Options
                    .Select(o => new OutputOption { Id = o.Id.Trim(), Text = o.Text.Trim() })
                    .ToList(),
                AnswerHash = QuizAnswerHasher.Compute(question.Id.Trim(), question.Correct.Select(c => c.Trim()))
            };
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

            while (directory != null)
            {
                if (Directory.Exists(Path.Combine(directory.FullName, "CourseSources")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException(
                "Не найдена папка CourseSources. Запустите утилиту из папки репозитория или передайте пути аргументами: QuizHashTool <source> <output>.");
        }

        private sealed class SourceQuestion
        {
            public string Id { get; set; } = string.Empty;

            public string Text { get; set; } = string.Empty;

            public string Type { get; set; } = QuizQuestionType.Single;

            public List<SourceOption> Options { get; set; } = new List<SourceOption>();

            public List<string> Correct { get; set; } = new List<string>();
        }

        private sealed class SourceOption
        {
            public string Id { get; set; } = string.Empty;

            public string Text { get; set; } = string.Empty;
        }

        private sealed class OutputQuestion
        {
            public string Id { get; set; } = string.Empty;

            public string Text { get; set; } = string.Empty;

            public string Type { get; set; } = QuizQuestionType.Single;

            public List<OutputOption> Options { get; set; } = new List<OutputOption>();

            public string AnswerHash { get; set; } = string.Empty;
        }

        private sealed class OutputOption
        {
            public string Id { get; set; } = string.Empty;

            public string Text { get; set; } = string.Empty;
        }
    }
}
