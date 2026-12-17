using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using FluentValidation;

namespace ClinicFlow.Application.Features.ClinicWorkingHours.ClinicWorkingHoursValidators
{
    public class CreateClinicWorkingHourDtoRequestValidation : AbstractValidator<CreateClinicWorkingHourDtoRequest>
    {
        public CreateClinicWorkingHourDtoRequestValidation()
        {
            RuleFor(x => x.AppointmentDurationInMinutes)
                .InclusiveBetween(5, 240)
                .WithMessage("AppointmentDurationInMinutes must be between 5 and 240 minutes.");

            RuleFor(x => x.Days)
                .NotEmpty()
                .WithMessage("At least one working day must be provided.")
                .Must(ClinicWorkingHoursValidationHelper.HaveUniqueDays)
                .WithMessage("Duplicate days are not allowed.")
                .Must(ClinicWorkingHoursValidationHelper.HaveNoOverlaps)
                .WithMessage("Working periods cannot overlap within a day or across consecutive days.");

            RuleFor(x => x)
                .Must(req => ClinicWorkingHoursValidationHelper.AllPeriodsMeetDuration(req.Days, req.AppointmentDurationInMinutes))
                .WithMessage("Each working period must be at least as long as the appointment duration.");

            RuleForEach(x => x.Days)
                .SetValidator(new ClinicWorkingDayDtoRequestValidator());
        }
    }
}
