using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Domain.Common
{
    public readonly record struct WeekInterval(long StartTicks, long EndTicks);

    public readonly record struct SchedulePeriodInput(
        DayOfWeek Day,
        TimeOnly StartTime,
        TimeOnly EndTime,
        byte EndDayOffset);

    public readonly record struct DayScheduleInput(
        DayOfWeek Day,
        ScheduleTypeEnum ScheduleType,
        IReadOnlyList<SchedulePeriodInput> Periods);

    public static class WorkingScheduleInterval
    {
        public const long TicksPerDay = TimeSpan.TicksPerDay;
        public const long TicksPerWeek = 7L * TicksPerDay;

        public static bool IsValidPeriod(TimeOnly startTime, TimeOnly endTime, byte endDayOffset)
        {
            if (endDayOffset > 1)
            {
                return false;
            }

            return endDayOffset == 0
                ? endTime > startTime
                : endTime < startTime;
        }

        public static long GetPeriodDurationTicks(TimeOnly startTime, TimeOnly endTime, byte endDayOffset)
        {
            return endDayOffset == 0
                ? endTime.Ticks - startTime.Ticks
                : TicksPerDay + endTime.Ticks - startTime.Ticks;
        }

        public static IReadOnlyList<DayScheduleInput> FromClinicWorkingDays(IEnumerable<ClinicWorkingDay> days)
        {
            return days.Select(d => new DayScheduleInput(
                d.Day,
                d.ScheduleType,
                d.Periods.Select(p => new SchedulePeriodInput(d.Day, p.OpenTime, p.CloseTime, p.EndDayOffset)).ToList()
            )).ToList();
        }

        public static IReadOnlyList<DayScheduleInput> FromDoctorSchedules(IEnumerable<DoctorSchedule> schedules)
        {
            return schedules.Select(s =>
            {
                var type = !s.IsAvailable
                    ? ScheduleTypeEnum.Closed
                    : s.Is24Hours
                        ? ScheduleTypeEnum.Open24Hours
                        : ScheduleTypeEnum.Custom;

                var periods = s.Periods
                    .Select(p => new SchedulePeriodInput(s.DayOfWeek, p.StartTime, p.EndTime, p.EndDayOffset))
                    .ToList();

                return new DayScheduleInput(s.DayOfWeek, type, periods);
            }).ToList();
        }

        public static List<WeekInterval> ToRawIntervals(IEnumerable<DayScheduleInput> days)
        {
            var result = new List<WeekInterval>();

            foreach (var day in days)
            {
                long dayStart = (long)day.Day * TicksPerDay;

                if (day.ScheduleType == ScheduleTypeEnum.Closed)
                {
                    continue;
                }

                if (day.ScheduleType == ScheduleTypeEnum.Open24Hours)
                {
                    result.Add(new WeekInterval(dayStart, dayStart + TicksPerDay));
                    continue;
                }

                foreach (var period in day.Periods)
                {
                    if (!IsValidPeriod(period.StartTime, period.EndTime, period.EndDayOffset))
                    {
                        continue;
                    }

                    long start = dayStart + period.StartTime.Ticks;
                    long duration = GetPeriodDurationTicks(period.StartTime, period.EndTime, period.EndDayOffset);
                    long end = start + duration;

                    if (end <= TicksPerWeek)
                    {
                        result.Add(new WeekInterval(start, end));
                    }
                    else
                    {
                        result.Add(new WeekInterval(start, TicksPerWeek));
                        result.Add(new WeekInterval(0, end - TicksPerWeek));
                    }
                }
            }

            return result;
        }

        public static bool HasOverlap(IEnumerable<DayScheduleInput> days, out DayOfWeek? overlappingDay)
        {
            var raw = ToRawIntervals(days);
            if (raw.Count <= 1)
            {
                overlappingDay = null;
                return false;
            }

            raw.Sort((a, b) =>
            {
                int cmp = a.StartTicks.CompareTo(b.StartTicks);
                return cmp != 0 ? cmp : a.EndTicks.CompareTo(b.EndTicks);
            });

            for (int i = 1; i < raw.Count; i++)
            {
                if (raw[i - 1].EndTicks > raw[i].StartTicks)
                {
                    overlappingDay = (DayOfWeek)(raw[i].StartTicks / TicksPerDay);
                    return true;
                }
            }

            overlappingDay = null;
            return false;
        }

        public static List<WeekInterval> MergeIntervals(IEnumerable<WeekInterval> intervals)
        {
            var sorted = intervals
                .Where(i => i.EndTicks > i.StartTicks)
                .OrderBy(i => i.StartTicks)
                .ThenBy(i => i.EndTicks)
                .ToList();

            var merged = new List<WeekInterval>();
            foreach (var interval in sorted)
            {
                if (merged.Count == 0 || merged[^1].EndTicks < interval.StartTicks)
                {
                    merged.Add(interval);
                }
                else if (interval.EndTicks > merged[^1].EndTicks)
                {
                    merged[^1] = new WeekInterval(merged[^1].StartTicks, interval.EndTicks);
                }
            }

            return merged;
        }

        public static List<WeekInterval> ToMergedIntervals(IEnumerable<DayScheduleInput> days)
        {
            return MergeIntervals(ToRawIntervals(days));
        }

        public static bool AreAllContainedIn(IEnumerable<DayScheduleInput> childDays, IEnumerable<DayScheduleInput> parentDays)
        {
            var parentMerged = ToMergedIntervals(parentDays);
            var childRaw = ToRawIntervals(childDays);

            foreach (var child in childRaw)
            {
                if (!IsSegmentContained(parentMerged, child.StartTicks, child.EndTicks))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool ContainsAppointment(
            IReadOnlyList<WeekInterval> mergedParentIntervals,
            DayOfWeek day,
            TimeOnly startTime,
            long durationTicks)
        {
            if (durationTicks <= 0 || durationTicks > TicksPerDay || mergedParentIntervals.Count == 0)
            {
                return false;
            }

            long start = (long)day * TicksPerDay + startTime.Ticks;
            long end = start + durationTicks;

            if (end <= TicksPerWeek)
            {
                return IsSegmentContained(mergedParentIntervals, start, end);
            }

            return IsSegmentContained(mergedParentIntervals, start, TicksPerWeek)
                && IsSegmentContained(mergedParentIntervals, 0, end - TicksPerWeek);
        }

        public static List<WeekInterval> Intersect(
            IReadOnlyList<WeekInterval> first,
            IReadOnlyList<WeekInterval> second)
        {
            var result = new List<WeekInterval>();
            int i = 0;
            int j = 0;

            while (i < first.Count && j < second.Count)
            {
                long start = Math.Max(first[i].StartTicks, second[j].StartTicks);
                long end = Math.Min(first[i].EndTicks, second[j].EndTicks);

                if (start < end)
                {
                    result.Add(new WeekInterval(start, end));
                }

                if (first[i].EndTicks < second[j].EndTicks)
                {
                    i++;
                }
                else
                {
                    j++;
                }
            }

            return MergeIntervals(result);
        }

        public static List<(TimeOnly StartTime, TimeOnly EndTime)> GetSlotsForDay(
            IReadOnlyList<WeekInterval> clinicMerged,
            IReadOnlyList<WeekInterval> doctorMerged,
            DayOfWeek targetDay,
            int durationMinutes)
        {
            var slots = new List<(TimeOnly StartTime, TimeOnly EndTime)>();
            if (durationMinutes <= 0)
            {
                return slots;
            }

            var effective = Intersect(clinicMerged, doctorMerged);
            if (effective.Count == 0)
            {
                return slots;
            }

            long durTicks = TimeSpan.FromMinutes(durationMinutes).Ticks;
            long targetDayStart = (long)targetDay * TicksPerDay;
            long targetDayEnd = targetDayStart + TicksPerDay;

            // Handle Saturday -> Sunday circular wrap-around so slot stepping aligns to shift start.
            var intervalsForStepping = new List<WeekInterval>(effective);
            if (intervalsForStepping.Count >= 2
                && intervalsForStepping[0].StartTicks == 0
                && intervalsForStepping[^1].EndTicks == TicksPerWeek)
            {
                var first = intervalsForStepping[0];
                var last = intervalsForStepping[^1];

                if (targetDay == DayOfWeek.Sunday)
                {
                    intervalsForStepping[0] = new WeekInterval(last.StartTicks - TicksPerWeek, first.EndTicks);
                }
                else if (targetDay == DayOfWeek.Saturday)
                {
                    intervalsForStepping[^1] = new WeekInterval(last.StartTicks, TicksPerWeek + first.EndTicks);
                }
            }

            foreach (var interval in intervalsForStepping)
            {
                if (interval.EndTicks <= targetDayStart || interval.StartTicks >= targetDayEnd)
                {
                    continue;
                }

                long t = interval.StartTicks;
                if (t < targetDayStart)
                {
                    long steps = (targetDayStart - t) / durTicks;
                    t += steps * durTicks;
                }

                while (t + durTicks <= interval.EndTicks)
                {
                    if (t >= targetDayStart && t < targetDayEnd)
                    {
                        var startTime = TimeOnly.FromTimeSpan(TimeSpan.FromTicks(t - targetDayStart));
                        var endTime = TimeOnly.FromTimeSpan(TimeSpan.FromTicks((t + durTicks) % TicksPerDay));
                        slots.Add((startTime, endTime));
                    }

                    t += durTicks;
                }
            }

            return slots;
        }

        private static bool IsSegmentContained(IReadOnlyList<WeekInterval> mergedParentIntervals, long start, long end)
        {
            foreach (var parent in mergedParentIntervals)
            {
                if (parent.StartTicks <= start && end <= parent.EndTicks)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
