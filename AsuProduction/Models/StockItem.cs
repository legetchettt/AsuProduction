using System;

namespace AsuProduction.Models
{
    public class StockItem
    {
        public int Id { get; set; }
        public string MaterialName { get; set; } = "";
        public string SteelGrade { get; set; } = "";
        public string Unit { get; set; } = "кг";
        public double Quantity { get; set; }
        public double Reserved { get; set; }
        public double MinQuantity { get; set; } = 10; // порог «мало»
        public DateTime LastUpdate { get; set; } = DateTime.Now;
        public string? Notes { get; set; }
    }
}