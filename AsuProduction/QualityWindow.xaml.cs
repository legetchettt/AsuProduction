using AsuProduction.Data;
using AsuProduction.Models;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace AsuProduction
{
    public partial class QualityWindow : Window
    {
        private readonly int _orderId;
        private AppDbContext? _db;

        public string OrderTitle { get; set; } = "";

        public QualityWindow(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            DataContext = this;
            Loaded += async (s, e) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            _db = new AppDbContext();
            var order = await _db.Orders.FindAsync(_orderId);
            TitleBlock.Text = $"ОТК — Заказ: {order?.Number} | {order?.Customer}";
            await RefreshGrid();
        }

        private async Task RefreshGrid()
        {
            _db = new AppDbContext();
            var checks = await _db.QualityChecks
                .Where(q => q.OrderId == _orderId)
                .OrderBy(q => q.CheckDate)
                .ToListAsync();

            ChecksGrid.ItemsSource = checks;

            int total = checks.Count;
            int passed = checks.Count(c => c.Result == "✅ Пройдено");
            int failed = checks.Count(c => c.Result == "❌ Не пройдено");
            int waiting = checks.Count(c => c.Result == "⏳ Ожидает");

            StatusText.Text = $"Всего точек: {total}  |  ✅ Пройдено: {passed}  |  ❌ Не пройдено: {failed}  |  ⏳ Ожидает: {waiting}";

            // Обновляем SummaryBadge
            if (total == 0 || waiting == total)
            {
                SummaryBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1C4532"));
                SummaryBadgeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#68D391"));
                SummaryBadgeText.Text = "Ожидает проверки";
            }
            else if (failed > 0)
            {
                SummaryBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B1A1A"));
                SummaryBadgeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FC8181"));
                SummaryBadgeText.Text = $"Есть замечания: {failed}";
            }
            else if (passed == total && total > 0)
            {
                SummaryBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1A365D"));
                SummaryBadgeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#63B3ED"));
                SummaryBadgeText.Text = "Все точки пройдены ✓";
            }
            else
            {
                SummaryBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2D3748"));
                SummaryBadgeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A0AEC0"));
                SummaryBadgeText.Text = $"В процессе: {passed}/{total}";
            }
        }

        private string? ShowInput(string title, string prompt, string defaultValue = "")
        {
            var dlg = new InputDialog(title, prompt, defaultValue) { Owner = this };
            return dlg.ShowDialog() == true ? dlg.Result : null;
        }

        private async void AddCheck_Click(object sender, RoutedEventArgs e)
        {
            string? name = ShowInput("Новая точка ОТК", "Название контрольной точки:");
            if (string.IsNullOrWhiteSpace(name)) return;

            string? inspector = ShowInput("Контролёр", "ФИО контролёра:");

            _db = new AppDbContext();
            _db.QualityChecks.Add(new QualityCheck
            {
                OrderId = _orderId,
                CheckPoint = name,
                Result = "⏳ Ожидает",
                Inspector = inspector ?? "",
                CheckDate = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            Log.Information("ОТК: добавлена точка {Point} для заказа {Id}", name, _orderId);
            await RefreshGrid();
        }

        private async void MarkPassed_Click(object sender, RoutedEventArgs e)
        {
            if (ChecksGrid.SelectedItem is not QualityCheck selected) return;
            _db = new AppDbContext();
            var item = await _db.QualityChecks.FindAsync(selected.Id);
            if (item == null) return;
            item.Result = "✅ Пройдено";
            item.CheckDate = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            Log.Information("ОТК: пройдено — {Point}", item.CheckPoint);
            await RefreshGrid();
        }

        private async void MarkFailed_Click(object sender, RoutedEventArgs e)
        {
            if (ChecksGrid.SelectedItem is not QualityCheck selected) return;

            string? comment = ShowInput("Замечание", "Причина отклонения:");

            _db = new AppDbContext();
            var item = await _db.QualityChecks.FindAsync(selected.Id);
            if (item == null) return;
            item.Result = "❌ Не пройдено";
            item.Comment = comment ?? "";
            item.CheckDate = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            Log.Information("ОТК: не пройдено — {Point}, причина: {Comment}", item.CheckPoint, comment);
            await RefreshGrid();
        }

        private async void DeleteCheck_Click(object sender, RoutedEventArgs e)
        {
            if (ChecksGrid.SelectedItem is not QualityCheck selected) return;
            var res = MessageBox.Show($"Удалить точку '{selected.CheckPoint}'?",
                "Подтверждение", MessageBoxButton.YesNo);
            if (res != MessageBoxResult.Yes) return;
            _db = new AppDbContext();
            var item = await _db.QualityChecks.FindAsync(selected.Id);
            if (item != null)
            {
                _db.QualityChecks.Remove(item);
                await _db.SaveChangesAsync();
            }
            await RefreshGrid();
        }
    }
}