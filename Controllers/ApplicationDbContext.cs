using Microsoft.EntityFrameworkCore;
using App.Models;

namespace App.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

       
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Ici vous pouvez garder vos configurations de clés si nécessaire
            modelBuilder.Entity<Region>().HasKey(r => r.Id);
            modelBuilder.Entity<District>().HasKey(d => d.Id);
        }
    }
}
