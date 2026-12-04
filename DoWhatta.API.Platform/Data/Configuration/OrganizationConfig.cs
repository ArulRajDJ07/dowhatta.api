using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Data.Configuration
{
    public class OrganizationConfig : IEntityTypeConfiguration<Organization>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<Organization> builder)
        {
            builder.ToTable("Organization");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name);
            builder.Property(x => x.LegalName).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.Domain).HasMaxLength(LengthConstants.StandardTextLength); 
            builder.Property(x => x.About);
            builder.Property(x => x.OrgainizationCode).HasMaxLength(LengthConstants.CodeLength);
            builder.Property(x => x.OrgainizationType);
            builder.Property(x => x.OrgainizationSubcriptionPlanID);
            builder.Property(x => x.TimeZone);
            builder.Property(x => x.MigrationPhase).HasMaxLength(LengthConstants.StandardTextLength);
            builder.Property(x => x.EffectiveStartDate);
            builder.Property(x => x.Status);
            builder.Property(x => x.CreatedAt);
            builder.Property(x => x.ModifiedAt);
            builder.Property(x => x.ModifiedBy);
        }
    }
}
