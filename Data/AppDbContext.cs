using App.Models;
using Microsoft.EntityFrameworkCore;

namespace App.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        { }

        // Tous les DbSet
        public DbSet<StockBrut> StockBruts { get; set; }
        public DbSet<Distribution> Distributions { get; set; }
        
        public DbSet<DistributionRegionale> SuiviRedistributions { get; set; }

        public DbSet<DistributionRegionale> DistributionRegionales { get; set; }

        
       // public DbSet<user> Users { get; set; }
        public DbSet<Users> Users { get; set; }



        // OnModelCreating unique
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Table StockBrut
            modelBuilder.Entity<StockBrut>().ToTable("StockBrut");

            // Table Distribution
            modelBuilder.Entity<Distribution>().ToTable("distribution");
            modelBuilder.Entity<Distribution>().HasKey(d => d.DistributionID);
            

          
           

            // Distribution régionale
        }
    }
}
