using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicFlow.Infrastructure.Data.Config
{
    public class DoctorSchedulePeriodConfiguration : IEntityTypeConfiguration<DoctorSchedulePeriod>
    {
        public void Configure(EntityTypeBuilder<DoctorSchedulePeriod> builder)
        {
            builder.ToTable("DoctorSchedulePeriods", t =>
            {
                t.HasCheckConstraint("CK_DoctorSchedulePeriods_EndDayOffset", "[EndDayOffset] IN (0, 1)");
            });

            builder.HasKey(dsp => dsp.Id);

            builder.Property(dsp => dsp.StartTime)
                .IsRequired();

            builder.Property(dsp => dsp.EndTime)
                .IsRequired();

            builder.Property(dsp => dsp.EndDayOffset)
                .IsRequired();

            builder.HasIndex(dsp => dsp.DoctorScheduleId);

            builder.HasOne(dsp => dsp.DoctorSchedule)
                .WithMany(ds => ds.Periods)
                .HasForeignKey(dsp => dsp.DoctorScheduleId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
