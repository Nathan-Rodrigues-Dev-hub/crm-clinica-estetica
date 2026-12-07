using Crm.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crm.Infrastructure.Persistence.Configurations;

public class ClinicaConfig : IEntityTypeConfiguration<Clinica>
{
    public void Configure(EntityTypeBuilder<Clinica> b)
    {
        b.Property(x => x.CodigoPublico).HasMaxLength(40);
        b.HasIndex(x => x.CodigoPublico).IsUnique();
    }
}
