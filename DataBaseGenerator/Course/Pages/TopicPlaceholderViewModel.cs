using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.Core.Course;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public partial class TopicPlaceholderViewModel : ObservableObject
    {
        public TopicPlaceholderViewModel(CourseTopic topic, QuizDifficulty difficulty)
        {
            Topic = topic ?? throw new ArgumentNullException(nameof(topic));
            Difficulty = difficulty;
        }

        public CourseTopic Topic { get; }

        public QuizDifficulty Difficulty { get; }

        public event Action<CourseTopic, QuizDifficulty> StartQuizRequested;
        public event Action BackToMapRequested;

        public string Heading => $"Лекция {Topic.Number}. {Topic.Title}";

        public string ModeText => $"Режим опроса: {QuizDifficultyRules.Title(Difficulty)}";

        [RelayCommand]
        private void StartQuiz()
        {
            StartQuizRequested?.Invoke(Topic, Difficulty);
        }

        [RelayCommand]
        private void BackToMap()
        {
            BackToMapRequested?.Invoke();
        }
    }
}
