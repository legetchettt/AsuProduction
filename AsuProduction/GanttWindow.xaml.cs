using AsuProduction.Data;
using AsuProduction.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace AsuProduction
{
    public partial class GanttWindow : Window
    {
        private const double ROW_HEIGHT = 44;
        private const double LABEL_WIDTH = 210;
        private const double HEADER_HEIGHT = 40;
        private const double DAY_WIDTH = 30;

        private List<Order> _orders = new();
        private double _cellWidth = DAY_WIDTH;

        public GanttWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadOrders();
        }

        // ─── Загрузка ───────────────────────────────────────────────────────────

        private void LoadOrders()
        {
            using var db = new AppDbContext();
            _orders = db.Orders.Include(o => o.Tasks).ToList();

            OrderFilter.SelectionChanged -= OrderFilter_Changed;
            ScaleFilter.SelectionChanged -= OrderFilter_Changed;

            OrderFilter.Items.Clear();
            OrderFilter.Items.Add(new ComboBoxItem { Content = "Все заказы", Tag = null });
            foreach (var o in _orders)
                OrderFilter.Items.Add(new ComboBoxItem
                {
                    Content = $"{o.Number} — {o.Customer}",
                    Tag = o.Id
                });
            OrderFilter.SelectedIndex = 0;

            OrderFilter.SelectionChanged += OrderFilter_Changed;
            ScaleFilter.SelectionChanged += OrderFilter_Changed;

            DrawGantt();
        }

        private void OrderFilter_Changed(object sender, SelectionChangedEventArgs e)
            => DrawGantt();

        // ─── Основная отрисовка ─────────────────────────────────────────────────

        private void DrawGantt()
        {
            if (GanttCanvas == null) return;
            GanttCanvas.Children.Clear();

            var scaleItem = (ScaleFilter?.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "День";
            _cellWidth = scaleItem switch
            {
                "Неделя" => DAY_WIDTH * 7,
                "Месяц" => DAY_WIDTH * 30,
                _ => DAY_WIDTH
            };

            var tasks = GetFilteredTasks();
            var minDate = tasks.Count > 0
                ? tasks.Min(t => t.task.PlannedStart).Date
                : DateTime.UtcNow.Date;
            var maxDate = tasks.Count > 0
                ? tasks.Max(t => t.task.PlannedEnd).Date.AddDays(1)
                : DateTime.UtcNow.Date.AddDays(30);

            int totalDays = Math.Max(30, (int)(maxDate - minDate).TotalDays + 2);

            double totalWidth = LABEL_WIDTH + totalDays * (_cellWidth / (scaleItem == "Месяц" ? 30.0 : 1.0)) * (scaleItem == "Месяц" ? 30.0 : 1.0) + 60;
            // Упрощённый расчёт ширины
            totalWidth = scaleItem == "Месяц"
                ? LABEL_WIDTH + totalDays * (DAY_WIDTH) + 60
                : LABEL_WIDTH + totalDays * _cellWidth + 60;

            double totalHeight = HEADER_HEIGHT + tasks.Count * ROW_HEIGHT + 8;

            GanttCanvas.Width = totalWidth;
            GanttCanvas.Height = totalHeight;

            DrawBackground(totalWidth, totalHeight);
            DrawGrid(minDate, totalDays, tasks.Count);

            if (tasks.Count == 0)
                DrawEmptyMessage(totalWidth, totalHeight);
            else
                DrawTasks(tasks, minDate);
        }

        private List<(ProductionTask task, Order order)> GetFilteredTasks()
        {
            var result = new List<(ProductionTask, Order)>();
            var selected = (OrderFilter?.SelectedItem as ComboBoxItem)?.Tag;

            if (selected == null)
            {
                foreach (var o in _orders)
                    foreach (var t in o.Tasks)
                        result.Add((t, o));
            }
            else
            {
                int id = (int)selected;
                var order = _orders.FirstOrDefault(o => o.Id == id);
                if (order != null)
                    foreach (var t in order.Tasks)
                        result.Add((t, order));
            }
            return result;
        }

        // ─── Фон ────────────────────────────────────────────────────────────────

        private void DrawBackground(double w, double h)
        {
            AddRect(0, 0, w, h, Color.FromRgb(30, 34, 52));
        }

        // ─── Сетка и шапка ──────────────────────────────────────────────────────

        private void DrawGrid(DateTime minDate, int totalDays, int rowCount)
        {
            // Шапка
            AddRect(0, 0, GanttCanvas.Width, HEADER_HEIGHT, Color.FromRgb(20, 23, 38));
            AddText("Операция / Заказ", 10, 12, Colors.White, 12, true);

            // Разделитель колонки меток
            AddLine(LABEL_WIDTH, 0, LABEL_WIDTH,
                    HEADER_HEIGHT + rowCount * ROW_HEIGHT, "#4A5568", 1.5);

            // Горизонтальные линии строк
            for (int i = 0; i <= rowCount; i++)
            {
                double y = HEADER_HEIGHT + i * ROW_HEIGHT;
                AddLine(0, y, GanttCanvas.Width, y, "#2A3050");
            }

            var scaleItem = (ScaleFilter?.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "День";
            if (scaleItem == "День") DrawDayScale(minDate, totalDays, rowCount);
            else if (scaleItem == "Неделя") DrawWeekScale(minDate, totalDays, rowCount);
            else DrawMonthScale(minDate, totalDays, rowCount);
        }

        private void DrawDayScale(DateTime minDate, int totalDays, int rowCount)
        {
            double fullH = HEADER_HEIGHT + rowCount * ROW_HEIGHT;
            string curMonth = "";

            for (int d = 0; d < totalDays; d++)
            {
                var date = minDate.AddDays(d);
                double x = LABEL_WIDTH + d * _cellWidth;

                if (date.DayOfWeek == DayOfWeek.Saturday ||
                    date.DayOfWeek == DayOfWeek.Sunday)
                {
                    AddRect(x, 0, _cellWidth, fullH,
                            Color.FromArgb(25, 255, 255, 255));
                }

                AddLine(x, HEADER_HEIGHT / 2, x, fullH, "#2A3050");

                AddText(date.Day.ToString(), x + 4, HEADER_HEIGHT / 2 + 4,
                        date.DayOfWeek == DayOfWeek.Sunday
                            ? Color.FromRgb(252, 129, 129)
                            : Colors.LightGray, 10);

                string month = date.ToString("MMMM yyyy");
                if (month != curMonth)
                {
                    double textX = Math.Max(x + 4, LABEL_WIDTH + 4);
                    AddText(date.ToString("MMM yyyy"), textX, 6,
                            Colors.White, 11, true, 120);
                    curMonth = month;
                }
            }
        }

        private void DrawWeekScale(DateTime minDate, int totalDays, int rowCount)
        {
            double fullH = HEADER_HEIGHT + rowCount * ROW_HEIGHT;
            string curMonth = "";
            int week = 0;

            for (int d = 0; d < totalDays; d += 7, week++)
            {
                var date = minDate.AddDays(d);
                double x = LABEL_WIDTH + week * _cellWidth;

                AddLine(x, 0, x, fullH, "#3A4058");
                AddText($"{date:dd.MM}", x + 6, HEADER_HEIGHT / 2 + 4,
                        Colors.LightGray, 10);

                string month = date.ToString("MMMM yyyy");
                if (month != curMonth)
                {
                    AddText(date.ToString("MMM yyyy"), x + 4, 6,
                            Colors.White, 11, true, 120);
                    curMonth = month;
                }
            }
        }

        private void DrawMonthScale(DateTime minDate, int totalDays, int rowCount)
        {
            double fullH = HEADER_HEIGHT + rowCount * ROW_HEIGHT;
            var cur = new DateTime(minDate.Year, minDate.Month, 1);

            while (cur <= minDate.AddDays(totalDays))
            {
                int days = (int)(cur - minDate).TotalDays;
                double x = LABEL_WIDTH + days * DAY_WIDTH;
                double nextX = LABEL_WIDTH +
                               (int)(cur.AddMonths(1) - minDate).TotalDays * DAY_WIDTH;

                AddLine(x, 0, x, fullH, "#3A4058");

                double cellCenter = (x + nextX) / 2.0 - 24;
                double textX = Math.Max(cellCenter, LABEL_WIDTH + 6);
                AddText(cur.ToString("MMMM yyyy"), textX,
                        HEADER_HEIGHT / 2 - 6,
                        Colors.White, 11, true, nextX - x - 8);

                cur = cur.AddMonths(1);
            }
        }

        // ─── Отрисовка задач ────────────────────────────────────────────────────

        private void DrawTasks(List<(ProductionTask task, Order order)> tasks, DateTime minDate)
        {
            var statusColors = new Dictionary<string, Color>
            {
                ["Ожидает"] = Color.FromRgb(74, 85, 104),
                ["В работе"] = Color.FromRgb(49, 130, 206),
                ["Завершена"] = Color.FromRgb(72, 187, 120),
                ["Просрочена"] = Color.FromRgb(245, 101, 101),
            };

            var scaleItem = (ScaleFilter?.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "День";

            for (int i = 0; i < tasks.Count; i++)
            {
                var (task, order) = tasks[i];
                double y = HEADER_HEIGHT + i * ROW_HEIGHT;

                // Чередование фона строк
                if (i % 2 == 0)
                    AddRect(0, y, GanttCanvas.Width, ROW_HEIGHT,
                            Color.FromArgb(18, 255, 255, 255));

                // Метки слева
                AddText(task.OperationName, 10, y + 6, Colors.White, 11);
                AddText(order.Number, 10, y + 24, Colors.LightGray, 9);

                // Расчёт позиции полосы
                var start = task.PlannedStart.Date;
                var end = task.PlannedEnd.Date;
                int startDay = (int)(start - minDate).TotalDays;
                int durDays = Math.Max(1, (int)(end - start).TotalDays);

                double barX, barW;
                if (scaleItem == "Месяц")
                {
                    barX = LABEL_WIDTH + startDay * DAY_WIDTH;
                    barW = Math.Max(8, durDays * DAY_WIDTH - 4);
                }
                else
                {
                    barX = LABEL_WIDTH + startDay * _cellWidth;
                    barW = Math.Max(8, durDays * _cellWidth - 4);
                }

                double barY = y + 7;
                double barH = ROW_HEIGHT - 14;

                var color = statusColors.TryGetValue(task.Status, out var c)
                    ? c : Color.FromRgb(74, 85, 104);

                // Тень
                AddRect(barX + 2, barY + 2, barW, barH,
                        Color.FromArgb(50, 0, 0, 0), 5);

                // Полоса
                var bar = new Rectangle
                {
                    Width = barW,
                    Height = barH,
                    RadiusX = 5,
                    RadiusY = 5,
                    Fill = new SolidColorBrush(color),
                    ToolTip = $"{task.OperationName}\n" +
                              $"Заказ: {order.Number}\n" +
                              $"Статус: {task.Status}\n" +
                              $"Начало: {start:dd.MM.yyyy}\n" +
                              $"Конец:  {end:dd.MM.yyyy}\n" +
                              $"Норма:  {task.NormHours:F1} ч"
                };
                Canvas.SetLeft(bar, barX);
                Canvas.SetTop(bar, barY);
                GanttCanvas.Children.Add(bar);

                // Прогресс для задач «В работе»
                if (task.Status == "В работе" && task.ActualStart.HasValue)
                {
                    int actual = Math.Max(0,
                        (int)(DateTime.UtcNow - task.ActualStart.Value).TotalDays);
                    double pWidth = scaleItem == "Месяц"
                        ? actual * DAY_WIDTH
                        : actual * _cellWidth;
                    double progressW = Math.Min(pWidth, barW);
                    if (progressW > 0)
                        AddRect(barX, barY, progressW, barH,
                                Color.FromRgb(99, 179, 237), 5);
                }

                // Текст на полосе
                if (barW > 50)
                    AddText(task.OperationName, barX + 6, barY + 4,
                            Colors.White, 9, false, barW - 12);
            }
        }

        // ─── Пустое состояние ───────────────────────────────────────────────────

        private void DrawEmptyMessage(double w, double h)
        {
            AddText("📅  Нет операций для отображения",
                    w / 2 - 160, HEADER_HEIGHT + 30, Colors.LightGray, 15, true);
            AddText("Добавьте производственные операции в карточке заказа",
                    w / 2 - 200, HEADER_HEIGHT + 60,
                    Color.FromRgb(160, 174, 192), 11);
        }

        // ─── Прокрутка ──────────────────────────────────────────────────────────

        private void ScrollLeft_Click(object sender, RoutedEventArgs e)
            => GanttScroller.ScrollToHorizontalOffset(
                Math.Max(0, GanttScroller.HorizontalOffset - _cellWidth * 7));

        private void ScrollRight_Click(object sender, RoutedEventArgs e)
            => GanttScroller.ScrollToHorizontalOffset(
                GanttScroller.HorizontalOffset + _cellWidth * 7);

        // ─── Вспомогательные примитивы ──────────────────────────────────────────

        private void AddRect(double x, double y, double w, double h,
                             Color fill, double radius = 0)
        {
            var r = new Rectangle
            {
                Width = w,
                Height = h,
                RadiusX = radius,
                RadiusY = radius,
                Fill = new SolidColorBrush(fill)
            };
            Canvas.SetLeft(r, x);
            Canvas.SetTop(r, y);
            GanttCanvas.Children.Add(r);
        }

        private void AddLine(double x1, double y1, double x2, double y2,
                             string hex, double thickness = 1)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString(hex)),
                StrokeThickness = thickness
            };
            GanttCanvas.Children.Add(line);
        }

        private void AddText(string text, double x, double y,
                             Color color, double size,
                             bool bold = false, double maxWidth = 0)
        {
            var tb = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(color),
                FontSize = size,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = maxWidth > 0 ? maxWidth : LABEL_WIDTH - 14
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            GanttCanvas.Children.Add(tb);
        }

        // ─── Экспорт PNG ────────────────────────────────────────────────────────

        private void ExportPng_Click(object sender, RoutedEventArgs e)
        {
            GanttCanvas.Measure(new Size(GanttCanvas.Width, GanttCanvas.Height));
            GanttCanvas.Arrange(new Rect(0, 0, GanttCanvas.Width, GanttCanvas.Height));

            var rtb = new RenderTargetBitmap(
                (int)GanttCanvas.Width, (int)GanttCanvas.Height,
                96, 96, PixelFormats.Pbgra32);
            rtb.Render(GanttCanvas);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));

            string path = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"Ганта_{DateTime.UtcNow:yyyyMMdd_HHmm}.png");

            using var stream = System.IO.File.Create(path);
            encoder.Save(stream);

            MessageBox.Show($"PNG сохранён:\n{path}", "Готово",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}