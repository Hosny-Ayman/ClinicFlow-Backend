using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Responses
{
    public sealed record ClinicWorkingPeriodDtoResponse
    {
        public int Id { get; init; }

        public TimeOnly OpenTime { get; init; }

        public TimeOnly CloseTime { get; init; }

        public byte EndDayOffset { get; init; }
    }

    public sealed record ClinicWorkingDayDtoResponse
    {
        public int Id { get; init; }

        public DayOfWeek Day { get; init; }

        public ScheduleTypeEnum ScheduleType { get; init; }

        public List<ClinicWorkingPeriodDtoResponse> Periods { get; init; } = new();
    }

    public sealed record GetAllWorkingHoursAndDaysDtoResponse
    {
        public int AppointmentDurationInMinutes { get; init; }

        public List<ClinicWorkingDayDtoResponse> Days { get; init; } = new();
    }
}
