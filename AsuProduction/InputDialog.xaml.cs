using System.Windows;
using System.Windows.Input;

namespace AsuProduction
{
    public partial class InputDialog : Window
    {
        public string Result { get; private set; } = "";

        public InputDialog(string title, string prompt, string defaultValue = "")
        {
            InitializeComponent();
            TitleText.Text = title;
            PromptText.Text = prompt;
            InputBox.Text = defaultValue;
            Loaded += (s, e) => { InputBox.Focus(); InputBox.SelectAll(); };
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            Result = InputBox.Text;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
            => DialogResult = false;

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { Result = InputBox.Text; DialogResult = true; }
            if (e.Key == Key.Escape) { DialogResult = false; }
        }
    }
}