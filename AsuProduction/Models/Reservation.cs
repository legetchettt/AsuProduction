namespace AsuProduction.Models
{
    public class Reservation
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string MaterialName { get; set; } = "";
        public string SteelGrade { get; set; } = "";
        public double Quantity { get; set; }
        public string Unit { get; set; } = "кг";
        public string Status { get; set; } = "Зарезервировано";

        public Order? Order { get; set; }
    }
}