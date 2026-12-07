using FactChecker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FactChecker.Api.Data;

public sealed class FactCheckerDbContext(DbContextOptions<FactCheckerDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();

    public DbSet<EvidenceSource> EvidenceSources => Set<EvidenceSource>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claim>(entity =>
        {
            entity.HasKey(claim => claim.Id);
            entity.Property(claim => claim.Id).ValueGeneratedOnAdd();
            entity.Property(claim => claim.Title).HasMaxLength(200).IsRequired();
            entity.Property(claim => claim.Description).HasMaxLength(5000).IsRequired();
            entity.Property(claim => claim.Status).HasMaxLength(50).IsRequired();
            entity.Property(claim => claim.SubmittedAt).IsRequired();
            entity.HasMany(claim => claim.EvidenceSources)
                .WithOne()
                .HasForeignKey(source => source.ClaimId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EvidenceSource>(entity =>
        {
            entity.HasKey(source => source.Id);
            entity.Property(source => source.Id).ValueGeneratedOnAdd();
            entity.Property(source => source.Title).HasMaxLength(200).IsRequired();
            entity.Property(source => source.Publisher).HasMaxLength(200).IsRequired();
            entity.Property(source => source.Url).HasMaxLength(2048).IsRequired();
            entity.Property(source => source.Excerpt).HasMaxLength(5000).IsRequired();
            entity.Property(source => source.Position).HasMaxLength(100).IsRequired();
        });
    }
}