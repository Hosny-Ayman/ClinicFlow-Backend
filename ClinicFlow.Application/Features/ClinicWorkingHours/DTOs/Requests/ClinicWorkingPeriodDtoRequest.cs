namespace ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests
{
    public sealed record ClinicWorkingPeriodDtoRequest
    {
        public TimeOnly OpenTime { get; init; }

        public TimeOnly CloseTime { get; init; }

        public byte EndDayOffset { get; init; }
    }
}
