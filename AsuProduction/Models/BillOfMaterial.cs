namespace AsuProduction.Models
{
    public class BillOfMaterial
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string MaterialName { get; set; } = "";
        public string SteelGrade { get; set; } = "";
        public double Quantity { get; set; }
        public string Unit { get; set; } = "кг";
        public bool IsReserved { get; set; } = false;

        public Order? Order { get; set; }
    }
}