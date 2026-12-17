using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests
{
    public sealed record ClinicWorkingDayDtoRequest
    {
        public DayOfWeek Day { get; init; }

        public ScheduleTypeEnum ScheduleType { get; init; }

        public List<ClinicWorkingPeriodDtoRequest> Periods { get; init; } = new();
    }
}
