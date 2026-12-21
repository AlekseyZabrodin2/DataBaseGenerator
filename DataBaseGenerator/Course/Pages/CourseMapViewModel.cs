using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Course.Content;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public enum CourseTopicStatus
    {
        Locked,
        Open,
        Passed
    }

    /// <summary>Пункт выпадающего списка режимов.</summary>
    public sealed class QuizDifficultyItem
    {
        public QuizDifficultyItem(QuizDifficulty value)
        {
            Value = value;
            Title = QuizDifficultyRules.Title(value);
        }

        public QuizDifficulty Value { get; }

        public string Title { get; }
    }

    public partial class CourseTopicItemViewModel : ObservableObject
    {
        public CourseTopicItemViewModel(
            CourseTopic topic,
            CourseTopicStatus status,
            QuizDifficulty? passedDifficulty,
            QuizDifficulty difficulty)
        {
            Topic = topic;
            Status = status;
            PassedDifficulty = passedDifficulty;
            _difficulty = difficulty;
        }

        public CourseTopic Topic { get; }

        public CourseTopicStatus Status { get; }

        /// <summary>Лучший сданный режим по этой лекции; null, если лекция не сдана.</summary>
        public QuizDifficulty? PassedDifficulty { get; }

        /// <summary>Режим, выбранный на карте курса (влияет на число вопросов и порог).</summary>
        [ObservableProperty]
        private QuizDifficulty _difficulty;

        partial void OnDifficultyChanged(QuizDifficulty value)
        {
            OnPropertyChanged(nameof(QuestionsCount));
            OnPropertyChanged(nameof(PassPercent));
        }

        public int Number => Topic.Number;

        public string Title => Topic.Title;

        public int QuestionsCount => QuizDifficultyRules.QuestionsCount(Difficulty);

        public int PassPercent => QuizDifficultyRules.PassPercent(Difficulty);

        public bool IsUnlocked => Status != CourseTopicStatus.Locked;

        public bool IsLocked => Status == CourseTopicStatus.Locked;

        public bool IsPassed => Status == CourseTopicStatus.Passed;

        [ObservableProperty]
        private string _enteredKey = string.Empty;

        [ObservableProperty]
        private string _keyError = string.Empty;

        public string BadgeText => IsLocked ? "🔒" : Number.ToString();

        public string StatusText => Status switch
        {
            CourseTopicStatus.Passed => $"Пройден · {QuizDifficultyRules.Title(PassedDifficulty ?? QuizDifficulty.Junior)}",
            CourseTopicStatus.Open => "Открыт",
            _ => "Закрыт · нужен ключ"
        };

        public string QuizButtonText => IsPassed ? "Пройти ещё раз" : "Пройти опрос";
    }

    public partial class CourseMapViewModel : ObservableObject
    {
        private readonly CourseContentService _contentService;
        private readonly StudentAccountService _accountService;

        public CourseMapViewModel(CourseContentService contentService, StudentAccountService accountService)
        {
            _contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        }

        public event Action<CourseTopic, QuizDifficulty> OpenTopicRequested;
        public event Action<CourseTopic, QuizDifficulty> StartQuizRequested;
        public event Action<QuizDifficulty> DifficultyChanged;
        public event Action LogoutRequested;

        public ObservableCollection<CourseTopicItemViewModel> Topics { get; } = new ObservableCollection<CourseTopicItemViewModel>();

        public IReadOnlyList<QuizDifficultyItem> Difficulties { get; } =
            QuizDifficultyRules.All.Select(d => new QuizDifficultyItem(d)).ToList();

        [ObservableProperty]
        private QuizDifficulty _selectedDifficulty = QuizDifficulty.Junior;

        [ObservableProperty]
        private string _studentName = string.Empty;

        [ObservableProperty]
        private string _studentGroup = string.Empty;

        [ObservableProperty]
        private string _progressText = string.Empty;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        [ObservableProperty]
        private bool _isLoading;

        partial void OnSelectedDifficultyChanged(QuizDifficulty value)
        {
            foreach (var item in Topics)
            {
                item.Difficulty = value;
            }

            DifficultyChanged?.Invoke(value);
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            ErrorMessage = string.Empty;

            var student = _accountService.CurrentStudent;
            StudentName = student?.FullName ?? string.Empty;
            StudentGroup = string.IsNullOrWhiteSpace(student?.GroupNumber)
                ? string.Empty
                : $"Группа {student.GroupNumber}";

            try
            {
                var topics = _contentService.GetTopics();
                var passedLevels = await _accountService.GetBestPassedLevelsAsync();
                var unlockedNumbers = await _accountService.GetUnlockedTopicNumbersAsync();

                Topics.Clear();
                var passedCount = 0;

                foreach (var topic in topics)
                {
                    QuizDifficulty? passedDifficulty = null;
                    if (passedLevels.TryGetValue(topic.Number, out var best))
                    {
                        passedDifficulty = best;
                    }

                    CourseTopicStatus status;
                    if (passedDifficulty.HasValue)
                    {
                        status = CourseTopicStatus.Passed;
                        passedCount++;
                    }
                    else if (topic.Number == 1 || unlockedNumbers.Contains(topic.Number))
                    {
                        status = CourseTopicStatus.Open;
                    }
                    else
                    {
                        status = CourseTopicStatus.Locked;
                    }

                    Topics.Add(new CourseTopicItemViewModel(topic, status, passedDifficulty, SelectedDifficulty));
                }

                ProgressText = $"Пройдено уровней: {passedCount} из {topics.Count}";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось загрузить прогресс курса: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void OpenTopic(CourseTopicItemViewModel item)
        {
            if (item == null || !item.IsUnlocked)
            {
                return;
            }

            OpenTopicRequested?.Invoke(item.Topic, SelectedDifficulty);
        }

        [RelayCommand]
        private void StartQuiz(CourseTopicItemViewModel item)
        {
            if (item == null || !item.IsUnlocked)
            {
                return;
            }

            StartQuizRequested?.Invoke(item.Topic, SelectedDifficulty);
        }

        [RelayCommand]
        private async Task UnlockTopicAsync(CourseTopicItemViewModel item)
        {
            if (item == null || !item.IsLocked)
            {
                return;
            }

            item.KeyError = string.Empty;

            if (!TopicKeyHasher.Verify(item.Number, item.EnteredKey, item.Topic.UnlockKeyHash))
            {
                item.KeyError = "Неверный ключ";
                return;
            }

            try
            {
                await _accountService.UnlockTopicAsync(item.Number);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                item.KeyError = $"Ошибка: {ex.Message}";
            }
        }

        [RelayCommand]
        private void Logout()
        {
            LogoutRequested?.Invoke();
        }
    }
}
