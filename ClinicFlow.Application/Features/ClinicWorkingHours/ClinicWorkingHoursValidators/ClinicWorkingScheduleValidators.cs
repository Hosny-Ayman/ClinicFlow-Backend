using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Enums;
using FluentValidation;

namespace ClinicFlow.Application.Features.ClinicWorkingHours.ClinicWorkingHoursValidators
{
    public class ClinicWorkingPeriodDtoRequestValidator : AbstractValidator<ClinicWorkingPeriodDtoRequest>
    {
        public ClinicWorkingPeriodDtoRequestValidator()
        {
            RuleFor(x => x.EndDayOffset)
                .InclusiveBetween((byte)0, (byte)1)
                .WithMessage("EndDayOffset must be 0 (same day) or 1 (next day).");

            RuleFor(x => x)
                .Must(p => WorkingScheduleInterval.IsValidPeriod(p.OpenTime, p.CloseTime, p.EndDayOffset))
                .WithMessage(p => p.OpenTime == p.CloseTime
                    ? "OpenTime and CloseTime cannot be identical; enable 24-hour mode instead."
                    : p.EndDayOffset == 0
                        ? "CloseTime must be after OpenTime for same-day schedules."
                        : "CloseTime must be before OpenTime for next-day overnight schedules.");
        }
    }

    public class ClinicWorkingDayDtoRequestValidator : AbstractValidator<ClinicWorkingDayDtoRequest>
    {
        public ClinicWorkingDayDtoRequestValidator()
        {
            RuleFor(x => x.Day)
                .IsInEnum()
                .WithMessage("Day must be a valid day of week.");

            RuleFor(x => x.ScheduleType)
                .IsInEnum()
                .WithMessage("ScheduleType must be Closed, Open24Hours, or Custom.");

            RuleFor(x => x.Periods)
                .NotNull()
                .WithMessage("Periods list cannot be null.");

            RuleFor(x => x.Periods)
                .Empty()
                .When(x => x.ScheduleType != ScheduleTypeEnum.Custom)
                .WithMessage("Periods must be empty when the day is Closed or Open 24 Hours.");

            RuleFor(x => x.Periods)
                .NotEmpty()
                .When(x => x.ScheduleType == ScheduleTypeEnum.Custom)
                .WithMessage("At least one working period is required when ScheduleType is Custom.");

            RuleForEach(x => x.Periods)
                .SetValidator(new ClinicWorkingPeriodDtoRequestValidator());
        }
    }

    public static class ClinicWorkingHoursValidationHelper
    {
        public static bool HaveUniqueDays(List<ClinicWorkingDayDtoRequest>? days)
        {
            if (days == null) return false;
            return days.Select(d => d.Day).Distinct().Count() == days.Count;
        }

        public static bool AllPeriodsMeetDuration(List<ClinicWorkingDayDtoRequest>? days, int durationMinutes)
        {
            if (days == null || durationMinutes <= 0) return false;
            long minTicks = TimeSpan.FromMinutes(durationMinutes).Ticks;

            foreach (var day in days.Where(d => d.ScheduleType == ScheduleTypeEnum.Custom))
            {
                foreach (var p in day.Periods)
                {
                    if (!WorkingScheduleInterval.IsValidPeriod(p.OpenTime, p.CloseTime, p.EndDayOffset))
                    {
                        continue; // Caught by period validator
                    }

                    if (WorkingScheduleInterval.GetPeriodDurationTicks(p.OpenTime, p.CloseTime, p.EndDayOffset) < minTicks)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public static bool HaveNoOverlaps(List<ClinicWorkingDayDtoRequest>? days)
        {
            if (days == null) return false;

            var inputs = days.Select(d => new DayScheduleInput(
                d.Day,
                d.ScheduleType,
                d.Periods.Select(p => new SchedulePeriodInput(d.Day, p.OpenTime, p.CloseTime, p.EndDayOffset)).ToList()
            ));

            return !WorkingScheduleInterval.HasOverlap(inputs, out _);
        }
    }
}
