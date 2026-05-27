using AsuProduction.Data;
using Microsoft.EntityFrameworkCore;
using System.Windows;

namespace AsuProduction
{
    public partial class App : Application
    {
        public App()
        {
            DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show(e.Exception.ToString(), "Ошибка");
                e.Handled = true;
            };
        }
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // Применяет все pending миграции автоматически
            using (var db = new AppDbContext())
            {
                db.Database.Migrate();
            }

            var login = new LoginWindow();
            if (login.ShowDialog() != true)
            {
                Shutdown();
                return;
            }

            try
            {
                var main = new MainWindow();
                ShutdownMode = ShutdownMode.OnLastWindowClose;
                main.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Ошибка MainWindow");
                Shutdown();
            }
        }
    }
}