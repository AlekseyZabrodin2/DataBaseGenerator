using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Course.Achievements;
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
            QuizDifficulty difficulty,
            bool hasPractice)
        {
            Topic = topic;
            Status = status;
            PassedDifficulty = passedDifficulty;
            _difficulty = difficulty;
            Medal = AchievementService.MedalFor(passedDifficulty);
            HasPractice = hasPractice;
        }

        public CourseTopic Topic { get; }

        public TopicMedal Medal { get; }

        public bool HasMedal => Medal != TopicMedal.None;

        public string MedalText => Medal switch
        {
            TopicMedal.Bronze => "★",
            TopicMedal.Silver => "★★",
            TopicMedal.Gold => "★★★",
            _ => string.Empty
        };

        public string MedalToolTip => Medal switch
        {
            TopicMedal.Gold => "Золото: опрос сдан в режиме «Сеньор»",
            TopicMedal.Silver => "Серебро: опрос сдан в режиме «Мидл» (золото — за «Сеньор»)",
            TopicMedal.Bronze => "Бронза: опрос сдан в режиме «Джун» (серебро — за «Мидл»)",
            _ => string.Empty
        };

        /// <summary>Практический тренажёр темы выполнен полностью.</summary>
        public bool HasPractice { get; }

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
        private readonly AchievementService _achievementService;

        public CourseMapViewModel(
            CourseContentService contentService,
            StudentAccountService accountService,
            AchievementService achievementService)
        {
            _contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _achievementService = achievementService ?? throw new ArgumentNullException(nameof(achievementService));
        }

        public event Action<CourseTopic, QuizDifficulty> OpenTopicRequested;
        public event Action<CourseTopic, QuizDifficulty> StartQuizRequested;
        public event Action<QuizDifficulty> DifficultyChanged;
        public event Action LogoutRequested;
        public event Action AchievementsRequested;
        public event Action ProgressRequested;

        public ObservableCollection<CourseTopicItemViewModel> Topics { get; } = new ObservableCollection<CourseTopicItemViewModel>();

        public ObservableCollection<AchievementState> Achievements { get; } = new ObservableCollection<AchievementState>();

        [ObservableProperty]
        private string _rankTitle = string.Empty;

        [ObservableProperty]
        private string _rankNextText = string.Empty;

        [ObservableProperty]
        private double _rankProgress;

        [ObservableProperty]
        private string _achievementsSummary = string.Empty;

        [ObservableProperty]
        private string _streakText = string.Empty;

        [ObservableProperty]
        private string _studentTitle = string.Empty;

        [ObservableProperty]
        private string _newAchievementsText = string.Empty;

        [ObservableProperty]
        private bool _hasNewAchievements;

        private sealed record CelebrationItem(string Header, string Icon, string Title, string Text, TopicMedal Tier);

        private readonly Queue<CelebrationItem> _celebrations = new Queue<CelebrationItem>();

        /// <summary>Показана очередная праздничная карточка (code-behind запускает анимацию и конфетти).</summary>
        public event Action CelebrationStarted;

        [ObservableProperty]
        private bool _isCelebrationVisible;

        [ObservableProperty]
        private string _celebrationHeader = string.Empty;

        [ObservableProperty]
        private string _celebrationIcon = string.Empty;

        [ObservableProperty]
        private string _celebrationTitle = string.Empty;

        [ObservableProperty]
        private string _celebrationText = string.Empty;

        [ObservableProperty]
        private TopicMedal _celebrationTier = TopicMedal.Gold;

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
                var snapshot = await LoadAchievementsAsync();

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

                    var hasPractice = snapshot?.PracticeCompletedTopics.Contains(topic.Number) == true;
                    Topics.Add(new CourseTopicItemViewModel(topic, status, passedDifficulty, SelectedDifficulty, hasPractice));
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

        private async Task<AchievementSnapshot> LoadAchievementsAsync()
        {
            try
            {
                var snapshot = await _achievementService.RefreshAsync();

                Achievements.Clear();
                foreach (var achievement in snapshot.Achievements.Where(a => a.IsUnlocked))
                {
                    Achievements.Add(achievement);
                }

                RankTitle = snapshot.Rank.Title;
                RankNextText = snapshot.Rank.NextRankText;
                RankProgress = snapshot.Rank.Progress * 100;
                AchievementsSummary = $"Достижения: {snapshot.UnlockedCount} из {snapshot.Achievements.Count}";
                StreakText = snapshot.Progress.CurrentStreak > 0
                    ? $"🔥 Серия: {snapshot.Progress.CurrentStreak} подряд"
                    : "Серия: сдайте тему, чтобы начать";
                StudentTitle = snapshot.SelectedTitle?.Name ?? string.Empty;

                HasNewAchievements = snapshot.NewlyUnlocked.Count > 0;
                NewAchievementsText = snapshot.NewlyUnlocked.Count switch
                {
                    0 => string.Empty,
                    1 => $"🎉 Новое достижение: {snapshot.NewlyUnlocked[0].Icon} «{snapshot.NewlyUnlocked[0].Title}» — {snapshot.NewlyUnlocked[0].Description}",
                    _ => "🎉 Новые достижения: " + string.Join(", ", snapshot.NewlyUnlocked.Select(a => $"{a.Icon} «{a.Title}»"))
                };

                EnqueueCelebrations(snapshot);

                return snapshot;
            }
            catch
            {
                // Карта курса должна работать, даже если достижения не удалось посчитать.
                return null;
            }
        }

        [RelayCommand]
        private void DismissNewAchievements()
        {
            HasNewAchievements = false;
        }

        private void EnqueueCelebrations(AchievementSnapshot snapshot)
        {
            _celebrations.Clear();

            var unlocked = snapshot.NewlyUnlocked;
            if (unlocked.Count == 1)
            {
                _celebrations.Enqueue(new CelebrationItem(
                    "Новое достижение!", unlocked[0].Icon, unlocked[0].Title, unlocked[0].Description, unlocked[0].Definition.Tier));
            }
            else if (unlocked.Count > 1)
            {
                var maxTier = unlocked.Max(a => a.Definition.Tier);
                _celebrations.Enqueue(new CelebrationItem(
                    "Новые достижения!",
                    string.Join(" ", unlocked.Take(5).Select(a => a.Icon)),
                    $"Получено достижений: {unlocked.Count}",
                    string.Join(", ", unlocked.Select(a => $"«{a.Title}»")),
                    maxTier));
            }

            if (!string.IsNullOrEmpty(snapshot.NewRankTitle))
            {
                _celebrations.Enqueue(new CelebrationItem(
                    "Новый ранг!",
                    snapshot.NewRankTitle == "QA Lead" ? "👑" : "🎖",
                    snapshot.NewRankTitle,
                    snapshot.Rank.NextRankText,
                    AchievementService.TierForRank(snapshot.NewRankTitle)));
            }

            ShowNextCelebration();
        }

        private void ShowNextCelebration()
        {
            if (_celebrations.Count == 0)
            {
                IsCelebrationVisible = false;
                return;
            }

            var item = _celebrations.Dequeue();
            CelebrationHeader = item.Header;
            CelebrationIcon = item.Icon;
            CelebrationTitle = item.Title;
            CelebrationText = item.Text;
            CelebrationTier = item.Tier;
            IsCelebrationVisible = true;
            CelebrationStarted?.Invoke();
        }

        [RelayCommand]
        private void CloseCelebration()
        {
            ShowNextCelebration();
        }

        [RelayCommand]
        private void ShowAchievements()
        {
            AchievementsRequested?.Invoke();
        }

        [RelayCommand]
        private void ShowProgress()
        {
            ProgressRequested?.Invoke();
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
