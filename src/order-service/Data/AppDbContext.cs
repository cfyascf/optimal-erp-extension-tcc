using Microsoft.EntityFrameworkCore;
using ProductionOrderService.Entities;

namespace ProductionOrderService.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ProductionOrder> ProductionOrders { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductionOrder>().ToTable("ProductionOrders");
    }
}