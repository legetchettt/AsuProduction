using System;
using System.Collections.Generic;

namespace AsuProduction.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string Number { get; set; } = "";
        public string Customer { get; set; } = "";
        public string EquipmentType { get; set; } = "";
        public string MachineModel { get; set; } = "";
        public string Status { get; set; } = "Новый";
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime DeliveryDate { get; set; } = DateTime.Now.AddDays(30);
        public string Notes { get; set; } = "";

        public List<BillOfMaterial> Materials { get; set; } = new();
        public List<ProductionTask> Tasks { get; set; } = new();
    }
}