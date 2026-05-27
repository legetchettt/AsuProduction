using System;

namespace AsuProduction.Models
{
    public class ProductionTask
    {
        public int Id { get; set; }
        public int OrderId { get; set; }

        public string OperationName { get; set; } = "";
        public string WorkCenter { get; set; } = "";
        public double NormHours { get; set; } = 0;
        public DateTime PlannedStart { get; set; }
        public DateTime PlannedEnd { get; set; }
        public DateTime? ActualStart { get; set; }
        public DateTime? ActualEnd { get; set; }
        public string Status { get; set; } = "Ожидает";
        public string AssignedWorker { get; set; } = "";

        public Order? Order { get; set; }
    }
}