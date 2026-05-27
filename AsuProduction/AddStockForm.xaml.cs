using AsuProduction.Data;
using AsuProduction.Models;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AsuProduction
{
    public partial class AddStockForm : Window
    {
        private AppDbContext _db = new();

        public AddStockForm()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            bool ok = true;
            ok &= Validate(MaterialNameBox, !string.IsNullOrWhiteSpace(MaterialNameBox.Text));
            ok &= Validate(QuantityBox, double.TryParse(QuantityBox.Text, out double qty) && qty > 0);

            if (!ok)
            {
                MessageBox.Show("Заполните обязательные поля корректно.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string unit = (UnitBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "кг";
            string grade = (SteelGradeBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
            // Убираем placeholder
            if (grade.StartsWith("—")) grade = "";

            _db = new AppDbContext();

            // Ищем существующую позицию — если есть, прибавляем количество
            var existing = _db.StockItems.Find(
                // Ищем по имени и марке вручную
                0); // временная заглушка, используем LINQ ниже
            existing = null; // сбрасываем

            var found = _db.StockItems
                .FirstOrDefault(s =>
                    s.MaterialName == MaterialNameBox.Text.Trim() &&
                    s.SteelGrade == grade &&
                    s.Unit == unit);

            if (found != null)
            {
                // Пополнение существующей позиции
                found.Quantity += qty;
                found.LastUpdate = DateTime.UtcNow;
            }
            else
            {
                // Новая позиция
                _db.StockItems.Add(new StockItem
                {
                    MaterialName = MaterialNameBox.Text.Trim(),
                    SteelGrade = grade,
                    Unit = unit,
                    Quantity = qty,
                    MinQuantity = 10,
                    LastUpdate = DateTime.UtcNow
                });
            }

            _db.SaveChanges();

            MessageBox.Show(
                $"Материал '{MaterialNameBox.Text.Trim()}' ({qty} {unit}) оприходован!",
                "АСУ", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResult = true;
            Close();
        }

        private static bool Validate(System.Windows.Controls.Control box, bool valid)
        {
            box.BorderBrush = valid
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2D3448"))
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E53E3E"));
            return valid;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
            => DialogResult = false;
    }
}