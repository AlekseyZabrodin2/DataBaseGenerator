using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.Core.Course;
using DataBaseGenerator.UI.Wpf.Course.Accounts;

namespace DataBaseGenerator.UI.Wpf.Course.Training.Exercises
{
    public enum CheckMarkState
    {
        None = 0,
        Correct = 1,
        Incorrect = 2
    }

    public partial class FlowConnectorViewModel : ObservableObject
    {
        public FlowNodeViewModel Node { get; }
        public bool IsInput { get; }

        [ObservableProperty]
        private Point _anchor;

        [ObservableProperty]
        private bool _isConnected;

        public FlowConnectorViewModel(FlowNodeViewModel node, bool isInput)
        {
            Node = node;
            IsInput = isInput;
        }
    }

    public partial class FlowNodeViewModel : ObservableObject
    {
        public string Id { get; }
        public string Title { get; }
        public FlowConnectorViewModel Input { get; }
        public FlowConnectorViewModel Output { get; }
        public IReadOnlyList<FlowConnectorViewModel> Inputs { get; }
        public IReadOnlyList<FlowConnectorViewModel> Outputs { get; }

        [ObservableProperty]
        private Point _location;

        public FlowNodeViewModel(string id, string title)
        {
            Id = id;
            Title = title;
            Input = new FlowConnectorViewModel(this, isInput: true);
            Output = new FlowConnectorViewModel(this, isInput: false);
            Inputs = new[] { Input };
            Outputs = new[] { Output };
        }
    }

    public partial class FlowConnectionViewModel : ObservableObject
    {
        private readonly Action<FlowConnectionViewModel> _remove;

        public FlowConnectorViewModel Source { get; }
        public FlowConnectorViewModel Target { get; }

        [ObservableProperty]
        private CheckMarkState _checkState = CheckMarkState.None;

        public FlowConnectionViewModel(FlowConnectorViewModel source, FlowConnectorViewModel target, Action<FlowConnectionViewModel> remove)
        {
            Source = source;
            Target = target;
            _remove = remove;
        }

        [RelayCommand]
        private void Disconnect()
        {
            _remove(this);
        }
    }

    public partial class PendingFlowConnectionViewModel : ObservableObject
    {
        private readonly MethodologyBoardViewModel _board;
        private FlowConnectorViewModel _source;

        public PendingFlowConnectionViewModel(MethodologyBoardViewModel board)
        {
            _board = board;
        }

        [RelayCommand]
        private void Start(object connector)
        {
            _source = connector as FlowConnectorViewModel;
        }

        [RelayCommand]
        private void Finish(object connector)
        {
            if (_source != null && connector is FlowConnectorViewModel target)
            {
                _board.TryConnect(_source, target);
            }

            _source = null;
        }
    }

    /// <summary>
    /// Одна доска тренажёра: заданная методология, набор блоков (включая лишние) и эталонные связи.
    /// </summary>
    public partial class MethodologyBoardViewModel : ObservableObject
    {
        private static readonly Point[] Slots =
        {
            new Point(30, 30), new Point(300, 30), new Point(570, 30),
            new Point(30, 170), new Point(300, 170), new Point(570, 170),
            new Point(30, 310), new Point(300, 310), new Point(570, 310)
        };

        private readonly HashSet<(string From, string To)> _expected;
        private readonly Random _random;

        public string Methodology { get; }
        public string Scenario { get; }
        public string Instruction { get; }
        public ObservableCollection<FlowNodeViewModel> Nodes { get; } = new ObservableCollection<FlowNodeViewModel>();
        public ObservableCollection<FlowConnectionViewModel> Connections { get; } = new ObservableCollection<FlowConnectionViewModel>();
        public PendingFlowConnectionViewModel PendingConnection { get; }

        public event Action CompletionChanged;

        [ObservableProperty]
        private string _resultText = string.Empty;

        [ObservableProperty]
        private bool _isCompleted;

        public string ExerciseKey => ExerciseKeys.SdlcPrefix + Methodology;

        public string TabHeader => IsCompleted ? $"✓ {Methodology}" : Methodology;

        public string StatusLabel => IsCompleted ? "✓ Выполнено" : "Нажмите, чтобы собрать";

        public bool CanModify => !IsCompleted;

