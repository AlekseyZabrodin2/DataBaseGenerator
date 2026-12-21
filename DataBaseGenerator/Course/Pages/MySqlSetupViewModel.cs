using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBaseGenerator.UI.Wpf.Course.Accounts;
using DataBaseGenerator.UI.Wpf.Model;
using DataBaseGenerator.UI.Wpf.Service;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    /// <summary>
    /// Настройка подключения к локальной MySQL студента: сохраняем настройки,
    /// проверяем подключение и создаём таблицы курса.
    /// </summary>
    public partial class MySqlSetupViewModel : ObservableObject
    {
        private readonly ApplicationSettingsService _settingsService;
        private readonly StudentAccountService _accountService;

        public MySqlSetupViewModel(ApplicationSettingsService settingsService, StudentAccountService accountService)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        }

        public ApplicationSettings Settings => _settingsService.Settings;

        /// <summary>Подключение проверено, таблицы готовы.</summary>
        public event Action Connected;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isSuccess;

        [ObservableProperty]
        private bool _isBusy;

        [RelayCommand]
        private async Task CheckConnectionAsync()
        {
            if (IsBusy)
            {
                return;
            }

            IsBusy = true;
            try
            {
                await _settingsService.SaveAsync();
                await _accountService.EnsureSchemaAsync();

                IsSuccess = true;
                StatusMessage = "Подключение к MySQL работает, таблицы курса готовы.";
                Connected?.Invoke();
            }
            catch (Exception ex)
            {
                IsSuccess = false;
                StatusMessage = $"Не удалось подключиться: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
