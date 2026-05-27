using AsuProduction.Data;
using AsuProduction.Models;
using System;
using System.Windows;
using System.Windows.Controls;

namespace AsuProduction
{
    public partial class AddTaskForm : Window
    {
        private AppDbContext _db = new AppDbContext();
        private int _orderId;

        public AddTaskForm(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            OperationBox.SelectedIndex = 0;
            WorkCenterBox.SelectedIndex = 0;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!double.TryParse(NormHoursBox.Text.Replace(",", "."),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out double hours) || hours <= 0)
            {
                MessageBox.Show("Введите корректные нормо-часы!", "Ошибка");
                return;
            }

            var task = new ProductionTask
            {
                OrderId = _orderId,
                OperationName = (OperationBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "",
                WorkCenter = (WorkCenterBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "",
                NormHours = hours,
                AssignedWorker = WorkerBox.Text.Trim(),
                PlannedStart = DateTime.UtcNow,
                PlannedEnd = DateTime.UtcNow.AddHours(hours),
                Status = "Ожидает"
            };

            _db.ProductionTasks.Add(task);
            _db.SaveChanges();
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}