using AsuProduction.Data;
using AsuProduction.Models;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;


namespace AsuProduction
{
    public class StockViewModel
    {
        public int Id { get; set; }
        public string MaterialName { get; set; } = "";
        public string SteelGrade { get; set; } = "";
        public double Quantity { get; set; }
        public string Unit { get; set; } = "";
        public double Reserved { get; set; }
        public double Available => Quantity - Reserved;
        public double MinQuantity { get; set; }
        public string StockStatus => Available <= 0 ? "⚠ Нет в наличии"
                                   : Available < MinQuantity ? "⚠ Мало"
                                   : "✔ В наличии";
        public DateTime LastUpdate { get; set; }
        public string? Notes { get; set; }
    }

    public partial class StockWindow : Window
    {
        private AppDbContext _db = new();

        public StockWindow()
        {
            InitializeComponent();
            _ = LoadStockAsync();
        }

        private async Task LoadStockAsync()
        {
            _db = new AppDbContext();

            var items = await _db.StockItems.ToListAsync();

            // Зарезервировано из BOM
            var bom = await _db.BillOfMaterials.ToListAsync();
            var reserved = bom
                .GroupBy(m => new { m.MaterialName, m.SteelGrade })
                .ToDictionary(g => g.Key, g => g.Sum(m => m.Quantity));

            var viewModels = items.Select(s => new StockViewModel
            {
                Id = s.Id,
                MaterialName = s.MaterialName,
                SteelGrade = s.SteelGrade,
                Unit = s.Unit,
                Quantity = s.Quantity,
                MinQuantity = s.MinQuantity,
                LastUpdate = s.LastUpdate,
                Notes = s.Notes,
                Reserved = reserved.TryGetValue(
                    new { s.MaterialName, s.SteelGrade }, out var r) ? r : 0
            })
            .OrderBy(m => m.MaterialName)
            .ToList();

            StockGrid.ItemsSource = viewModels;
            TotalBlock.Text = $"Позиций на складе: {viewModels.Count}  |  " +
                              $"Дефицит по: {viewModels.Count(m => m.Available <= 0)} позициям";
        }

        private void AddStock_Click(object sender, RoutedEventArgs e)
        {
            var form = new AddStockForm { Owner = this };
            if (form.ShowDialog() == true)
                _ = LoadStockAsync();
        }

        private void EditStock_Click(object sender, RoutedEventArgs e)
        {
            if (StockGrid.SelectedItem is not StockViewModel selected)
            { MessageBox.Show("Выберите позицию!", "АСУ"); return; }

            var form = new EditStockForm(selected.Id) { Owner = this };
            if (form.ShowDialog() == true)
                _ = LoadStockAsync();
        }
        private void ExportStock_Click(object sender, RoutedEventArgs e)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Склад");

            ws.Cell(1, 1).Value = "Наименование";
            ws.Cell(1, 2).Value = "Марка стали";
            ws.Cell(1, 3).Value = "На складе";
            ws.Cell(1, 4).Value = "Ед. изм.";
            ws.Cell(1, 5).Value = "Зарезервировано";
            ws.Cell(1, 6).Value = "Доступно";
            ws.Cell(1, 7).Value = "Статус";

            var header = ws.Range("A1:G1");
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#2D3448");
            header.Style.Font.FontColor = XLColor.White;

            var items = _db.StockItems.ToList();
            for (int i = 0; i < items.Count; i++)
            {
                var s = items[i];
                int row = i + 2;
                ws.Cell(row, 1).Value = s.MaterialName;
                ws.Cell(row, 2).Value = s.SteelGrade;
                ws.Cell(row, 3).Value = s.Quantity;
                ws.Cell(row, 4).Value = s.Unit;
                ws.Cell(row, 5).Value = s.Reserved;
                ws.Cell(row, 6).Value = s.Quantity - s.Reserved;
                ws.Cell(row, 7).Value = s.Quantity < s.MinQuantity ? "Дефицит" : "Норма";

                // Подсветка дефицита красным
                if (s.Quantity < s.MinQuantity)
                    ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF5F5");
            }

            ws.Columns().AdjustToContents();

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel файл|*.xlsx",
                FileName = $"Склад_{DateTime.UtcNow:yyyy-MM-dd}"
            };

            if (dialog.ShowDialog() == true)
            {
                wb.SaveAs(dialog.FileName);
                MessageBox.Show("Файл сохранён!", "АСУ", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void DeleteStock_Click(object sender, RoutedEventArgs e)
        {
            if (StockGrid.SelectedItem is not StockViewModel selected)
            { MessageBox.Show("Выберите позицию!", "АСУ"); return; }

            var res = MessageBox.Show(
                $"Удалить '{selected.MaterialName}' из склада?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;

            _db = new AppDbContext();
            var item = await _db.StockItems.FindAsync(selected.Id);
            if (item != null)
            {
                _db.StockItems.Remove(item);
                await _db.SaveChangesAsync();
            }
            await LoadStockAsync();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
            => _ = LoadStockAsync();
    }
}