using System.Windows;
using System.Windows.Controls;

namespace DataBaseGenerator.UI.Wpf.Course.Training.Exercises
{
    public partial class BuggyRegistrationExerciseUserControl : UserControl
    {
        public BuggyRegistrationExerciseUserControl()
        {
            InitializeComponent();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            RegistrationForm.ClearPasswords();
        }
    }
}
