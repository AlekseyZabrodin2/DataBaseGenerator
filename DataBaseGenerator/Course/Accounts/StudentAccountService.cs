using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Service;

namespace DataBaseGenerator.UI.Wpf.Course.Accounts
{
    /// <summary>
    /// Управляет текущим студентом, подключением к таблицам курса в MySQL,
    /// регистрацией, входом, «Запомнить меня», выходом и прогрессом по уровням.
    /// </summary>
    public sealed class StudentAccountService
    {
        private readonly ApplicationSettingsService _settingsService;

        public CourseStudent CurrentStudent { get; private set; }

        public bool IsLoggedIn => CurrentStudent != null;

        public event Action CurrentStudentChanged;

        public StudentAccountService(ApplicationSettingsService settingsService)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        }

        public bool HasMySqlSettings => _settingsService.HasMySqlConnectionSettings();

        /// <summary>
        /// Проверяет подключение к MySQL и создаёт таблицы course_student и course_attempt.
        /// </summary>
        public async Task EnsureSchemaAsync(CancellationToken cancellationToken = default)
        {
            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
        }

        public async Task<bool> HasAnyStudentAsync(CancellationToken cancellationToken = default)
        {
            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            return await repo.HasAnyStudentAsync(cancellationToken);
        }

        /// <summary>
        /// Регистрирует нового студента и сразу выполняет вход.
        /// </summary>
        public async Task<RegistrationResult> RegisterAsync(
            StudentRegistration registration,
            bool rememberMe,
            CancellationToken cancellationToken = default)
        {
            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);

            var result = await repo.RegisterStudentAsync(registration, cancellationToken);
            if (result != RegistrationResult.Created)
            {
                return result;
            }

            var student = await repo.FindByLoginAsync(registration.Login, cancellationToken);
            await SetLoggedInAsync(student, rememberMe);
            return RegistrationResult.Created;
        }

        /// <summary>
        /// Проверяет логин и пароль; при успехе сохраняет текущего студента.
        /// </summary>
        public async Task<bool> LoginAsync(
            string login,
            string password,
            bool rememberMe,
            CancellationToken cancellationToken = default)
        {
            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);

            var student = await repo.VerifyLoginAsync(login, password, cancellationToken);
            if (student == null)
            {
                return false;
            }

            await SetLoggedInAsync(student, rememberMe);
            return true;
        }

        /// <summary>
        /// Пытается восстановить сессию, если в настройках включено «Запомнить меня».
        /// </summary>
        public async Task<bool> TryAutoLoginAsync(CancellationToken cancellationToken = default)
        {
            var settings = _settingsService.Settings;
            if (!settings.RememberMe || string.IsNullOrWhiteSpace(settings.StudentLogin))
            {
                return false;
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);

            var student = await repo.FindByLoginAsync(settings.StudentLogin, cancellationToken);
            if (student == null)
            {
                return false;
            }

            CurrentStudent = student;
            CurrentStudentChanged?.Invoke();
            return true;
        }

        public async Task LogoutAsync()
        {
            CurrentStudent = null;
            _settingsService.Settings.RememberMe = false;
            await _settingsService.SaveAsync();
            CurrentStudentChanged?.Invoke();
        }

        /// <summary>
        /// По каждой сданной лекции — лучший сданный режим (Джун, Мидл или Сеньор).
        /// </summary>
        public async Task<Dictionary<int, QuizDifficulty>> GetBestPassedLevelsAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                return new Dictionary<int, QuizDifficulty>();
            }

            var repo = CreateRepository();
            return await repo.GetBestPassedLevelsAsync(CurrentStudent.Id, cancellationToken);
        }

        public async Task SaveAttemptAsync(QuizAttemptResult result, CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                throw new InvalidOperationException("Студент не вошёл в систему.");
            }

            var repo = CreateRepository();
            await repo.SaveAttemptAsync(CurrentStudent.Id, result, cancellationToken);
        }

        public async Task<HashSet<int>> GetUnlockedTopicNumbersAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                return new HashSet<int>();
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            return await repo.GetUnlockedTopicNumbersAsync(CurrentStudent.Id, cancellationToken);
        }

        public async Task UnlockTopicAsync(int topicNumber, CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                throw new InvalidOperationException("Студент не вошёл в систему.");
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            await repo.SaveUnlockedTopicAsync(CurrentStudent.Id, topicNumber, cancellationToken);
        }

        public async Task<List<QuizAttemptResult>> GetAttemptsAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                return new List<QuizAttemptResult>();
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            return await repo.GetAttemptsAsync(CurrentStudent.Id, cancellationToken);
        }

        public async Task<Dictionary<string, DateTime>> GetUnlockedAchievementsAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                return new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            return await repo.GetUnlockedAchievementsAsync(CurrentStudent.Id, cancellationToken);
        }

        public async Task SaveUnlockedAchievementAsync(string achievementKey, DateTime unlockedAt, CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null || string.IsNullOrWhiteSpace(achievementKey))
            {
                return;
            }

            var repo = CreateRepository();
            await repo.SaveUnlockedAchievementAsync(CurrentStudent.Id, achievementKey, unlockedAt, cancellationToken);
        }

        public async Task<string> GetSelectedTitleAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                return string.Empty;
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            return await repo.GetSelectedTitleAsync(CurrentStudent.Id, cancellationToken);
        }

        public async Task SetSelectedTitleAsync(string titleKey, CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                throw new InvalidOperationException("Студент не вошёл в систему.");
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            await repo.SetSelectedTitleAsync(CurrentStudent.Id, titleKey ?? string.Empty, cancellationToken);
        }

        public async Task<HashSet<string>> GetCompletedExerciseKeysAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null)
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            return await repo.GetCompletedExerciseKeysAsync(CurrentStudent.Id, cancellationToken);
        }

        public async Task SaveCompletedExerciseAsync(string exerciseKey, CancellationToken cancellationToken = default)
        {
            if (CurrentStudent == null || string.IsNullOrWhiteSpace(exerciseKey))
            {
                return;
            }

            var repo = CreateRepository();
            await repo.EnsureSchemaAsync(cancellationToken);
            await repo.SaveCompletedExerciseAsync(CurrentStudent.Id, exerciseKey, cancellationToken);
        }

        private async Task SetLoggedInAsync(CourseStudent student, bool rememberMe)
        {
            CurrentStudent = student;
            _settingsService.Settings.StudentLogin = student?.Login ?? string.Empty;
            _settingsService.Settings.RememberMe = rememberMe;
            await _settingsService.SaveAsync();
            CurrentStudentChanged?.Invoke();
        }

        private CourseRepository CreateRepository()
        {
            return new CourseRepository(_settingsService.BuildMySqlConnectionString());
        }
    }
}