        public MethodologyBoardViewModel(
            string methodology,
            string scenario,
            string instruction,
            IEnumerable<FlowNodeViewModel> nodes,
            IEnumerable<(string From, string To)> expected,
            Random random)
        {
            Methodology = methodology;
            Scenario = scenario;
            Instruction = instruction;
            _expected = new HashSet<(string, string)>(expected);
            _random = random;
            PendingConnection = new PendingFlowConnectionViewModel(this);

            foreach (var node in nodes)
            {
                Nodes.Add(node);
            }

            ShuffleLayout();
        }

        partial void OnIsCompletedChanged(bool value)
        {
            OnPropertyChanged(nameof(TabHeader));
            OnPropertyChanged(nameof(StatusLabel));
            OnPropertyChanged(nameof(CanModify));
            CheckCommand.NotifyCanExecuteChanged();
            ClearConnectionsCommand.NotifyCanExecuteChanged();
            ShuffleCommand.NotifyCanExecuteChanged();
            DisconnectConnectorCommand.NotifyCanExecuteChanged();
            CompletionChanged?.Invoke();
        }

        public void MarkAsCompletedFromSaved()
        {
            Connections.Clear();
            foreach (var node in Nodes)
            {
                node.Input.IsConnected = false;
                node.Output.IsConnected = false;
            }

            var byId = Nodes.ToDictionary(n => n.Id, StringComparer.Ordinal);
            foreach (var (fromId, toId) in _expected)
            {
                if (!byId.TryGetValue(fromId, out var fromNode) || !byId.TryGetValue(toId, out var toNode))
                {
                    continue;
                }

                var connection = new FlowConnectionViewModel(fromNode.Output, toNode.Input, RemoveConnection)
                {
                    CheckState = CheckMarkState.Correct
                };
                Connections.Add(connection);
                fromNode.Output.IsConnected = true;
                toNode.Input.IsConnected = true;
            }

            IsCompleted = true;
            ResultText = $"Задание «{Methodology}» уже выполнено и сохранено ({_expected.Count} из {_expected.Count} связей).";
        }

        public void TryConnect(FlowConnectorViewModel a, FlowConnectorViewModel b)
        {
            if (IsCompleted || a.IsInput == b.IsInput || a.Node == b.Node)
            {
                return;
            }

            var source = a.IsInput ? b : a;
            var target = a.IsInput ? a : b;

            if (Connections.Any(c => c.Source == source && c.Target == target))
            {
                return;
            }

            Connections.Add(new FlowConnectionViewModel(source, target, RemoveConnection));
            source.IsConnected = true;
            target.IsConnected = true;
            ClearCheck();
        }

        [RelayCommand(CanExecute = nameof(CanModify))]
        private void DisconnectConnector(object connector)
        {
            if (IsCompleted || connector is not FlowConnectorViewModel c)
            {
                return;
            }

            foreach (var connection in Connections.Where(x => x.Source == c || x.Target == c).ToList())
            {
                RemoveConnection(connection);
            }
        }

        [RelayCommand(CanExecute = nameof(CanModify))]
        private void Check()
        {
            var actual = new HashSet<(string, string)>();
            var wrong = 0;

            foreach (var connection in Connections)
            {
                var key = (connection.Source.Node.Id, connection.Target.Node.Id);
                actual.Add(key);
                var ok = _expected.Contains(key);
                connection.CheckState = ok ? CheckMarkState.Correct : CheckMarkState.Incorrect;
                if (!ok) wrong++;
            }

            var correct = actual.Count(_expected.Contains);
            var missing = _expected.Count - correct;

            IsCompleted = wrong == 0 && missing == 0;
            ResultText = IsCompleted
                ? $"Отлично! Процесс {Methodology} собран верно ({correct} из {_expected.Count} связей)."
                : $"Верных связей: {correct} из {_expected.Count}. Неверных: {wrong}. Не хватает: {missing}. Красные связи удалите (Alt + клик по линии).";
        }

        [RelayCommand(CanExecute = nameof(CanModify))]
        private void ClearConnections()
        {
            if (IsCompleted) return;
            foreach (var connection in Connections.ToList())
            {
                RemoveConnection(connection);
            }
        }

        [RelayCommand(CanExecute = nameof(CanModify))]
        private void Shuffle()
        {
            if (IsCompleted) return;
            ClearConnections();
            ShuffleLayout();
        }

        private void RemoveConnection(FlowConnectionViewModel connection)
        {
            if (IsCompleted) return;
            Connections.Remove(connection);
            connection.Source.IsConnected = Connections.Any(c => c.Source == connection.Source);
            connection.Target.IsConnected = Connections.Any(c => c.Target == connection.Target);
            ClearCheck();
        }

