using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicFlow.Infrastructure.Data.Config
{
    public class ClinicWorkingDayConfiguration : IEntityTypeConfiguration<ClinicWorkingDay>
    {
        public void Configure(EntityTypeBuilder<ClinicWorkingDay> builder)
        {
            builder.ToTable("ClinicWorkingDays");

            builder.HasKey(cwd => cwd.Id);

            builder.Property(cwd => cwd.Day)
                .IsRequired();

            builder.Property(cwd => cwd.ScheduleType)
                .IsRequired();

            builder.HasIndex(cwd => cwd.ClinicId);

            builder.HasIndex(cwd => new { cwd.ClinicId, cwd.Day })
                .IsUnique();

            builder.HasOne(cwd => cwd.Clinic)
                .WithMany(c => c.ClinicWorkingDays)
                .HasForeignKey(cwd => cwd.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
