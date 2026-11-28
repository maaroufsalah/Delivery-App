using Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Delivery.Infrastructure.Persistence.Configurations;

internal sealed class PartnerConfiguration : IEntityTypeConfiguration<Partner>
{
    public void Configure(EntityTypeBuilder<Partner> builder)
    {
        builder.ToTable("partners");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id").IsRequired().ValueGeneratedNever();
        builder.Property(e => e.Slug).HasColumnName("slug").HasMaxLength(50).IsRequired();
        builder.Property(e => e.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
        builder.Property(e => e.LegacySlugs).HasColumnName("legacySlugs").IsRequired();
        builder.Property(e => e.TokenHash).HasColumnName("tokenHash").HasMaxLength(64);
        builder.Property(e => e.TokenPrefix).HasColumnName("tokenPrefix").HasMaxLength(8);
        builder.Property(e => e.PreviousTokenHash).HasColumnName("previousTokenHash").HasMaxLength(64);
        builder.Property(e => e.IsActive).HasColumnName("isActive").IsRequired();
        builder.Property(e => e.UserId).HasColumnName("userId").IsRequired();
        builder.Property(e => e.LastCallAt).HasColumnName("lastCallAt").HasColumnType("timestamptz(3)");
        builder.Property(e => e.CreatedAt).HasColumnName("createdAt").HasColumnType("timestamptz(3)").IsRequired().HasAnnotation(PersistenceAnnotations.DefaultNow, true);
        builder.Property(e => e.UpdatedAt).HasColumnName("updatedAt").HasColumnType("timestamptz(3)").IsRequired().HasAnnotation(PersistenceAnnotations.UpdatedAt, true);
        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.TokenHash).IsUnique();
        builder.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict).IsRequired();
    }
}

internal sealed class PartnerCallConfiguration : IEntityTypeConfiguration<PartnerCall>
{
    public void Configure(EntityTypeBuilder<PartnerCall> builder)
    {
        builder.ToTable("partner_calls");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id").IsRequired().ValueGeneratedNever();
        builder.Property(e => e.PartnerId).HasColumnName("partnerId");
        builder.Property(e => e.Route).HasColumnName("route").HasMaxLength(120).IsRequired();
        builder.Property(e => e.Ip).HasColumnName("ip").HasMaxLength(64);
        builder.Property(e => e.ParcelCode).HasColumnName("parcelCode").HasMaxLength(80);
        builder.Property(e => e.ParcelId).HasColumnName("parcelId");
        builder.Property(e => e.State).HasColumnName("state").HasMaxLength(120);
        builder.Property(e => e.Normalized).HasColumnName("normalized").HasMaxLength(120);
        builder.Property(e => e.LegacyStatusId).HasColumnName("legacyStatusId");
        builder.Property(e => e.FromStatusId).HasColumnName("fromStatusId");
        builder.Property(e => e.ToStatusId).HasColumnName("toStatusId");
        builder.Property(e => e.Accepted).HasColumnName("accepted").IsRequired();
        builder.Property(e => e.Outcome).HasColumnName("outcome").HasMaxLength(40).IsRequired();
        builder.Property(e => e.Reason).HasColumnName("reason").HasMaxLength(255);
        builder.Property(e => e.HttpStatus).HasColumnName("httpStatus").IsRequired();
        builder.Property(e => e.Comment).HasColumnName("comment").HasMaxLength(255);
        builder.Property(e => e.DurationMs).HasColumnName("durationMs").IsRequired();
        builder.Property(e => e.At).HasColumnName("at").HasColumnType("timestamptz(3)").IsRequired().HasAnnotation(PersistenceAnnotations.DefaultNow, true);
        builder.HasIndex(e => e.At);
        builder.HasIndex(e => new { e.PartnerId, e.At });
        builder.HasIndex(e => new { e.Ip, e.At });
        builder.HasIndex(e => e.ParcelCode);
        builder.HasOne(e => e.Partner).WithMany().HasForeignKey(e => e.PartnerId).OnDelete(DeleteBehavior.SetNull);
    }
}
