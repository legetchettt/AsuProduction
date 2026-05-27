using AsuProduction.Data;
using AsuProduction.Models;
using AsuProduction.Services;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace AsuProduction
{
    public partial class MainWindow : Window
    {
        private AppDbContext _db = new AppDbContext();

        public MainWindow()
        {
            
            InitializeComponent();
            
            ApplyRoleRestrictions();
            

            OrdersGrid.SelectionChanged += (s, e) =>
                StatusBarSelected.Text = $"Выбрано: {OrdersGrid.SelectedItems.Count}";

            Loaded += async (s, e) => await LoadOrdersAsync();
            
            CheckNotifications();
            
        }

        private void ApplyRoleRestrictions()
        {
            var user = SessionService.CurrentUser;
            if (user == null) return;

            UserNameText.Text = $"{user.FullName}  |  {user.Role}";

            if (user.Role == "Кладовщик")
            {
                OrdersPanel.Visibility = Visibility.Collapsed;
                GanttButton.Visibility = Visibility.Collapsed;
                DashboardButton.Visibility = Visibility.Collapsed;
                ReportsButton.Visibility = Visibility.Collapsed;
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            SessionService.Logout();
            var login = new LoginWindow();
            if (login.ShowDialog() == true)
            {
                OrdersPanel.Visibility = Visibility.Visible;
                GanttButton.Visibility = Visibility.Visible;
                DashboardButton.Visibility = Visibility.Visible;
                ReportsButton.Visibility = Visibility.Visible;

                ApplyRoleRestrictions();
                _ = LoadOrdersAsync();
            }
            else
            {
                Application.Current.Shutdown();
            }
        }

        private async Task LoadOrdersAsync() => await ApplyFilterAsync();

        private void Gantt_Click(object sender, RoutedEventArgs e)
            => new GanttWindow { Owner = this }.ShowDialog();

        private async Task ApplyFilterAsync()
        {
            if (SearchBox == null || StatusFilter == null || OrdersGrid == null) return;

            _db = new AppDbContext();
            var orders = await _db.Orders.ToListAsync();
            Log.Information("Загружено заказов: {Count}", orders.Count);

            foreach (var order in orders)
                if (order.DeliveryDate < DateTime.UtcNow && order.Status != "Готов")
                    order.Status = "⚠ Просрочен";

            string search = SearchBox.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
                orders = orders.Where(o =>
                    o.Number.ToLower().Contains(search) ||
                    o.Customer.ToLower().Contains(search) ||
                    o.EquipmentType.ToLower().Contains(search) ||
                    o.MachineModel.ToLower().Contains(search)
                ).ToList();

            var selectedStatus = (StatusFilter.SelectedItem as ComboBoxItem)?.Content.ToString();
            if (selectedStatus != "Все" && !string.IsNullOrEmpty(selectedStatus))
                orders = orders.Where(o => o.Status == selectedStatus).ToList();

            OrdersGrid.ItemsSource = orders;
            StatusBarText.Text = $"Всего записей: {orders.Count}";
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
            => _ = ApplyFilterAsync();

        private void StatusFilter_Changed(object sender, SelectionChangedEventArgs e)
            => _ = ApplyFilterAsync();

        private async void NewOrder_Click(object sender, RoutedEventArgs e)
        {
            var form = new OrderForm { Owner = this };
            if (form.ShowDialog() == true)
            {
                Log.Information("Создан новый заказ");
                await LoadOrdersAsync();
            }
        }

        private async void EditOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not Order order)
            { MessageBox.Show("Выберите заказ в таблице!", "АСУ"); return; }

            var form = new OrderForm(order.Id) { Owner = this };
            if (form.ShowDialog() == true)
            {
                Log.Information("Изменён заказ: {Number}", order.Number);
                await LoadOrdersAsync();
            }
        }

        private void ExportOrders_Click(object sender, RoutedEventArgs e)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Заказы");

            ws.Cell(1, 1).Value = "№ Заказа";
            ws.Cell(1, 2).Value = "Заказчик";
            ws.Cell(1, 3).Value = "Тип оборудования";
            ws.Cell(1, 4).Value = "Модель";
            ws.Cell(1, 5).Value = "Дата создания";
            ws.Cell(1, 6).Value = "Дата поставки";
            ws.Cell(1, 7).Value = "Статус";

            var header = ws.Range("A1:G1");
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#2D3448");
            header.Style.Font.FontColor = XLColor.White;
            header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            var orders = _db.Orders.ToList();
            for (int i = 0; i < orders.Count; i++)
            {
                var o = orders[i];
                int row = i + 2;
                ws.Cell(row, 1).Value = o.Number;
                ws.Cell(row, 2).Value = o.Customer;
                ws.Cell(row, 3).Value = o.EquipmentType;
                ws.Cell(row, 4).Value = o.MachineModel;
                ws.Cell(row, 5).Value = o.CreatedDate.ToShortDateString();
                ws.Cell(row, 6).Value = o.DeliveryDate.ToShortDateString();
                ws.Cell(row, 7).Value = o.Status;

                if (i % 2 == 1)
                    ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F7F8FC");
            }

            ws.Columns().AdjustToContents();

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel файл|*.xlsx",
                FileName = $"Заказы_{DateTime.UtcNow:yyyy-MM-dd}"
            };

            if (dialog.ShowDialog() == true)
            {
                wb.SaveAs(dialog.FileName);
                MessageBox.Show("Файл сохранён!", "АСУ",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not Order order)
            { MessageBox.Show("Выберите заказ в таблице!", "АСУ"); return; }

            var result = MessageBox.Show(
                $"Удалить заказ {order.Number}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            _db = new AppDbContext();
            var toDelete = await _db.Orders.FindAsync(order.Id);
            if (toDelete != null)
            {
                _db.Orders.Remove(toDelete);
                await _db.SaveChangesAsync();
                Log.Information("Удалён заказ: {Number}", order.Number);
            }
            await LoadOrdersAsync();
        }
        // ===== Проверка критических уведомлений при запуске =====
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                string? report = NotificationService.BuildCriticalReport();
                if (report != null)
                    new NotificationWindow(report) { Owner = this }.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось проверить уведомления: {ex.Message}",
                    "АСУ", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CheckNotifications()
        {
            using var db = new AppDbContext();

            var overdueOrders = db.Orders
                .Where(o => o.DeliveryDate < DateTime.UtcNow && o.Status != "Готов")
                .ToList();

            var deficitStock = db.StockItems
                .Where(s => s.Quantity < s.MinQuantity)
                .ToList();

            if (overdueOrders.Count == 0 && deficitStock.Count == 0)
                return;

            var message = "";

            if (overdueOrders.Count > 0)
            {
                message += $"⚠ ПРОСРОЧЕННЫЕ ЗАКАЗЫ ({overdueOrders.Count}):\n";
                foreach (var o in overdueOrders.Take(5))
                    message += $"  • {o.Number} — {o.Customer} (срок: {o.DeliveryDate:dd.MM.yyyy})\n";
                if (overdueOrders.Count > 5)
                    message += $"  ...и ещё {overdueOrders.Count - 5}\n";
                message += "\n";
            }

            if (deficitStock.Count > 0)
            {
                message += $"🔴 ДЕФИЦИТ МАТЕРИАЛОВ ({deficitStock.Count}):\n";
                foreach (var s in deficitStock.Take(5))
                    message += $"  • {s.MaterialName} — {s.Quantity} {s.Unit} (мин: {s.MinQuantity})\n";
                if (deficitStock.Count > 5)
                    message += $"  ...и ещё {deficitStock.Count - 5}\n";
            }

            var notif = new NotificationWindow(message) { Owner = this };
            notif.ShowDialog();
        }
        private void ShowNotifications_Click(object sender, RoutedEventArgs e)
        {
            string? report = NotificationService.BuildCriticalReport()
                             ?? "✅ Критических событий нет — всё в порядке.";
            new NotificationWindow(report) { Owner = this }.ShowDialog();
        }

        private void Stock_Click(object sender, RoutedEventArgs e)
            => new StockWindow { Owner = this }.ShowDialog();

        private void Dashboard_Click(object sender, RoutedEventArgs e)
            => new DashboardWindow { Owner = this }.ShowDialog();

        private void References_Click(object sender, RoutedEventArgs e)
            => new ReferencesWindow { Owner = this }.ShowDialog();

        private async void OrdersGrid_DoubleClick(object sender,
            System.Windows.Input.MouseButtonEventArgs e)
        {
            if (OrdersGrid.SelectedItem is Order order)
            {
                new OrderDetailWindow(order.Id) { Owner = this }.ShowDialog();
                await LoadOrdersAsync();
            }
        }


        private async void Refresh_Click(object sender, RoutedEventArgs e)
            => await LoadOrdersAsync();
    }

}