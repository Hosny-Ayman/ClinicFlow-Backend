using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicFlow.Infrastructure.Data.Config
{
    public class ClinicWorkingPeriodConfiguration : IEntityTypeConfiguration<ClinicWorkingPeriod>
    {
        public void Configure(EntityTypeBuilder<ClinicWorkingPeriod> builder)
        {
            builder.ToTable("ClinicWorkingPeriods", t =>
            {
                t.HasCheckConstraint("CK_ClinicWorkingPeriods_EndDayOffset", "[EndDayOffset] IN (0, 1)");
            });

            builder.HasKey(cwp => cwp.Id);

            builder.Property(cwp => cwp.OpenTime)
                .IsRequired();

            builder.Property(cwp => cwp.CloseTime)
                .IsRequired();

            builder.Property(cwp => cwp.EndDayOffset)
                .IsRequired();

            builder.HasIndex(cwp => cwp.ClinicWorkingDayId);

            builder.HasOne(cwp => cwp.ClinicWorkingDay)
                .WithMany(cwd => cwd.Periods)
                .HasForeignKey(cwp => cwp.ClinicWorkingDayId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
