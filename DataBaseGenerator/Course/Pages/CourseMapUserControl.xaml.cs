using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public partial class CourseMapUserControl : UserControl
    {
        private static readonly Color[] ConfettiColors =
        {
            Color.FromRgb(0xFF, 0xB3, 0x00),
            Color.FromRgb(0x2E, 0x7D, 0x32),
            Color.FromRgb(0x8B, 0xC3, 0x4A),
            Color.FromRgb(0xE5, 0x39, 0x35),
            Color.FromRgb(0x1E, 0x88, 0xE5),
            Color.FromRgb(0x8E, 0x24, 0xAA),
            Color.FromRgb(0xFB, 0x8C, 0x00)
        };

        private readonly Random _random = new Random();
        private CourseMapViewModel _viewModel;
        private bool _pendingCelebration;

        public CourseMapUserControl()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            Detach();
            _viewModel = e.NewValue as CourseMapViewModel;
            if (_viewModel != null)
            {
                _viewModel.CelebrationStarted += OnCelebrationStarted;
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_pendingCelebration)
            {
                _pendingCelebration = false;
                PlayCelebration();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Detach();
        }

        private void Detach()
        {
            if (_viewModel == null)
            {
                return;
            }

            _viewModel.CelebrationStarted -= OnCelebrationStarted;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel = null;
        }

        private void OnCelebrationStarted()
        {
            if (IsLoaded && ActualWidth > 0)
            {
                PlayCelebration();
            }
            else
            {
                _pendingCelebration = true;
            }
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CourseMapViewModel.IsCelebrationVisible)
                && _viewModel != null
                && !_viewModel.IsCelebrationVisible)
            {
                HideCelebration();
            }
        }

        private void PlayCelebration()
        {
            CelebrationOverlay.BeginAnimation(OpacityProperty, null);
            CelebrationOverlay.Opacity = 0;
            CelebrationOverlay.Visibility = Visibility.Visible;
            CelebrationOverlay.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250)));

            var pop = new DoubleAnimation(0.3, 1, TimeSpan.FromMilliseconds(650))
            {
                EasingFunction = new ElasticEase { Oscillations = 2, Springiness = 5, EasingMode = EasingMode.EaseOut }
            };
            var scale = (ScaleTransform)CelebrationCard.RenderTransform;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);

            var wobble = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(350) };
            wobble.KeyFrames.Add(new EasingDoubleKeyFrame(-15, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120))));
            wobble.KeyFrames.Add(new EasingDoubleKeyFrame(12, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(260))));
            wobble.KeyFrames.Add(new EasingDoubleKeyFrame(-8, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(400))));
            wobble.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(560))));
            ((RotateTransform)CelebrationIconText.RenderTransform).BeginAnimation(RotateTransform.AngleProperty, wobble);

            LaunchConfetti();
        }

        private void HideCelebration()
        {
            if (CelebrationOverlay.Visibility != Visibility.Visible)
            {
                return;
            }

            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
            fade.Completed += (_, _) =>
            {
                if (_viewModel?.IsCelebrationVisible == true)
                {
                    return;
                }

                CelebrationOverlay.Visibility = Visibility.Collapsed;
                ConfettiCanvas.Children.Clear();
            };
            CelebrationOverlay.BeginAnimation(OpacityProperty, fade);
        }

        private void LaunchConfetti()
        {
            ConfettiCanvas.Children.Clear();

            var width = Math.Max(ActualWidth, 400);
            var height = Math.Max(ActualHeight, 300);

            for (var i = 0; i < 70; i++)
            {
                var piece = new Rectangle
                {
                    Width = _random.Next(6, 12),
                    Height = _random.Next(10, 18),
                    Fill = new SolidColorBrush(ConfettiColors[_random.Next(ConfettiColors.Length)]),
                    RadiusX = 1.5,
                    RadiusY = 1.5,
                    RenderTransformOrigin = new Point(0.5, 0.5)
                };
                var rotate = new RotateTransform(_random.Next(360));
                piece.RenderTransform = rotate;

                var startX = _random.NextDouble() * width;
                Canvas.SetLeft(piece, startX);
                Canvas.SetTop(piece, -30);
                ConfettiCanvas.Children.Add(piece);

                var duration = TimeSpan.FromMilliseconds(_random.Next(1800, 3200));
                var delay = TimeSpan.FromMilliseconds(_random.Next(0, 700));

                piece.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(-30, height + 30, duration)
                {
                    BeginTime = delay,
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                });
                piece.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(startX, startX + _random.Next(-120, 120), duration)
                {
                    BeginTime = delay
                });
                rotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(rotate.Angle, rotate.Angle + _random.Next(360, 1080), duration)
                {
                    BeginTime = delay
                });
            }
        }
    }
}
