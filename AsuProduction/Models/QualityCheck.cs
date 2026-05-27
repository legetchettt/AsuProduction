using System;

namespace AsuProduction.Models
{
    public class QualityCheck
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public string CheckPoint { get; set; } = "";
        public string Result { get; set; } = "⏳ Ожидает";
        public string Inspector { get; set; } = "";
        public string Comment { get; set; } = "";
        public DateTime CheckDate { get; set; } = DateTime.Now;
    }
}