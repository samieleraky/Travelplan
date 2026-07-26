using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

public class ViaGooDbContext : DbContext
{
    public ViaGooDbContext(DbContextOptions<ViaGooDbContext> options)
        : base(options)
    {
    }

    public DbSet<Place> Places => Set<Place>();
}