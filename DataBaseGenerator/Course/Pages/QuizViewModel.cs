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
using DataBaseGenerator.UI.Wpf.Course.Quizzes;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public partial class QuizOptionViewModel : ObservableObject
    {
        public string Id { get; }
        public string Text { get; }
        public bool IsMultiple { get; }
        public string GroupName { get; }

        [ObservableProperty]
        private bool _isSelected;

        public QuizOptionViewModel(string id, string text, bool isMultiple, string groupName, bool isSelected)
        {
            Id = id;
            Text = text;
            IsMultiple = isMultiple;
            GroupName = groupName;
            _isSelected = isSelected;
        }
    }

    public sealed class FailedQuestionViewModel
    {
        public int Number { get; }
        public string QuestionText { get; }
        public string SelectedAnswersText { get; }

        public FailedQuestionViewModel(int number, string questionText, string selectedAnswersText)
        {
            Number = number;
            QuestionText = questionText;
            SelectedAnswersText = selectedAnswersText;
        }
    }

    /// <summary>Кнопка номера вопроса в полосе навигации: показывает текущий, отвеченный и пропущенный.</summary>
    public partial class QuizQuestionNavItem : ObservableObject
    {
        public QuizQuestionNavItem(int index)
        {
            Index = index;
            Number = index + 1;
        }

        public int Index { get; }
        public int Number { get; }

        [ObservableProperty]
        private bool _isCurrent;

        [ObservableProperty]
        private bool _isAnswered;
    }

    public partial class QuizViewModel : ObservableObject
    {
        private readonly CourseContentService _contentService;
        private readonly QuizService _quizService;
        private readonly StudentAccountService _accountService;

        private CourseTopic _topic;
        private QuizDifficulty _difficulty = QuizDifficulty.Junior;
        private List<QuizQuestion> _questions = new List<QuizQuestion>();
        private readonly Dictionary<string, HashSet<string>> _selectedAnswers = new Dictionary<string, HashSet<string>>();
        private int _currentIndex;

        public QuizViewModel(
            CourseContentService contentService,
            QuizService quizService,
            StudentAccountService accountService)
        {
            _contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
            _quizService = quizService ?? throw new ArgumentNullException(nameof(quizService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        }

        public event Action BackToMapRequested;

        public ObservableCollection<QuizOptionViewModel> CurrentOptions { get; } = new ObservableCollection<QuizOptionViewModel>();

        public ObservableCollection<FailedQuestionViewModel> FailedQuestions { get; } = new ObservableCollection<FailedQuestionViewModel>();

        [ObservableProperty]
        private bool _hasFailedQuestions;

        [ObservableProperty]
        private string _topicHeading = string.Empty;

        [ObservableProperty]
        private string _progressText = string.Empty;

        [ObservableProperty]
        private int _currentQuestionNumber;

        [ObservableProperty]
        private int _totalQuestions;

        [ObservableProperty]
        private string _questionText = string.Empty;

        [ObservableProperty]
        private string _selectionHint = string.Empty;

        [ObservableProperty]
        private bool _canGoBack;

        [ObservableProperty]
        private bool _isLastQuestion;

        [ObservableProperty]
        private bool _isFinished;

        [ObservableProperty]
        private bool _isPassed;

        /// <summary>Медаль за этот результат: только при сдаче, по режиму опроса.</summary>
        [ObservableProperty]
        private TopicMedal _resultMedal = TopicMedal.None;

        public string ResultMedalText => ResultMedal switch
        {
            TopicMedal.Bronze => "★",
            TopicMedal.Silver => "★★",
            TopicMedal.Gold => "★★★",
            _ => string.Empty
        };

        [ObservableProperty]
        private string _resultTitle = string.Empty;

        [ObservableProperty]
        private string _resultDetails = string.Empty;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        [ObservableProperty]
        private bool _isBusy;

        public ObservableCollection<QuizQuestionNavItem> QuestionNavItems { get; } = new ObservableCollection<QuizQuestionNavItem>();

        [ObservableProperty]
        private bool _isFinishConfirmVisible;

        [ObservableProperty]
        private string _finishConfirmText = string.Empty;

        public void Start(CourseTopic topic, QuizDifficulty difficulty)
        {
            _topic = topic ?? throw new ArgumentNullException(nameof(topic));
            _difficulty = difficulty;
            TopicHeading = $"Лекция {topic.Number}. {topic.Title} · {QuizDifficultyRules.Title(difficulty)}";
            ErrorMessage = string.Empty;
            IsFinished = false;
            IsFinishConfirmVisible = false;
            FinishConfirmText = string.Empty;
            _selectedAnswers.Clear();
            QuestionNavItems.Clear();
            FailedQuestions.Clear();
            HasFailedQuestions = false;
            ResultMedal = TopicMedal.None;

            try
            {
                var pool = _contentService.GetQuestionPool(topic.Number);
                _questions = _quizService.BuildQuizQuestions(pool, QuizDifficultyRules.QuestionsCount(difficulty));

                if (_questions.Count == 0)
                {
                    ErrorMessage = "Для этой темы пока нет вопросов.";
                    TotalQuestions = 0;
                    CurrentOptions.Clear();
                    return;
                }

                TotalQuestions = _questions.Count;
                for (var i = 0; i < _questions.Count; i++)
                {
                    QuestionNavItems.Add(new QuizQuestionNavItem(i));
                }

                _currentIndex = 0;
                ShowCurrentQuestion();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось загрузить вопросы: {ex.Message}";
            }
        }

        [RelayCommand]
        private void PreviousQuestion()
        {
            if (_currentIndex <= 0 || IsFinished)
            {
                return;
            }

            SaveCurrentSelection();
            _currentIndex--;
            ShowCurrentQuestion();
        }

        [RelayCommand]
        private void NextQuestion()
        {
            if (_currentIndex >= _questions.Count - 1 || IsFinished)
            {
                return;
            }

            SaveCurrentSelection();
            _currentIndex++;
            ShowCurrentQuestion();
        }

        [RelayCommand]
        private void GoToQuestion(QuizQuestionNavItem item)
        {
            if (item == null || IsFinished || item.Index < 0 || item.Index >= _questions.Count)
            {
                return;
            }

            IsFinishConfirmVisible = false;
            SaveCurrentSelection();
            _currentIndex = item.Index;
            ShowCurrentQuestion();
        }

        [RelayCommand]
        private void GoToFirstUnanswered()
        {
            IsFinishConfirmVisible = false;
            var first = QuestionNavItems.FirstOrDefault(x => !x.IsAnswered);
            if (first != null)
            {
                SaveCurrentSelection();
                _currentIndex = first.Index;
                ShowCurrentQuestion();
            }
        }

        [RelayCommand]
        private async Task FinishQuizAsync()
        {
            if (IsBusy || IsFinished || _questions.Count == 0)
            {
                return;
            }

            SaveCurrentSelection();

            var unanswered = QuestionNavItems.Where(x => !x.IsAnswered).Select(x => x.Number).ToList();
            if (unanswered.Count > 0)
            {
                var numbersText = string.Join(", ", unanswered.Select(n => $"№ {n}"));
                FinishConfirmText = $"Остались вопросы без ответа ({unanswered.Count}): {numbersText}. Завершить опрос всё равно?";
                IsFinishConfirmVisible = true;
                return;
            }

            await CompleteQuizAsync();
        }

        [RelayCommand]
        private async Task ForceFinishQuizAsync()
        {
            if (IsBusy || IsFinished || _questions.Count == 0)
            {
                return;
            }

            IsFinishConfirmVisible = false;
            SaveCurrentSelection();
            await CompleteQuizAsync();
        }

        private async Task CompleteQuizAsync()
        {
            var answersMap = _selectedAnswers.ToDictionary(
                kvp => kvp.Key,
                kvp => (IReadOnlyCollection<string>)kvp.Value);

            var result = _quizService.Evaluate(_topic, _difficulty, _questions, answersMap);

            IsBusy = true;
            ErrorMessage = string.Empty;
            try
            {
                await _accountService.SaveAttemptAsync(result);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Результат подсчитан, но не удалось сохранить попытку в MySQL: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }

            var percent = result.Total > 0 ? (int)Math.Round(result.Score * 100.0 / result.Total) : 0;
            IsPassed = result.Passed;
            ResultMedal = result.Passed ? AchievementService.MedalFor(_difficulty) : TopicMedal.None;
            OnPropertyChanged(nameof(ResultMedalText));
            ResultTitle = result.Passed ? "Опрос сдан!" : "Опрос не сдан";
            ResultDetails = $"Правильных ответов: {result.Score} из {result.Total} ({percent}%). " +
                            $"Режим «{QuizDifficultyRules.Title(_difficulty)}», проходной балл: {QuizDifficultyRules.PassPercent(_difficulty)}%.";
            FillFailedQuestions();
            IsFinished = true;
        }

        private void FillFailedQuestions()
        {
            FailedQuestions.Clear();

            for (var i = 0; i < _questions.Count; i++)
            {
                var question = _questions[i];
                _selectedAnswers.TryGetValue(question.Id, out var selected);
                selected ??= new HashSet<string>();

                if (QuizAnswerHasher.IsCorrect(question, selected))
                {
                    continue;
                }

                var selectedTexts = question.Options
                    .Where(o => selected.Contains(o.Id))
                    .Select(o => o.Text)
                    .ToList();

                var answerText = selectedTexts.Count == 0
                    ? "Ответ не выбран"
                    : "Ваш ответ: " + string.Join("; ", selectedTexts);

                FailedQuestions.Add(new FailedQuestionViewModel(i + 1, question.Text, answerText));
            }

            HasFailedQuestions = FailedQuestions.Count > 0;
        }

        [RelayCommand]
        private void Retake()
        {
            if (_topic != null)
            {
                Start(_topic, _difficulty);
            }
        }

        [RelayCommand]
        private void BackToMap()
        {
            BackToMapRequested?.Invoke();
        }

        private void ShowCurrentQuestion()
        {
            var question = _questions[_currentIndex];

            CurrentQuestionNumber = _currentIndex + 1;
            ProgressText = $"Вопрос {CurrentQuestionNumber} из {TotalQuestions}";
            QuestionText = question.Text;
            SelectionHint = question.IsMultiple
                ? "Выберите один или несколько вариантов ответа"
                : "Выберите один вариант ответа";

            CanGoBack = _currentIndex > 0;
            IsLastQuestion = _currentIndex == _questions.Count - 1;
            IsFinishConfirmVisible = false;

            for (var i = 0; i < QuestionNavItems.Count; i++)
            {
                QuestionNavItems[i].IsCurrent = i == _currentIndex;
            }

            _selectedAnswers.TryGetValue(question.Id, out var saved);

            CurrentOptions.Clear();
            foreach (var option in question.Options)
            {
                var isSelected = saved != null && saved.Contains(option.Id);
                CurrentOptions.Add(new QuizOptionViewModel(
                    option.Id,
                    option.Text,
                    question.IsMultiple,
                    question.Id,
                    isSelected));
            }
        }

        private void SaveCurrentSelection()
        {
            if (_currentIndex < 0 || _currentIndex >= _questions.Count)
            {
                return;
            }

            var question = _questions[_currentIndex];
            var selected = CurrentOptions
                .Where(o => o.IsSelected)
                .Select(o => o.Id)
                .ToHashSet();

            _selectedAnswers[question.Id] = selected;

            if (_currentIndex >= 0 && _currentIndex < QuestionNavItems.Count)
            {
                QuestionNavItems[_currentIndex].IsAnswered = selected.Count > 0;
            }
        }
    }
}
