using Microsoft.EntityFrameworkCore;

namespace Uklon.Delivery.Interview.Data;

public sealed class DriverDbContext(DbContextOptions<DriverDbContext> options) : DbContext(options)
{
    public DbSet<DriverEntity> Drivers => Set<DriverEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DriverEntity>(driver =>
        {
            driver.HasKey(entity => entity.Id);
            driver.Property(entity => entity.Id).ValueGeneratedNever();
            driver.Property(entity => entity.ActiveOrdersCount).IsRequired();
        });
    }
}
