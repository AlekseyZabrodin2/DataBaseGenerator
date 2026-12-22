using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DataBaseGenerator.UI.Wpf.Course.Achievements
{
    public partial class AchievementsViewModel : ObservableObject
    {
        private readonly AchievementService _achievementService;

        public AchievementsViewModel(AchievementService achievementService)
        {
            _achievementService = achievementService ?? throw new ArgumentNullException(nameof(achievementService));
        }

        public event Action BackToMapRequested;

        public ObservableCollection<AchievementState> Achievements { get; } = new ObservableCollection<AchievementState>();

        [ObservableProperty]
        private string _rankTitle = string.Empty;

        [ObservableProperty]
        private string _rankNextText = string.Empty;

        [ObservableProperty]
        private double _rankProgress;

        [ObservableProperty]
        private string _summary = string.Empty;

        [ObservableProperty]
        private string _medalsSummary = string.Empty;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        public async Task LoadAsync()
        {
            ErrorMessage = string.Empty;
            try
            {
                var snapshot = await _achievementService.RefreshAsync();

                Achievements.Clear();
                foreach (var achievement in snapshot.Achievements.OrderByDescending(a => a.IsUnlocked))
                {
                    Achievements.Add(achievement);
                }

                RankTitle = snapshot.Rank.Title;
                RankNextText = snapshot.Rank.NextRankText;
                RankProgress = snapshot.Rank.Progress * 100;
                Summary = $"Получено достижений: {snapshot.UnlockedCount} из {snapshot.Achievements.Count}";

                var gold = snapshot.Medals.Values.Count(m => m == TopicMedal.Gold);
                var silver = snapshot.Medals.Values.Count(m => m == TopicMedal.Silver);
                var bronze = snapshot.Medals.Values.Count(m => m == TopicMedal.Bronze);
                MedalsSummary = $"Медали за темы: золото {gold} · серебро {silver} · бронза {bronze} · тренажёров выполнено {snapshot.PracticeCompletedTopics.Count}";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось загрузить достижения: {ex.Message}";
            }
        }

        [RelayCommand]
        private void BackToMap()
        {
            BackToMapRequested?.Invoke();
        }
    }
}
