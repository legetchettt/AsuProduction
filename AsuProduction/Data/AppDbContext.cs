using AsuProduction.Models;
using Microsoft.EntityFrameworkCore;

namespace AsuProduction.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Order> Orders { get; set; }
        public DbSet<BillOfMaterial> BillOfMaterials { get; set; }
        public DbSet<ProductionTask> ProductionTasks { get; set; }
        public DbSet<MachineModel> MachineModels { get; set; }
        public DbSet<EquipmentTypeRef> EquipmentTypes { get; set; }
        public DbSet<MaterialRef> MaterialRefs { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<QualityCheck> QualityChecks { get; set; }
        public DbSet<StockItem> StockItems { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder options)
        {
            options.UseNpgsql(
               "Host=localhost;" +
               "Port=5432;" +
               "Database=asu_production;" +
               "Username=postgres;" +
               "Password=qwert112");  
        }

    }
}