        private void ClearCheck()
        {
            foreach (var connection in Connections)
            {
                connection.CheckState = CheckMarkState.None;
            }

            IsCompleted = false;
            ResultText = string.Empty;
        }

        private void ShuffleLayout()
        {
            var slots = Slots.OrderBy(_ => _random.Next()).ToList();
            for (var i = 0; i < Nodes.Count; i++)
            {
                Nodes[i].Location = slots[i % slots.Count];
            }

            ClearCheck();
        }
    }

    /// <summary>
    /// Тренажёр Лекции 2: для каждой из четырёх методологий собрать процесс из блоков и связей (Nodify).
    /// </summary>
    public partial class SdlcMethodologyExerciseViewModel : ObservableObject
    {
        private readonly CourseTopic _topic;
        private readonly QuizDifficulty _difficulty;
        private readonly StudentAccountService _accountService;
        private readonly Random _random = new Random();
        private bool _isLoadingSaved;

        public SdlcMethodologyExerciseViewModel(
            CourseTopic topic,
            QuizDifficulty difficulty,
            StudentAccountService accountService)
        {
            _topic = topic ?? throw new ArgumentNullException(nameof(topic));
            _difficulty = difficulty;
            _accountService = accountService;
            Heading = $"Лекция {topic.Number}. {topic.Title}";

            Boards.Add(CreateWaterfall());
            Boards.Add(CreateVModel());
            Boards.Add(CreateScrum());
            Boards.Add(CreateKanban());

            foreach (var board in Boards)
            {
                var captured = board;
                board.CompletionChanged += () => OnBoardCompletionChanged(captured);
            }

            SelectedBoard = Boards.FirstOrDefault();
            UpdateProgress();
            _ = LoadSavedProgressAsync();
        }

        private async Task LoadSavedProgressAsync()
        {
            if (_accountService == null) return;

            try
            {
                var completedKeys = await _accountService.GetCompletedExerciseKeysAsync();
                _isLoadingSaved = true;
                foreach (var board in Boards)
                {
                    if (completedKeys.Contains(board.ExerciseKey))
                    {
                        board.MarkAsCompletedFromSaved();
                    }
                }
            }
            catch
            {
                // Если MySQL временно недоступен, тренажёр остаётся рабочим локально.
            }
            finally
            {
                _isLoadingSaved = false;
                UpdateProgress();
            }
        }

        private void OnBoardCompletionChanged(MethodologyBoardViewModel board)
        {
            UpdateProgress();

            if (!_isLoadingSaved && board.IsCompleted && _accountService != null)
            {
                _ = SaveBoardCompletionAsync(board.ExerciseKey);
            }
        }

        private async Task SaveBoardCompletionAsync(string exerciseKey)
        {
            try
            {
                await _accountService.SaveCompletedExerciseAsync(exerciseKey);
            }
            catch
            {
                // Не ломаем UI, если MySQL недоступен в момент сохранения.
            }
        }

        public event Action<CourseTopic, QuizDifficulty> StartQuizRequested;
        public event Action BackToMapRequested;

        public string Heading { get; }

        public ObservableCollection<MethodologyBoardViewModel> Boards { get; } = new ObservableCollection<MethodologyBoardViewModel>();

        [ObservableProperty]
        private MethodologyBoardViewModel _selectedBoard;

        [ObservableProperty]
        private string _progressText = string.Empty;

        [ObservableProperty]
        private bool _isAllCompleted;

        [RelayCommand]
        private void StartQuiz()
        {
            StartQuizRequested?.Invoke(_topic, _difficulty);
        }

        [RelayCommand]
        private void BackToMap()
        {
            BackToMapRequested?.Invoke();
        }

        private void UpdateProgress()
        {
            var done = Boards.Count(b => b.IsCompleted);
            IsAllCompleted = done == Boards.Count;
            ProgressText = IsAllCompleted
                ? $"Все {Boards.Count} методологии собраны верно!"
                : $"Собрано методологий: {done} из {Boards.Count}";
        }

