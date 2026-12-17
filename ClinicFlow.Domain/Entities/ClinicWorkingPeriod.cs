namespace ClinicFlow.Domain.Entities
{
    public class ClinicWorkingPeriod
    {
        public int Id { get; set; }

        public int ClinicWorkingDayId { get; set; }

        public TimeOnly OpenTime { get; set; }

        public TimeOnly CloseTime { get; set; }

        public byte EndDayOffset { get; set; }

        public ClinicWorkingDay ClinicWorkingDay { get; set; } = null!;
    }
}
