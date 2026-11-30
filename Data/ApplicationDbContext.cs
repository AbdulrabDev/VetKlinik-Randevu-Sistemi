using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerHizmet> VeterinerHizmetleri => Set<VeterinerHizmet>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Birleşik anahtar (çoka çok ilişki)
        b.Entity<VeterinerHizmet>().HasKey(x => new { x.VeterinerId, x.HizmetId });

        // Randevusu olan klinik / hizmet / veteriner yanlışlıkla silinmesin
        b.Entity<Hizmet>().HasOne(h => h.Klinik).WithMany(k => k.Hizmetler)
            .HasForeignKey(h => h.KlinikId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Veteriner>().HasOne(v => v.Klinik).WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany()
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(18, 2);
        b.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(18, 2);
    }
}
