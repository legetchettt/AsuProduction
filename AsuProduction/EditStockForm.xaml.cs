using AsuProduction.Data;
using AsuProduction.Models;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AsuProduction
{
    public partial class EditStockForm : Window
    {
        private readonly int _itemId;
        private AppDbContext _db = new();

        public EditStockForm(int itemId)
        {
            InitializeComponent();
            _itemId = itemId;
            LoadItem();
        }

        private void LoadItem()
        {
            var item = _db.StockItems.Find(_itemId);
            if (item == null) { Close(); return; }

            NameBox.Text = item.MaterialName;
            GradeBox.Text = item.SteelGrade;
            QuantityBox.Text = item.Quantity.ToString("G");
            MinBox.Text = item.MinQuantity.ToString("G");
            NotesBox.Text = item.Notes ?? "";

            foreach (ComboBoxItem ci in UnitBox.Items)
                if (ci.Content?.ToString() == item.Unit)
                { UnitBox.SelectedItem = ci; break; }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            bool ok = true;
            ok &= Validate(NameBox, !string.IsNullOrWhiteSpace(NameBox.Text));
            ok &= Validate(QuantityBox, double.TryParse(QuantityBox.Text, out double qty));
            ok &= Validate(MinBox, double.TryParse(MinBox.Text, out double min));

            if (!ok)
            {
                MessageBox.Show("Проверьте заполнение полей.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _db = new AppDbContext();
            var item = _db.StockItems.Find(_itemId);
            if (item == null) return;

            item.MaterialName = NameBox.Text.Trim();
            item.SteelGrade = GradeBox.Text.Trim();
            item.Quantity = qty;
            item.MinQuantity = min;
            item.Unit = (UnitBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "кг";
            item.Notes = NotesBox.Text.Trim();
            item.LastUpdate = DateTime.UtcNow;

            _db.SaveChanges();
            DialogResult = true;
            Close();
        }

        private static bool Validate(TextBox box, bool valid)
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