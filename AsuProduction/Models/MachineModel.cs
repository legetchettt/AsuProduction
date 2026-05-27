namespace AsuProduction.Models
{
    public class MachineModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Brand { get; set; } = "";
        public double LoadCapacity { get; set; }
    }

    public class EquipmentTypeRef
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string DefaultWorkCenter { get; set; } = "";
    }

    public class MaterialRef
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string SteelGrade { get; set; } = "";
        public string Unit { get; set; } = "кг";
    }
}