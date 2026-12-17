namespace ClinicFlow.Application.Features.DoctorSchedules.DTOs.Requests
{
    public class DoctorSchedulePeriodDto
    {
        public int Id { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public byte EndDayOffset { get; set; }
    }

    public class UpdateAndGetDoctorScheduleDtoRequest
    {
        public int? Id { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public bool IsAvailable { get; set; }

        public bool Is24Hours { get; set; }

        public List<DoctorSchedulePeriodDto> Periods { get; set; } = new();
    }
}
