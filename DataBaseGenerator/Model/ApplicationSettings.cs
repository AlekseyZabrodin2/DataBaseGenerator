using CommunityToolkit.Mvvm.ComponentModel;

namespace DataBaseGenerator.UI.Wpf.Model
{
    public partial class ApplicationSettings : ObservableObject
    {
        public string MySqlServer { get; set; } = "localhost";
        public string MySqlDatabase { get; set; } = string.Empty;
        public string MySqlUser { get; set; } = string.Empty;
        public string MySqlPassword { get; set; } = string.Empty;
        public uint MySqlPort { get; set; } = 3306;

        public string StudentLogin { get; set; } = string.Empty;
        public bool RememberMe { get; set; }
    }
}
