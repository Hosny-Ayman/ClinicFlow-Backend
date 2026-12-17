namespace ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests
{
    public sealed record UpdateClinicWorkingHoursAndDaysDtoRequest
    {
        public int AppointmentDurationInMinutes { get; init; }

        public List<ClinicWorkingDayDtoRequest> Days { get; init; } = new();
    }
}
