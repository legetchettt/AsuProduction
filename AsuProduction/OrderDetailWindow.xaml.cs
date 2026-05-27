using AsuProduction.Data;
using AsuProduction.Models;
using Microsoft.EntityFrameworkCore;
using System.Windows;
using AsuProduction.Services;
using System.Windows.Controls;

namespace AsuProduction
{
    public partial class OrderDetailWindow : Window
    {
        private AppDbContext _db = new AppDbContext();
        private Order _order;

        public OrderDetailWindow(int orderId)
        {
            InitializeComponent();
            _order = _db.Orders
                .Include(o => o.Materials)
                .Include(o => o.Tasks)
                .First(o => o.Id == orderId);
            LoadData();
        }

        private void LoadData()
        {
            TitleBlock.Text = $"Заказ {_order.Number}";
            StatusBlock.Text = _order.Status;
            CustomerBlock.Text = _order.Customer;
            EquipmentBlock.Text = _order.EquipmentType;
            MachineBlock.Text = _order.MachineModel;
            DeliveryBlock.Text = _order.DeliveryDate.ToString("dd.MM.yyyy");
            MaterialsGrid.ItemsSource = _order.Materials.ToList();
            TasksGrid.ItemsSource = _order.Tasks.ToList();
        }

        private void AddMaterial_Click(object sender, RoutedEventArgs e)
        {
            var form = new AddMaterialForm(_order.Id);
            form.Owner = this;
            if (form.ShowDialog() == true)
            {
                _order = _db.Orders
                    .Include(o => o.Materials)
                    .Include(o => o.Tasks)
                    .First(o => o.Id == _order.Id);
                LoadData();
            }
        }

        private void DeleteMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (MaterialsGrid.SelectedItem is BillOfMaterial mat)
            {
                var result = MessageBox.Show($"Удалить материал '{mat.MaterialName}'?",
                    "Подтверждение", MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    _db.BillOfMaterials.Remove(mat);
                    _db.SaveChanges();
                    _order = _db.Orders
                        .Include(o => o.Materials)
                        .Include(o => o.Tasks)
                        .First(o => o.Id == _order.Id);
                    LoadData();
                }
            }
            else
                MessageBox.Show("Выберите материал!", "АСУ");
        }


        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            var form = new AddTaskForm(_order.Id);
            form.Owner = this;
            if (form.ShowDialog() == true)
            {
                _order = _db.Orders
                    .Include(o => o.Materials)
                    .Include(o => o.Tasks)
                    .First(o => o.Id == _order.Id);
                LoadData();
            }
        }

        private void StartTask_Click(object sender, RoutedEventArgs e)
        {
            if (TasksGrid.SelectedItem is ProductionTask task)
            {
                if (task.Status != "Ожидает")
                { MessageBox.Show("Операция уже начата или завершена!", "АСУ"); return; }

                var dbTask = _db.ProductionTasks.Find(task.Id);
                dbTask!.Status = "В работе";
                dbTask.ActualStart = DateTime.UtcNow;
                _db.SaveChanges();

                _order.Status = "В производстве";
                _db.SaveChanges();
                Reload();
            }
            else MessageBox.Show("Выберите операцию!", "АСУ");
        }

        private void CompleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (TasksGrid.SelectedItem is ProductionTask task)
            {
                if (task.Status != "В работе")
                { MessageBox.Show("Сначала начните операцию!", "АСУ"); return; }

                var dbTask = _db.ProductionTasks.Find(task.Id);
                dbTask!.Status = "Завершена";
                dbTask.ActualEnd = DateTime.UtcNow;
                _db.SaveChanges();

                var allTasks = _db.ProductionTasks.Where(t => t.OrderId == _order.Id).ToList();
                if (allTasks.All(t => t.Status == "Завершена"))
                {
                    _order.Status = "Готов";
                    _db.SaveChanges();
                }
                Reload();
            }
            else MessageBox.Show("Выберите операцию!", "АСУ");
        }

        // Вспомогательный метод — добавь в класс
        private void Reload()
        {
            _order = _db.Orders
                .Include(o => o.Materials)
                .Include(o => o.Tasks)
                .First(o => o.Id == _order.Id);
            LoadData();
        }
        private void LaunchOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_order.Status == "Готов")
            {
                MessageBox.Show("Заказ уже завершён!", "АСУ");
                return;
            }

            var service = new Services.ReservationService(_db);
            var result = service.ReserveForOrder(_order.Id);

            if (result.Success)
            {
                string reserved = string.Join("\n", result.Reserved);
                MessageBox.Show(
                    $"✅ Заказ запущен в производство!\n\nЗарезервировано:\n{reserved}",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                string shortages = string.Join("\n", result.Shortages);
                string reserved = result.Reserved.Count > 0
                    ? "\n\nЧастично зарезервировано:\n" + string.Join("\n", result.Reserved)
                    : "";

                MessageBox.Show(
                    $"⚠ Недостаточно материалов на складе!\n\n{shortages}{reserved}",
                    "Дефицит материалов", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            // Обновляем данные
            _order = _db.Orders
                .Include(o => o.Materials)
                .Include(o => o.Tasks)
                .First(o => o.Id == _order.Id);
            LoadData();
        }
        private void Reserve_Click(object sender, RoutedEventArgs e)
    => LaunchOrder_Click(sender, e); // переиспользуем ту же логику

        private void Release_Click(object sender, RoutedEventArgs e)
        {
            var confirm = MessageBox.Show(
                "Снять резервирование всех материалов по этому заказу?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            var service = new Services.ReservationService(_db);
            service.ReleaseForOrder(_order.Id);

            MessageBox.Show("Резерв снят.", "АСУ", MessageBoxButton.OK, MessageBoxImage.Information);

            _order = _db.Orders
                .Include(o => o.Materials)
                .Include(o => o.Tasks)
                .First(o => o.Id == _order.Id);
            LoadData();
        }

        private void GeneratePdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var service = new Services.PdfReportService();
                string path = service.GenerateOrderPassport(_order);
                MessageBox.Show($"PDF сохранён на рабочий стол:\n{path}", "Готово!");
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка");
            }
        }
        private void Otk_Click(object sender, RoutedEventArgs e)
        {
            var window = new QualityWindow(_order.Id);
            window.Owner = this;
            window.ShowDialog();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}