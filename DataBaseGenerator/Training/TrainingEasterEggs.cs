using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace DataBaseGenerator.UI.Wpf.Training
{
    /// <summary>
    /// Учебные пасхалки и заложенные дефекты для учебной ветки курса.
    /// Все вызовы собраны здесь, чтобы основной код ViewModel оставался читаемым.
    /// </summary>
    internal static class TrainingEasterEggs
    {
        private static readonly Random Rng = new();

        private static readonly string[] DeleteAllQuotes =
        {
            "Ты удалил всё. Красиво. Жестоко. Необратимо.",
            "Это была база... была.",
            "Пациенты? Какие пациенты? Их больше нет.",
            "Никто не выжил. Даже логирование.",
            "Поздравляю. Теперь у тебя идеальная чистота и ни одного бага.",
            "Реинкарнация системы началась. Удачи, Neo."
        };

        /// <summary>
        /// Диалог «Don Father» перед добавлением пациента, с музыкой.
        /// Возвращает true, если пользователь нажал «Нет».
        /// </summary>
        public static bool AskDonFather(string godFatherAudioPath)
        {
            var player = new MediaPlayer();
            player.Open(new Uri(godFatherAudioPath));
            player.Play();

            var result = MessageBox.Show(
                "  Ты просишь меня добавить пациента, \n\rно делаешь это без должного уважения !\n\nТы по-прежнему хочешь продолжить?",
                "Don Father",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            player.Stop();

            return result == MessageBoxResult.No;
        }

        /// <summary>
        /// Случайная «внезапная» ошибка после успешного добавления пациента (шанс 30%).
        /// </summary>
        public static void MaybeShowLazyException()
        {
            if (Rng.Next(0, 100) < 30)
            {
                MessageBox.Show(
                    "Unhandled Exception: DeveloperWasLazyException",
                    "Warning",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Тряска главного окна и случайная цитата после полного удаления таблиц.
        /// </summary>
        public static void OnAllTablesDeletedAsync()
        {
            var window = Application.Current?.MainWindow;
            if (window != null)
            {
                ShakeWindowAsync(window);
            }

            var message = DeleteAllQuotes[Rng.Next(DeleteAllQuotes.Length)];

            MessageBox.Show(
                message,
                "💥 База уничтожена",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        /// <summary>
        /// Кнопка подключения к БД: вместо проверки показываются шуточные сообщения.
        /// </summary>
        public static void ShowFakeConnectMessages()
        {
            MessageBox.Show("Ну да конечно, хахахах !!!");
            MessageBox.Show("Попробуй еще раз !!!");
            MessageBox.Show("Не останавливайся, ты уже так далеко зашел !!!");
            MessageBox.Show("У тебя все получится ;) !!!");
        }

        /// <summary>
        /// Тряска примерно на секунду: амплитуда затухает, направление чередуется,
        /// поэтому окно заметно дёргается, а не просто моргает.
        /// </summary>
        private static async Task ShakeWindowAsync1(Window window, int steps = 40, int amplitude = 30, int delay = 25)
        {
            if (window.WindowState == WindowState.Maximized && window.Content is UIElement content)
            {
                var originalTransform = content.RenderTransform;
                var shakeTransform = new TranslateTransform();
                content.RenderTransform = shakeTransform;

                for (int i = 0; i < steps; i++)
                {
                    var offset = Decay(amplitude, i, steps);
                    shakeTransform.X = i % 2 == 0 ? offset : -offset;
                    shakeTransform.Y = i % 2 == 0 ? -offset / 2 : offset / 2;
                    await Task.Delay(delay);
                }

                content.RenderTransform = originalTransform;
                return;
            }

            var originalLeft = window.Left;
            var originalTop = window.Top;

            for (int i = 0; i < steps; i++)
            {
                var offset = Decay(amplitude, i, steps);
                window.Left = originalLeft + (i % 2 == 0 ? offset : -offset);
                window.Top = originalTop + (i % 2 == 0 ? -offset / 2 : offset / 2);

                await Task.Delay(delay);
            }

            window.Left = originalLeft;
            window.Top = originalTop;
        }

        private static int Decay(int amplitude, int step, int steps)
        {
            return (int)Math.Round(amplitude * (1.0 - (double)step / steps));
        }

        private static void ShakeWindowAsync(Window window, int times = 15, int amplitude = 15, int delay = 20)
        {
            var originalLeft = window.Left;
            var originalTop = window.Top;

            var random = new Random();

            for (int i = 0; i < times; i++)
            {
                window.Left = originalLeft + random.Next(-amplitude, amplitude);
                window.Top = originalTop + random.Next(-amplitude, amplitude);

                Thread.Sleep(delay);
            }

            window.Left = originalLeft;
            window.Top = originalTop;
        }
    }
}
