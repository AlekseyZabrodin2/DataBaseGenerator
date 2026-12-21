using System.Windows;
using System.Windows.Controls;

namespace DataBaseGenerator.UI.Wpf.Course.Pages
{
    public partial class MySqlSetupUserControl : UserControl
    {
        public MySqlSetupUserControl()
        {
            InitializeComponent();

            Loaded += (_, _) =>
            {
                if (DataContext is MySqlSetupViewModel viewModel)
                {
                    MysqlPasswordBox.Password = viewModel.Settings.MySqlPassword;
                }
            };
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is MySqlSetupViewModel viewModel)
            {
                viewModel.Settings.MySqlPassword = ((PasswordBox)sender).Password;
            }
        }
    }
}
