using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicFlow.Infrastructure.Data.Config
{
    public class DoctorScheduleConfiguration : IEntityTypeConfiguration<DoctorSchedule>
    {
        public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
        {
            builder.ToTable("DoctorSchedules");

            builder.HasKey(ds => ds.Id);

            builder.Property(ds => ds.DayOfWeek)
                .IsRequired();

            builder.Property(ds => ds.IsAvailable)
                .HasDefaultValue(false);

            builder.Property(ds => ds.Is24Hours)
                .HasDefaultValue(false);

            builder.HasIndex(ds => ds.DoctorId);

            builder.HasIndex(ds => ds.DayOfWeek);

            builder.HasIndex(ds => new
            {
                ds.DoctorId,
                ds.DayOfWeek
            }).IsUnique();

            builder.HasOne(ds => ds.Doctor)
                .WithMany(d => d.DoctorSchedules)
                .HasForeignKey(ds => ds.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
