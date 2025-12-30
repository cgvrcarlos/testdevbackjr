using Microsoft.EntityFrameworkCore;
using LoginAccessAPI.Models;

namespace LoginAccessAPI.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<CcLogLogin> LogLogins { get; set; }
        public DbSet<CcUser> Users { get; set; }
        public DbSet<CcRIACat_Area> Areas { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CcLogLogin>(entity =>
            {
              entity.HasKey(e => e.Id);

              entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                entity.HasOne(l => l.User)
                    .WithMany(u => u.LogLogins)
                    .HasForeignKey(l => l.User_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(l => new { l.User_id, l.fecha });
                entity.HasIndex(l => l.TipoMov);
                entity.HasIndex(l => l.fecha);
            });

            modelBuilder.Entity<CcUser>(entity =>
            {
                entity.HasKey(e => e.User_id);

                entity.Property(e => e.User_id)
                    .ValueGeneratedNever();


                entity.HasOne(u => u.Area)
                    .WithMany(a => a.Users)
                    .HasForeignKey(u => u.IDArea)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(u => u.Login).IsUnique();
                entity.HasIndex(u => u.IDArea);
            });

            modelBuilder.Entity<CcRIACat_Area>(entity =>
            {
                entity.HasKey(e => e.IDArea);

                entity.Property(e => e.IDArea)
                    .ValueGeneratedNever();


                entity.HasIndex(a => a.AreaName);
            });

        }
    }
}
