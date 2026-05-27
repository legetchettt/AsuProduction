using AsuProduction.Data;
using AsuProduction.Services;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AsuProduction
{
    public partial class LoginWindow : Window
    {
        // флаги для показа пароля
        private bool _passwordVisible = false;
        private bool _syncing = false;

        public LoginWindow()
        {
            InitializeComponent();
            EnsureDefaultUsers();
        }

        private void EnsureDefaultUsers()
        {
            using var db = new AppDbContext();
            if (db.Users.Any()) return;

            db.Users.AddRange(
                new Models.User
                {
                    Username = "admin",
                    PasswordHash = Hash("admin123"),
                    Role = "Администратор",
                    FullName = "Администратор системы"
                },
                new Models.User
                {
                    Username = "master",
                    PasswordHash = Hash("master123"),
                    Role = "Начальник производства",
                    FullName = "Начальник производства"
                },
                new Models.User
                {
                    Username = "sklad",
                    PasswordHash = Hash("sklad123"),
                    Role = "Кладовщик",
                    FullName = "Кладовщик"
                }
            );
            db.SaveChanges();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
            => TryLogin();

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) TryLogin();
        }

        private void TryLogin()
        {
            string username = UsernameBox.Text.Trim().ToLower();
            string password = _passwordVisible ? PwdVisibleBox.Text : PwdBox.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ErrorText.Text = "Введите логин и пароль";
                return;
            }

            using var db = new AppDbContext();
            string hash = Hash(password);
            var user = db.Users.FirstOrDefault(u =>
                u.Username == username && u.PasswordHash == hash);

            if (user == null)
            {
                ErrorText.Text = "Неверный логин или пароль";
                ClearPasswordFields();
                return;
            }

            SessionService.Login(user);

            DialogResult = true;
            Close();
        }

        // ===== ПОКАЗ / СКРЫТИЕ ПАРОЛЯ =====

        private void TogglePwd_Click(object sender, RoutedEventArgs e)
        {
            _passwordVisible = !_passwordVisible;

            if (_passwordVisible)
            {
                _syncing = true;
                PwdVisibleBox.Text = PwdBox.Password;
                _syncing = false;

                PwdBox.Visibility = Visibility.Collapsed;
                PwdVisibleBox.Visibility = Visibility.Visible;
                TogglePwdBtn.Content = "🙈";
                TogglePwdBtn.ToolTip = "Скрыть пароль";

                PwdVisibleBox.Focus();
                PwdVisibleBox.CaretIndex = PwdVisibleBox.Text.Length;
            }
            else
            {
                _syncing = true;
                PwdBox.Password = PwdVisibleBox.Text;
                _syncing = false;

                PwdVisibleBox.Visibility = Visibility.Collapsed;
                PwdBox.Visibility = Visibility.Visible;
                TogglePwdBtn.Content = "👁";
                TogglePwdBtn.ToolTip = "Показать пароль";

                PwdBox.Focus();
            }
        }

        private void PwdBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            _syncing = true;
            PwdVisibleBox.Text = PwdBox.Password;
            _syncing = false;
        }

        private void PwdVisibleBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing) return;
            _syncing = true;
            PwdBox.Password = PwdVisibleBox.Text;
            _syncing = false;
        }

        private void ClearPasswordFields()
        {
            _syncing = true;
            PwdBox.Clear();
            PwdVisibleBox.Clear();
            _syncing = false;
        }

        // ===== ХЭШ =====
        public static string Hash(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}