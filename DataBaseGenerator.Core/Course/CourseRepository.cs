using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;

namespace DataBaseGenerator.Core.Course
{
    /// <summary>
    /// Работа с таблицами курса в MySQL студента: course_student и course_attempt.
    /// Таблицы создаются при первом обращении (CREATE TABLE IF NOT EXISTS).
    /// </summary>
    public sealed class CourseRepository
    {
        private const int DuplicateKeyErrorNumber = 1062;

        private static readonly string[] SchemaScripts =
        {
            @"CREATE TABLE IF NOT EXISTS course_student (
                id INT AUTO_INCREMENT PRIMARY KEY,
                login VARCHAR(32) NOT NULL UNIQUE,
                last_name VARCHAR(64) NOT NULL,
                first_name VARCHAR(64) NOT NULL,
                middle_name VARCHAR(64) NOT NULL DEFAULT '',
                phone VARCHAR(16) NOT NULL,
                group_number VARCHAR(32) NOT NULL,
                password_hash VARBINARY(64) NOT NULL,
                password_salt VARBINARY(32) NOT NULL,
                created_at DATETIME NOT NULL
            ) DEFAULT CHARSET = utf8mb4",

            @"CREATE TABLE IF NOT EXISTS course_attempt (
                id INT AUTO_INCREMENT PRIMARY KEY,
                student_id INT NOT NULL,
                topic_number INT NOT NULL,
                score INT NOT NULL,
                total INT NOT NULL,
                passed TINYINT NOT NULL,
                difficulty VARCHAR(16) NOT NULL DEFAULT 'junior',
                finished_at DATETIME NOT NULL,
                INDEX idx_student_topic (student_id, topic_number)
            ) DEFAULT CHARSET = utf8mb4",

