using ClinicFlow.Application.Features.DoctorSchedules.DTOs.Requests;
using ClinicFlow.Domain.Common;
using FluentValidation;

namespace ClinicFlow.Application.Features.DoctorSchedules.DoctorScheduleValidators
{
    public class DoctorSchedulePeriodDtoValidator : AbstractValidator<DoctorSchedulePeriodDto>
    {
        public DoctorSchedulePeriodDtoValidator()
        {
            RuleFor(x => x.EndDayOffset)
                .InclusiveBetween((byte)0, (byte)1)
                .WithMessage("EndDayOffset must be 0 (same day) or 1 (next day).");

            RuleFor(x => x)
                .Must(p => WorkingScheduleInterval.IsValidPeriod(p.StartTime, p.EndTime, p.EndDayOffset))
                .WithMessage(p => p.StartTime == p.EndTime
                    ? "StartTime and EndTime cannot be identical; enable 24-hour mode instead."
                    : p.EndDayOffset == 0
                        ? "EndTime must be greater than StartTime."
                        : "EndTime must be before StartTime for next-day overnight schedules.");
        }
    }

    public class UpdateAndGetDoctorScheduleDtoRequestValidator : AbstractValidator<UpdateAndGetDoctorScheduleDtoRequest>
    {
        public UpdateAndGetDoctorScheduleDtoRequestValidator()
        {
            RuleFor(x => x.DayOfWeek)
                .IsInEnum()
                .WithMessage("DayOfWeek must be a valid day.");

            RuleFor(x => x.Id)
                .NotNull()
                .When(x => x.Id.HasValue);

            RuleFor(x => x.Periods)
                .NotNull()
                .WithMessage("Periods list cannot be null.");

            RuleFor(x => x.Is24Hours)
                .Equal(false)
                .When(x => !x.IsAvailable)
                .WithMessage("Is24Hours cannot be enabled when the doctor is unavailable.");

            RuleFor(x => x.Periods)
                .Empty()
                .When(x => !x.IsAvailable || x.Is24Hours)
                .WithMessage("Periods must be empty when the doctor is unavailable or working 24 hours.");

            RuleFor(x => x.Periods)
                .NotEmpty()
                .When(x => x.IsAvailable && !x.Is24Hours)
                .WithMessage("At least one working period is required when the doctor is available.");

            RuleForEach(x => x.Periods)
                .SetValidator(new DoctorSchedulePeriodDtoValidator());
        }
    }
}
