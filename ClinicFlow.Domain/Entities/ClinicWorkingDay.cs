using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Domain.Entities
{
    public class ClinicWorkingDay
    {
        public int Id { get; set; }

        public int ClinicId { get; set; }

        public DayOfWeek Day { get; set; }

        public ScheduleTypeEnum ScheduleType { get; set; } = ScheduleTypeEnum.Closed;

        public Clinic Clinic { get; set; } = null!;

        public ICollection<ClinicWorkingPeriod> Periods { get; set; } = new List<ClinicWorkingPeriod>();
    }
}
