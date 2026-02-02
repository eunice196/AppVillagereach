using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using App.Models;

public class ApplicationDbContext : DbContext
{
    public DbSet<Region> Regions { get; set; }
    public DbSet<District> Districts { get; set; }
    public object StocksBruts { get; internal set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
}