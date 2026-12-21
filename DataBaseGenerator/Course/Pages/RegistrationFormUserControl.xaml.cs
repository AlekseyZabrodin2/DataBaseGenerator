using System.Windows;
using System.Windows.Controls;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public interface IRegistrationFormPasswordTarget
    {
        string Password { get; set; }
        string ConfirmPassword { get; set; }
    }

    /// <summary>
    /// Форма регистрации студента.
    /// Пароли передаются в ViewModel через code-behind, так как PasswordBox не поддерживает биндинг.
    /// </summary>
    public partial class RegistrationFormUserControl : UserControl
    {
        public static readonly DependencyProperty ShowFieldHintsProperty = DependencyProperty.Register(
            nameof(ShowFieldHints),
            typeof(bool),
            typeof(RegistrationFormUserControl),
            new PropertyMetadata(true));

        public bool ShowFieldHints
        {
            get => (bool)GetValue(ShowFieldHintsProperty);
            set => SetValue(ShowFieldHintsProperty, value);
        }

        public RegistrationFormUserControl()
        {
            InitializeComponent();
        }

        public void ClearPasswords()
        {
            PasswordInput.Clear();
            ConfirmPasswordInput.Clear();
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is IRegistrationFormPasswordTarget target)
            {
                target.Password = ((PasswordBox)sender).Password;
            }
        }

        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is IRegistrationFormPasswordTarget target)
            {
                target.ConfirmPassword = ((PasswordBox)sender).Password;
            }
        }
    }
}
