using AsuProduction.Data;
using AsuProduction.Models;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace AsuProduction
{
    public partial class DashboardWindow : Window
    {
        public DashboardWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using var db = new AppDbContext();
            var today = DateTime.UtcNow.Date;

            // ===== ЗАКАЗЫ =====
            var orders = db.Orders.ToList();

            int total = orders.Count;
            int inProgress = orders.Count(o => o.Status == "В производстве");
            int overdueCnt = orders.Count(o => o.Status != "Готов"
                                              && o.DeliveryDate.Date < today);

            // ===== ДЕФИЦИТ (как в StockWindow) =====
            var stockItems = db.StockItems.ToList();
            var bom = db.BillOfMaterials.ToList();

            var reservedDict = bom
                .GroupBy(m => new { m.MaterialName, m.SteelGrade })
                .ToDictionary(g => g.Key, g => g.Sum(m => m.Quantity));

            var deficit = stockItems
                .Select(s => new
                {
                    Item = s,
                    Reserved = reservedDict.TryGetValue(
                                    new { s.MaterialName, s.SteelGrade },
                                    out var r) ? r : 0
                })
                .Select(x => new
                {
                    x.Item.MaterialName,
                    x.Item.SteelGrade,
                    x.Item.Unit,
                    Quantity = x.Item.Quantity,
                    MinQuantity = x.Item.MinQuantity,
                    x.Reserved,
                    Available = x.Item.Quantity - x.Reserved
                })
                .Where(x => x.Available <= 0 || x.Available < x.MinQuantity)
                .OrderBy(x => x.Available)
                .ToList();

            // ===== KPI КАРТОЧКИ =====
            TotalOrders.Text = total.ToString();
            InProgress.Text = inProgress.ToString();
            Overdue.Text = overdueCnt.ToString();
            StockDeficit.Text = deficit.Count.ToString();

            // ===== ТАБЛИЦА «Просроченные» =====
            OverdueGrid.ItemsSource = orders
                .Where(o => o.Status != "Готов" && o.DeliveryDate.Date < today)
                .OrderBy(o => o.DeliveryDate)
                .ToList();

            // ===== ТАБЛИЦА «Дефицит» =====
            DeficitGrid.ItemsSource = deficit
                .Select(d => new
                {
                    MaterialName = $"{d.MaterialName} ({d.SteelGrade})",
                    Quantity = d.Available, // в колонку «На складе» — доступно
                    MinQuantity = d.MinQuantity
                })
                .ToList();

            // ===== КРУГОВАЯ ДИАГРАММА «Статусы» =====
            var statusGroups = orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            var colorMap = new Dictionary<string, SKColor>
            {
                ["Новый"] = new SKColor(99, 179, 237),  // синий
                ["В производстве"] = new SKColor(104, 211, 145), // зелёный
                ["Готов"] = new SKColor(252, 129, 129), // красный/розовый
                ["⚠ Просрочен"] = new SKColor(246, 173, 85),  // оранжевый
            };

            StatusPieChart.Series = statusGroups.Select(g =>
            {
                var color = colorMap.TryGetValue(g.Status, out var c)
                    ? c : new SKColor(160, 174, 192);
                return new PieSeries<int>
                {
                    Name = g.Status,
                    Values = new[] { g.Count },
                    Fill = new SolidColorPaint(color),
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsSize = 14,
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle
                };
            }).Cast<ISeries>().ToArray();

            // ===== ГРАФИК «Поставки по месяцам» (срок сдачи) =====
            var byMonth = orders
                .GroupBy(o => new { o.DeliveryDate.Year, o.DeliveryDate.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new
                {
                    Label = new DateTime(g.Key.Year, g.Key.Month, 1)
                                .ToString("MMM yyyy",
                                          CultureInfo.GetCultureInfo("ru-RU")),
                    Count = g.Count()
                })
                .ToList();

            var textPaint = new SolidColorPaint(new SKColor(160, 174, 192));

            DeliveryChart.Series = new ISeries[]
            {
                new ColumnSeries<int>
                {
                    Name   = "Заказов",
                    Values = byMonth.Select(x => x.Count).ToArray(),
                    Fill   = new SolidColorPaint(new SKColor(99, 179, 237)),
                    DataLabelsPaint    = textPaint,
                    DataLabelsSize     = 12,
                    DataLabelsPosition = LiveChartsCore.Measure.DataLabelsPosition.Top
                }
            };

            DeliveryChart.XAxes = new[]
            {
                new Axis
                {
                    Labels      = byMonth.Select(x => x.Label).ToArray(),
                    LabelsPaint = textPaint,
                    TextSize    = 12,
                    SeparatorsPaint = new SolidColorPaint(new SKColor(45,52,72)){ StrokeThickness = 1 }
                }
            };
            DeliveryChart.YAxes = new[]
            {
                new Axis
                {
                    LabelsPaint = textPaint,
                    TextSize    = 12,
                    MinLimit    = 0,
                    SeparatorsPaint = new SolidColorPaint(new SKColor(45,52,72)){ StrokeThickness = 1 }
                }
            };
        }
    }
}