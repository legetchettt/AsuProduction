using AsuProduction.Data;
using System;
using System.Linq;
using System.Text;

namespace AsuProduction.Services
{
    public static class NotificationService
    {
        /// <summary>
        /// Возвращает текст уведомления или null, если критических событий нет.
        /// </summary>
        public static string? BuildCriticalReport()
        {
            using var db = new AppDbContext();
            var today = DateTime.UtcNow.Date;

            // ===== 1. ПРОСРОЧЕННЫЕ ЗАКАЗЫ =====
            var overdue = db.Orders
                .Where(o => o.Status != "Готов"
                         && o.DeliveryDate.Date < today)
                .OrderBy(o => o.DeliveryDate)
                .ToList();

            // ===== 2. ДЕФИЦИТ НА СКЛАДЕ =====
            // (повторяем формулу из StockWindow.LoadStockAsync)
            var stockItems = db.StockItems.ToList();
            var bom = db.BillOfMaterials.ToList();

            var reservedDict = bom
                .GroupBy(m => new { m.MaterialName, m.SteelGrade })
                .ToDictionary(g => g.Key, g => g.Sum(m => m.Quantity));

            var lowStock = stockItems
                .Select(s => new
                {
                    Item = s,
                    Reserved = reservedDict.TryGetValue(
                                    new { s.MaterialName, s.SteelGrade },
                                    out var r) ? r : 0,
                })
                .Select(x => new
                {
                    x.Item,
                    x.Reserved,
                    Available = x.Item.Quantity - x.Reserved
                })
                // в дефицит попадают: доступно ≤ 0 ИЛИ доступно < минимума
                .Where(x => x.Available <= 0 || x.Available < x.Item.MinQuantity)
                .OrderBy(x => x.Available)
                .ToList();

            if (overdue.Count == 0 && lowStock.Count == 0)
                return null;

            var sb = new StringBuilder();

            if (overdue.Count > 0)
            {
                sb.AppendLine($"⚠ ПРОСРОЧЕННЫЕ ЗАКАЗЫ ({overdue.Count}):");
                foreach (var o in overdue.Take(5))
                    sb.AppendLine($"  • {o.Number} — {o.Customer}  " +
                                  $"(срок: {o.DeliveryDate:dd.MM.yyyy})");
                if (overdue.Count > 5)
                    sb.AppendLine($"  …и ещё {overdue.Count - 5}");
                sb.AppendLine();
            }

            if (lowStock.Count > 0)
            {
                sb.AppendLine($"📦 ДЕФИЦИТ НА СКЛАДЕ ({lowStock.Count}):");
                foreach (var x in lowStock.Take(8))
                {
                    var s = x.Item;
                    string status = x.Available <= 0
                        ? "⚠ НЕТ В НАЛИЧИИ"
                        : "⚠ мало";
                    sb.AppendLine($"  • {s.MaterialName} ({s.SteelGrade}) — {status}");
                    sb.AppendLine($"     доступно: {x.Available} {s.Unit}  " +
                                  $"(на складе: {s.Quantity}, " +
                                  $"резерв: {x.Reserved}, мин: {s.MinQuantity})");
                }
                if (lowStock.Count > 8)
                    sb.AppendLine($"  …и ещё {lowStock.Count - 8}");
            }

            return sb.ToString().TrimEnd();
        }
    }
}