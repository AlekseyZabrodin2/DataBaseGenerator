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
                finished_at DATETIME NOT NULL,
                INDEX idx_student_topic (student_id, topic_number)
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
                INSERT INTO course_attempt (student_id, topic_number, score, total, passed, finished_at)
                VALUES (@studentId, @topicNumber, @score, @total, @passed, @finishedAt)",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);
            command.Parameters.AddWithValue("@topicNumber", result.TopicNumber);
            command.Parameters.AddWithValue("@score", result.Score);
            command.Parameters.AddWithValue("@total", result.Total);
            command.Parameters.AddWithValue("@passed", result.Passed ? 1 : 0);
            command.Parameters.AddWithValue("@finishedAt", result.FinishedAt);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        /// <summary>
        /// Номера лекций, по которым студент хотя бы раз сдал опрос.
        /// Уровень N открыт, если N = 1 или лекция N-1 есть в этом наборе.
        /// </summary>
        public async Task<HashSet<int>> GetPassedTopicNumbersAsync(int studentId, CancellationToken cancellationToken = default)
        {
            var result = new HashSet<int>();

            await using var connection = await OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(@"
                SELECT DISTINCT topic_number
                FROM course_attempt
                WHERE student_id = @studentId AND passed = 1",
                connection);

            command.Parameters.AddWithValue("@studentId", studentId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Add(Convert.ToInt32(reader["topic_number"]));
            }

            return result;
        }

        private async Task<MySqlConnection> OpenAsync(CancellationToken cancellationToken)
        {
            var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
    }
}
