using ClinicFlow.Application.Features.DoctorSchedules.DTOs.Requests;
using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Enums;
using FluentValidation;

namespace ClinicFlow.Application.Features.DoctorSchedules.DoctorScheduleValidators
{
    public class UpdateDoctorScheduleListValidator : AbstractValidator<List<UpdateAndGetDoctorScheduleDtoRequest>>
    {
        public UpdateDoctorScheduleListValidator()
        {
            RuleFor(x => x)
                .NotEmpty()
                .WithMessage("At least one schedule day must be provided.")
                .Must(list => list != null && list.Select(d => d.DayOfWeek).Distinct().Count() == list.Count)
                .WithMessage("Duplicate DayOfWeek entries are not allowed.")
                .Must(HaveNoOverlaps)
                .WithMessage("Doctor working periods cannot overlap within a day or across consecutive days.");

            RuleForEach(x => x)
                .SetValidator(new UpdateAndGetDoctorScheduleDtoRequestValidator());
        }

        private static bool HaveNoOverlaps(List<UpdateAndGetDoctorScheduleDtoRequest>? list)
        {
            if (list == null) return false;

            var inputs = list.Select(d =>
            {
                var type = !d.IsAvailable
                    ? ScheduleTypeEnum.Closed
                    : d.Is24Hours
                        ? ScheduleTypeEnum.Open24Hours
                        : ScheduleTypeEnum.Custom;

                var periods = d.Periods
                    .Select(p => new SchedulePeriodInput(d.DayOfWeek, p.StartTime, p.EndTime, p.EndDayOffset))
                    .ToList();

                return new DayScheduleInput(d.DayOfWeek, type, periods);
            });

            return !WorkingScheduleInterval.HasOverlap(inputs, out _);
        }
    }
}
