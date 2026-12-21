using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public partial class WelcomeViewModel : ObservableObject
    {
        public event Action StartRequested;

        [RelayCommand]
        private void Start()
        {
            StartRequested?.Invoke();
        }
    }
}
