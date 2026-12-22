using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Course.Achievements;
using DataBaseGenerator.UI.Wpf.Course.Content;
using DataBaseGenerator.UI.Wpf.Course.Training;
using System.Collections.Generic;

namespace DataBaseGenerator.UI.Wpf.Course.Progress
{
    /// <summary>Строка таблицы «по темам».</summary>
    public sealed class ProgressTopicRow
    {
        public ProgressTopicRow(int number, string title, string status, string details)
        {
            Number = number;
            Title = title;
            Status = status;
            Details = details;
        }

        public int Number { get; }
        public string Title { get; }
        public string Status { get; }
        public string Details { get; }
        public string Heading => $"Лекция {Number}. {Title}";
    }

    public partial class ProgressViewModel : ObservableObject
    {
        private readonly CourseContentService _contentService;
        private readonly AchievementService _achievementService;
        private readonly StudentAccountService _accountService;

        public ProgressViewModel(
            CourseContentService contentService,
            AchievementService achievementService,
            StudentAccountService accountService)
        {
            _contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
            _achievementService = achievementService ?? throw new ArgumentNullException(nameof(achievementService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        }

        public event Action BackToMapRequested;

        public ObservableCollection<ProgressTopicRow> TopicRows { get; } = new ObservableCollection<ProgressTopicRow>();

        public ObservableCollection<TitleState> Titles { get; } = new ObservableCollection<TitleState>();

        [ObservableProperty]
        private string _studentName = string.Empty;

        [ObservableProperty]
        private string _topicsPassedText = "—";

        [ObservableProperty]
        private string _averageText = "—";

        [ObservableProperty]
        private string _attemptsText = "—";

        [ObservableProperty]
        private string _trainersText = "—";

        [ObservableProperty]
        private string _medalsText = "—";

        [ObservableProperty]
        private string _achievementsText = "—";

        [ObservableProperty]
        private string _streakText = string.Empty;

        [ObservableProperty]
        private string _bestText = string.Empty;

        [ObservableProperty]
        private string _attentionText = string.Empty;

        [ObservableProperty]
        private string _selectedTitleText = string.Empty;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        public async Task LoadAsync()
        {
            ErrorMessage = string.Empty;

            try
            {
                var snapshot = await _achievementService.RefreshAsync();
                var topics = _contentService.GetTopics();
                var titleByNumber = topics.ToDictionary(t => t.Number, t => t.Title);
                var p = snapshot.Progress;

                StudentName = _accountService.CurrentStudent?.FullName ?? string.Empty;

                TopicsPassedText = $"{p.PassedTopics} из {p.TopicCount}";
                AverageText = p.PassedAttempts > 0 ? $"{p.AveragePassedPercent}%" : "—";
                AttemptsText = p.TotalAttempts.ToString();
                TrainersText = $"{snapshot.PracticeCompletedTopics.Count} из {ExerciseKeys.TrainerRequirements.Count}";

                var gold = snapshot.Medals.Values.Count(m => m == TopicMedal.Gold);
                var silver = snapshot.Medals.Values.Count(m => m == TopicMedal.Silver);
                var bronze = snapshot.Medals.Values.Count(m => m == TopicMedal.Bronze);
                MedalsText = $"★★★ {gold}  ·  ★★ {silver}  ·  ★ {bronze}";

                AchievementsText = $"{snapshot.UnlockedCount} из {snapshot.Achievements.Count}";
                StreakText = $"Текущая серия: {p.CurrentStreak} подряд · лучшая: {p.BestStreak}";

                BestText = p.Best == null
                    ? "Пока нет попыток"
                    : $"{TopicName(titleByNumber, p.Best.TopicNumber)} — {p.Best.BestPercent}%";

                AttentionText = p.NeedsAttention == null
                    ? "Нужно начать хотя бы две темы, чтобы сравнить результаты"
                    : $"{TopicName(titleByNumber, p.NeedsAttention.TopicNumber)} — средний {p.NeedsAttention.AveragePercent}%, провалов: {p.NeedsAttention.FailedAttempts}";

                Titles.Clear();
                foreach (var title in snapshot.Titles)
                {
                    Titles.Add(title);
                }

                SelectedTitleText = snapshot.SelectedTitle != null
                    ? $"Выбранный титул: {snapshot.SelectedTitle.Name}"
                    : "Титул не выбран. Выберите один из открытых ниже.";

                TopicRows.Clear();
                foreach (var topic in p.Topics)
                {
                    var title = titleByNumber.TryGetValue(topic.TopicNumber, out var name) ? name : string.Empty;

                    var status = topic.Passed
                        ? $"✓ Сдана · {QuizDifficultyRules.Title(topic.BestDifficulty ?? QuizDifficulty.Junior)}"
                        : topic.Attempts > 0 ? "Не сдана" : "Не начата";

                    var details = topic.Attempts == 0
                        ? "Попыток нет"
                        : $"Попыток: {topic.Attempts} · лучший {topic.BestPercent}% · средний {topic.AveragePercent}%";

                    TopicRows.Add(new ProgressTopicRow(topic.TopicNumber, title, status, details));
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось загрузить прогресс: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task SelectTitleAsync(TitleState title)
        {
            if (title == null || !title.IsUnlocked && !title.IsSelected)
            {
                return;
            }

            try
            {
                var key = title.IsSelected ? string.Empty : title.Key;
                await _accountService.SetSelectedTitleAsync(key);
                await LoadAsync();
                StatusMessage = key.Length == 0 ? "Титул снят." : $"Титул «{title.Name}» выбран.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось сохранить титул: {ex.Message}";
            }
        }

        [RelayCommand]
        private void BackToMap()
        {
            BackToMapRequested?.Invoke();
        }

        private static string TopicName(IDictionary<int, string> titles, int number)
        {
            return titles.TryGetValue(number, out var name)
                ? $"Лекция {number}. {name}"
                : $"Лекция {number}";
        }
    }
}