            @"CREATE TABLE IF NOT EXISTS course_unlock (
                student_id INT NOT NULL,
                topic_number INT NOT NULL,
                unlocked_at DATETIME NOT NULL,
                PRIMARY KEY (student_id, topic_number)
            ) DEFAULT CHARSET = utf8mb4",

            @"CREATE TABLE IF NOT EXISTS course_exercise (
                student_id INT NOT NULL,
                exercise_key VARCHAR(64) NOT NULL,
                completed_at DATETIME NOT NULL,
                PRIMARY KEY (student_id, exercise_key)
            ) DEFAULT CHARSET = utf8mb4",

            @"CREATE TABLE IF NOT EXISTS course_achievement (
                student_id INT NOT NULL,
                achievement_key VARCHAR(64) NOT NULL,
                unlocked_at DATETIME NOT NULL,
                PRIMARY KEY (student_id, achievement_key)
            ) DEFAULT CHARSET = utf8mb4",

            @"CREATE TABLE IF NOT EXISTS course_profile (
                student_id INT NOT NULL PRIMARY KEY,
                selected_title VARCHAR(64) NOT NULL DEFAULT ''
            ) DEFAULT CHARSET = utf8mb4"
        };

        private readonly string _connectionString;

        public CourseRepository(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        /// <summary>
        /// Проверяет подключение и создаёт таблицы курса, если их ещё нет.
        /// Бросает исключение, если база недоступна.
        /// </summary>
        public async Task EnsureSchemaAsync(CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);

            foreach (var script in SchemaScripts)
            {
                await using var command = new MySqlCommand(script, connection);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await EnsureAttemptDifficultyColumnAsync(connection, cancellationToken);
        }

        /// <summary>
        /// Миграция для баз, где course_attempt создана до появления режимов: добавляет колонку difficulty.
        /// </summary>
        private static async Task EnsureAttemptDifficultyColumnAsync(MySqlConnection connection, CancellationToken cancellationToken)
        {
            await using var check = new MySqlCommand(@"
                SELECT COUNT(*) FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'course_attempt' AND COLUMN_NAME = 'difficulty'",
                connection);

            var exists = Convert.ToInt64(await check.ExecuteScalarAsync(cancellationToken)) > 0;
            if (exists)
            {
                return;
            }

            await using var alter = new MySqlCommand(
                "ALTER TABLE course_attempt ADD COLUMN difficulty VARCHAR(16) NOT NULL DEFAULT 'junior' AFTER passed",
                connection);
            await alter.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<bool> HasAnyStudentAsync(CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand("SELECT COUNT(*) FROM course_student", connection);

            var count = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
            return count > 0;
        }

        public async Task<RegistrationResult> RegisterStudentAsync(StudentRegistration registration, CancellationToken cancellationToken = default)
        {
            if (registration == null) throw new ArgumentNullException(nameof(registration));

            var salt = PasswordHasher.CreateSalt();
            var hash = PasswordHasher.Hash(registration.Password, salt);

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                INSERT INTO course_student
                    (login, last_name, first_name, middle_name, phone, group_number, password_hash, password_salt, created_at)
                VALUES
                    (@login, @lastName, @firstName, @middleName, @phone, @groupNumber, @passwordHash, @passwordSalt, @createdAt)",
                connection);

            command.Parameters.AddWithValue("@login", registration.Login.Trim());
            command.Parameters.AddWithValue("@lastName", registration.LastName.Trim());
            command.Parameters.AddWithValue("@firstName", registration.FirstName.Trim());
            command.Parameters.AddWithValue("@middleName", (registration.MiddleName ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@phone", registration.Phone.Trim());
            command.Parameters.AddWithValue("@groupNumber", registration.GroupNumber.Trim());
            command.Parameters.AddWithValue("@passwordHash", hash);
            command.Parameters.AddWithValue("@passwordSalt", salt);
            command.Parameters.AddWithValue("@createdAt", DateTime.Now);

            try
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
                return RegistrationResult.Created;
            }
            catch (MySqlException ex) when (ex.Number == DuplicateKeyErrorNumber)
            {
                return RegistrationResult.LoginTaken;
            }
        }

        /// <summary>
        /// Возвращает студента, если логин существует и пароль совпадает; иначе null.
        /// </summary>
        public async Task<CourseStudent> VerifyLoginAsync(string login, string password, CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT id, login, last_name, first_name, middle_name, phone, group_number,
                       password_hash, password_salt, created_at
                FROM course_student
                WHERE login = @login",
                connection);

            command.Parameters.AddWithValue("@login", (login ?? string.Empty).Trim());

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            var storedHash = (byte[])reader["password_hash"];
            var storedSalt = (byte[])reader["password_salt"];

            if (!PasswordHasher.Verify(password, storedSalt, storedHash))
            {
                return null;
            }

            return ReadStudent(reader);
        }

        /// <summary>
        /// Поиск студента по логину (используется для автовхода при «Запомнить меня»).
        /// </summary>
        public async Task<CourseStudent> FindByLoginAsync(string login, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(login))
            {
                return null;
            }

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT id, login, last_name, first_name, middle_name, phone, group_number, created_at
                FROM course_student
                WHERE login = @login",
                connection);

            command.Parameters.AddWithValue("@login", login.Trim());

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ReadStudent(reader);
        }

        private static CourseStudent ReadStudent(MySqlDataReader reader)
        {
            return new CourseStudent
            {
                Id = Convert.ToInt32(reader["id"]),
                Login = Convert.ToString(reader["login"]),
                LastName = Convert.ToString(reader["last_name"]),
                FirstName = Convert.ToString(reader["first_name"]),
                MiddleName = Convert.ToString(reader["middle_name"]),
                Phone = Convert.ToString(reader["phone"]),
                GroupNumber = Convert.ToString(reader["group_number"]),
                CreatedAt = Convert.ToDateTime(reader["created_at"])
            };
        }

        public async Task SaveAttemptAsync(int studentId, QuizAttemptResult result, CancellationToken cancellationToken = default)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                INSERT INTO course_attempt (student_id, topic_number, score, total, passed, difficulty, finished_at)
                VALUES (@studentId, @topicNumber, @score, @total, @passed, @difficulty, @finishedAt)",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);
            command.Parameters.AddWithValue("@topicNumber", result.TopicNumber);
            command.Parameters.AddWithValue("@score", result.Score);
            command.Parameters.AddWithValue("@total", result.Total);
            command.Parameters.AddWithValue("@passed", result.Passed ? 1 : 0);
            command.Parameters.AddWithValue("@difficulty", QuizDifficultyRules.ToCode(result.Difficulty));
            command.Parameters.AddWithValue("@finishedAt", result.FinishedAt);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        /// <summary>
        /// По каждой лекции, которую студент сдал, возвращает лучший сданный режим.
        /// Уровень N открыт, если N = 1 или лекция N-1 есть в этом словаре.
        /// </summary>
        public async Task<Dictionary<int, QuizDifficulty>> GetBestPassedLevelsAsync(int studentId, CancellationToken cancellationToken = default)
        {
            var result = new Dictionary<int, QuizDifficulty>();

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT topic_number, difficulty
                FROM course_attempt
                WHERE student_id = @studentId AND passed = 1",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var topicNumber = Convert.ToInt32(reader["topic_number"]);
                var difficulty = QuizDifficultyRules.FromCode(Convert.ToString(reader["difficulty"]));

                if (!result.TryGetValue(topicNumber, out var best) || difficulty > best)
                {
                    result[topicNumber] = difficulty;
                }
            }

            return result;
        }

        public async Task<HashSet<int>> GetUnlockedTopicNumbersAsync(int studentId, CancellationToken cancellationToken = default)
        {
            var result = new HashSet<int>();

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT topic_number
                FROM course_unlock
                WHERE student_id = @studentId",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Add(Convert.ToInt32(reader["topic_number"]));
            }

            return result;
        }

        public async Task SaveUnlockedTopicAsync(int studentId, int topicNumber, CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                INSERT IGNORE INTO course_unlock (student_id, topic_number, unlocked_at)
                VALUES (@studentId, @topicNumber, @unlockedAt)",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);
            command.Parameters.AddWithValue("@topicNumber", topicNumber);
            command.Parameters.AddWithValue("@unlockedAt", DateTime.Now);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<List<QuizAttemptResult>> GetAttemptsAsync(int studentId, CancellationToken cancellationToken = default)
        {
            var result = new List<QuizAttemptResult>();

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT topic_number, score, total, passed, difficulty, finished_at
                FROM course_attempt
                WHERE student_id = @studentId
                ORDER BY finished_at, id",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Add(new QuizAttemptResult
                {
                    TopicNumber = Convert.ToInt32(reader["topic_number"]),
                    Score = Convert.ToInt32(reader["score"]),
                    Total = Convert.ToInt32(reader["total"]),
                    Passed = Convert.ToInt32(reader["passed"]) == 1,
                    Difficulty = QuizDifficultyRules.FromCode(Convert.ToString(reader["difficulty"])),
                    FinishedAt = Convert.ToDateTime(reader["finished_at"])
                });
            }

            return result;
        }

        public async Task<Dictionary<string, DateTime>> GetUnlockedAchievementsAsync(int studentId, CancellationToken cancellationToken = default)
        {
            var result = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT achievement_key, unlocked_at
                FROM course_achievement
                WHERE student_id = @studentId",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var key = Convert.ToString(reader["achievement_key"]);
                if (!string.IsNullOrEmpty(key))
                {
                    result[key] = Convert.ToDateTime(reader["unlocked_at"]);
                }
            }

            return result;
        }

        public async Task SaveUnlockedAchievementAsync(int studentId, string achievementKey, DateTime unlockedAt, CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                INSERT IGNORE INTO course_achievement (student_id, achievement_key, unlocked_at)
                VALUES (@studentId, @achievementKey, @unlockedAt)",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);
            command.Parameters.AddWithValue("@achievementKey", achievementKey);
            command.Parameters.AddWithValue("@unlockedAt", unlockedAt);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<string> GetSelectedTitleAsync(int studentId, CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(
                "SELECT selected_title FROM course_profile WHERE student_id = @studentId",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);

            var value = await command.ExecuteScalarAsync(cancellationToken);
            return value == null || value == DBNull.Value ? string.Empty : Convert.ToString(value);
        }

        public async Task SetSelectedTitleAsync(int studentId, string titleKey, CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                INSERT INTO course_profile (student_id, selected_title)
                VALUES (@studentId, @titleKey)
                ON DUPLICATE KEY UPDATE selected_title = VALUES(selected_title)",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);
            command.Parameters.AddWithValue("@titleKey", titleKey ?? string.Empty);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<HashSet<string>> GetCompletedExerciseKeysAsync(int studentId, CancellationToken cancellationToken = default)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT exercise_key
                FROM course_exercise
                WHERE student_id = @studentId",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var key = Convert.ToString(reader["exercise_key"]);
                if (!string.IsNullOrEmpty(key))
                {
                    result.Add(key);
                }
            }

            return result;
        }

        public async Task SaveCompletedExerciseAsync(int studentId, string exerciseKey, CancellationToken cancellationToken = default)
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                INSERT IGNORE INTO course_exercise (student_id, exercise_key, completed_at)
                VALUES (@studentId, @exerciseKey, @completedAt)",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);
            command.Parameters.AddWithValue("@exerciseKey", exerciseKey);
            command.Parameters.AddWithValue("@completedAt", DateTime.Now);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<MySqlConnection> OpenAsync(CancellationToken cancellationToken)
        {
            var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
    }
}
