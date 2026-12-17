namespace ClinicFlow.Domain.Entities
{
    public class DoctorSchedulePeriod
    {
        public int Id { get; set; }

        public int DoctorScheduleId { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public byte EndDayOffset { get; set; }

        public DoctorSchedule DoctorSchedule { get; set; } = null!;
    }
}