        private MethodologyBoardViewModel CreateWaterfall()
        {
            return new MethodologyBoardViewModel(
                "Waterfall",
                "Госконтракт: ТЗ, бюджет и сроки зафиксированы, переход к следующей фазе разрешён только после подписания акта по предыдущей.",
                "Соедините фазы каскадной модели по порядку. Лишние блоки оставьте без связей.",
                new[]
                {
                    new FlowNodeViewModel("req", "Сбор и анализ требований"),
                    new FlowNodeViewModel("design", "Проектирование"),
                    new FlowNodeViewModel("dev", "Разработка"),
                    new FlowNodeViewModel("test", "Тестирование"),
                    new FlowNodeViewModel("deploy", "Внедрение"),
                    new FlowNodeViewModel("support", "Сопровождение"),
                    new FlowNodeViewModel("x-daily", "Ежедневный стендап (Daily Scrum)"),
                    new FlowNodeViewModel("x-retro", "Ретроспектива спринта")
                },
                new[]
                {
                    ("req", "design"), ("design", "dev"), ("dev", "test"), ("test", "deploy"), ("deploy", "support")
                },
                _random);
        }

        private MethodologyBoardViewModel CreateVModel()
        {
            return new MethodologyBoardViewModel(
                "V-Model",
                "ПО для медицинского прибора с сертификацией: для каждого этапа проектирования сразу планируется свой уровень тестирования.",
                "Соедините V по порядку (вниз — проектирование, вверх — тестирование), а также каждый этап проектирования с тем уровнем тестирования, который его проверяет. Лишние блоки оставьте без связей.",
                new[]
                {
                    new FlowNodeViewModel("req", "Анализ требований"),
                    new FlowNodeViewModel("arch", "Проектирование архитектуры"),
                    new FlowNodeViewModel("module", "Детальный дизайн модулей"),
                    new FlowNodeViewModel("code", "Кодирование и модульные тесты"),
                    new FlowNodeViewModel("integ", "Интеграционное тестирование"),
                    new FlowNodeViewModel("system", "Системное тестирование"),
                    new FlowNodeViewModel("uat", "Приёмочное тестирование (UAT)"),
                    new FlowNodeViewModel("x-demo", "Демо инкремента каждые 2 недели"),
                    new FlowNodeViewModel("x-wip", "Колонка «В работе» с WIP-лимитом")
                },
                new[]
                {
                    ("req", "arch"), ("arch", "module"), ("module", "code"),
                    ("code", "integ"), ("integ", "system"), ("system", "uat"),
                    ("req", "uat"), ("arch", "system"), ("module", "integ")
                },
                _random);
        }

        private MethodologyBoardViewModel CreateScrum()
        {
            return new MethodologyBoardViewModel(
                "Scrum",
                "Стартап, мобильное приложение доставки: требования меняются, заказчик хочет видеть рабочий инкремент каждые 2 недели.",
                "Соберите цикл спринта: от бэклога через события спринта и обратно к планированию следующего спринта. Лишние блоки оставьте без связей.",
                new[]
                {
                    new FlowNodeViewModel("backlog", "Бэклог продукта"),
                    new FlowNodeViewModel("planning", "Планирование спринта (Sprint Planning)"),
                    new FlowNodeViewModel("sprint", "Разработка и тестирование + Daily Scrum"),
                    new FlowNodeViewModel("review", "Обзор спринта (Sprint Review)"),
                    new FlowNodeViewModel("retro", "Ретроспектива спринта"),
                    new FlowNodeViewModel("x-act", "Подписание акта перехода к следующей фазе"),
                    new FlowNodeViewModel("x-wip", "Ограничение WIP-лимита колонки")
                },
                new[]
                {
                    ("backlog", "planning"), ("planning", "sprint"), ("sprint", "review"), ("review", "retro"), ("retro", "planning")
                },
                _random);
        }

        private MethodologyBoardViewModel CreateKanban()
        {
            return new MethodologyBoardViewModel(
                "Kanban",
                "Команда поддержки и багфикса: задачи приходят непрерывным потоком, фиксированных спринтов нет, число задач в работе ограничено.",
                "Проведите задачу по колонкам доски. Добавьте возврат задачи, если на тестировании найден дефект. Лишние блоки оставьте без связей.",
                new[]
                {
                    new FlowNodeViewModel("backlog", "Бэклог (входящие задачи)"),
                    new FlowNodeViewModel("todo", "К выполнению (To Do)"),
                    new FlowNodeViewModel("progress", "В работе (In Progress, WIP-лимит)"),
                    new FlowNodeViewModel("qa", "Тестирование (QA)"),
                    new FlowNodeViewModel("done", "Готово (Done)"),
                    new FlowNodeViewModel("x-sprint", "Планирование спринта на 2 недели"),
                    new FlowNodeViewModel("x-phase", "Фаза проектирования по ТЗ")
                },
                new[]
                {
                    ("backlog", "todo"), ("todo", "progress"), ("progress", "qa"), ("qa", "done"), ("qa", "progress")
                },
                _random);
        }
    }
}
