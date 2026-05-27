using System.Windows;

namespace AsuProduction
{
    public partial class NotificationWindow : Window
    {
        public NotificationWindow(string message)
        {
            InitializeComponent();
            MessageText.Text = message;
        }

        private void OpenDashboard_Click(object sender, RoutedEventArgs e)
        {
            Close();
            new DashboardWindow { Owner = Owner }.ShowDialog();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
            => Close();
    }
}