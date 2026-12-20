using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using DataBaseGenerator.UI.Wpf.View;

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
        public static async Task OnAllTablesDeletedAsync()
        {
            var window = Application.Current?.Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsVisible)
                ?? Application.Current?.MainWindow;
            if (window != null)
            {
                await ShakeWindowAsync(window);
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

        public static async Task ShakeWindowAsync(Window window, int times = 20, int amplitude = 20, int delay = 25)
        {
            if (window.WindowState != WindowState.Normal)
            {
                return;
            }

            var originalLeft = window.Left;
            var originalTop = window.Top;

            try
            {
                for (int i = 0; i < times; i++)
                {
                    window.Left = originalLeft + Rng.Next(-amplitude, amplitude + 1);
                    window.Top = originalTop + Rng.Next(-amplitude, amplitude + 1);

                    await Task.Delay(delay);
                }
            }
            finally
            {
                window.Left = originalLeft;
                window.Top = originalTop;
            }
        }
    }
}
