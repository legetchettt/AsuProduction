using AsuProduction.Data;
using AsuProduction.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AsuProduction.Services
{
    public class ReservationResult
    {
        public bool Success { get; set; }
        public List<string> Reserved { get; set; } = new();
        public List<string> Shortages { get; set; } = new();
        public List<string> NotFound { get; set; } = new();
    }

    public class ReservationService
    {
        private readonly AppDbContext _db;

        public ReservationService(AppDbContext db)
        {
            _db = db;
        }

        public ReservationResult ReserveForOrder(int orderId)
        {
            var result = new ReservationResult();

            var order = _db.Orders
                .Include(o => o.Materials)
                .FirstOrDefault(o => o.Id == orderId);

            if (order == null) return result;

            foreach (var item in order.Materials)
            {
                if (item.IsReserved)
                {
                    result.Reserved.Add($"{item.MaterialName} (уже зарезервирован)");
                    continue;
                }

                var stock = _db.StockItems.FirstOrDefault(s =>
                    s.MaterialName == item.MaterialName &&
                    s.SteelGrade == item.SteelGrade &&
                    s.Unit == item.Unit);

                if (stock == null)
                {
                    result.Shortages.Add($"{item.MaterialName} — не найден на складе");
                    continue;
                }

                double available = stock.Quantity - stock.Reserved;
                if (available < item.Quantity)
                {
                    result.Shortages.Add(
                        $"{item.MaterialName}: нужно {item.Quantity}, доступно {available} {item.Unit}");
                    continue;
                }

                stock.Reserved += item.Quantity;
                item.IsReserved = true;
                result.Reserved.Add($"  • {item.MaterialName} — {item.Quantity} {item.Unit}");
            }

            // Обновляем статус заказа если всё зарезервировано
            if (result.Shortages.Count == 0)
            {
                order.Status = "В производстве";
                result.Success = true;
            }

            _db.SaveChanges();
            return result;
        }

        public void ReleaseForOrder(int orderId)
        {
            var order = _db.Orders
                .Include(o => o.Materials)
                .FirstOrDefault(o => o.Id == orderId);

            if (order == null) return;

            foreach (var item in order.Materials.Where(i => i.IsReserved))
            {
                var stock = _db.StockItems.FirstOrDefault(s =>
                    s.MaterialName == item.MaterialName &&
                    s.SteelGrade == item.SteelGrade &&
                    s.Unit == item.Unit);

                if (stock != null)
                    stock.Reserved = Math.Max(0, stock.Reserved - item.Quantity);

                item.IsReserved = false;
            }

            _db.SaveChanges();
        }
    }
}