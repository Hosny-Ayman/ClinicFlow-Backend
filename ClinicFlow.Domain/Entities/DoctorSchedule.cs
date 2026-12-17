namespace ClinicFlow.Domain.Entities
{
    public class DoctorSchedule
    {
        public int Id { get; set; }

        public int DoctorId { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public bool IsAvailable { get; set; } = false;

        public bool Is24Hours { get; set; } = false;

        public Doctor Doctor { get; set; } = null!;

        public ICollection<DoctorSchedulePeriod> Periods { get; set; } = new List<DoctorSchedulePeriod>();
    }
}
