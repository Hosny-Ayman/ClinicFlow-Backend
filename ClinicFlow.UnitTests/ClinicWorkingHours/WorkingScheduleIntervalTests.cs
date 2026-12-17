using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.UnitTests.ClinicWorkingHours
{
    public class WorkingScheduleIntervalTests
    {
        #region PERIOD VALIDITY TESTS

        [Theory]
        [InlineData(9, 0, 17, 0, 0, true)]   // Same-day
        [InlineData(12, 0, 0, 0, 1, true)]   // Midnight closing
        [InlineData(22, 0, 2, 0, 1, true)]   // Overnight
        [InlineData(9, 0, 9, 0, 0, false)]   // Identical times same-day
        [InlineData(0, 0, 0, 0, 1, false)]   // Identical times next-day (must use Open24Hours)
        [InlineData(17, 0, 9, 0, 0, false)]  // End before start on same-day
        [InlineData(9, 0, 17, 0, 1, false)]  // > 24h overnight
        [InlineData(9, 0, 17, 0, 2, false)]  // Invalid EndDayOffset
        public void IsValidPeriod_ShouldValidateTimeRangeAndOffset(
            int startHour, int startMinute,
            int endHour, int endMinute,
            byte offset,
            bool expected)
        {
            var start = new TimeOnly(startHour, startMinute);
            var end = new TimeOnly(endHour, endMinute);

            var actual = WorkingScheduleInterval.IsValidPeriod(start, end, offset);

            Assert.Equal(expected, actual);
        }

        #endregion

        #region OVERLAP DETECTION TESTS

        [Fact]
        public void HasOverlap_WhenSameDayPeriodsTouchAtBoundary_ShouldReturnFalse()
        {
            var days = new[]
            {
                new DayScheduleInput(DayOfWeek.Sunday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Sunday, new TimeOnly(9, 0), new TimeOnly(12, 0), 0),
                    new SchedulePeriodInput(DayOfWeek.Sunday, new TimeOnly(12, 0), new TimeOnly(17, 0), 0)
                })
            };

            var hasOverlap = WorkingScheduleInterval.HasOverlap(days, out _);

            Assert.False(hasOverlap);
        }

        [Fact]
        public void HasOverlap_WhenSameDayPeriodsOverlap_ShouldReturnTrue()
        {
            var days = new[]
            {
                new DayScheduleInput(DayOfWeek.Sunday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Sunday, new TimeOnly(9, 0), new TimeOnly(13, 0), 0),
                    new SchedulePeriodInput(DayOfWeek.Sunday, new TimeOnly(12, 0), new TimeOnly(17, 0), 0)
                })
            };

            var hasOverlap = WorkingScheduleInterval.HasOverlap(days, out _);

            Assert.True(hasOverlap);
        }

        [Fact]
        public void HasOverlap_WhenOvernightShiftOverlapsNextDayMorning_ShouldReturnTrue()
        {
            var days = new[]
            {
                new DayScheduleInput(DayOfWeek.Monday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Monday, new TimeOnly(22, 0), new TimeOnly(2, 0), 1)
                }),
                new DayScheduleInput(DayOfWeek.Tuesday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Tuesday, new TimeOnly(1, 0), new TimeOnly(5, 0), 0)
                })
            };

            var hasOverlap = WorkingScheduleInterval.HasOverlap(days, out _);

            Assert.True(hasOverlap);
        }

        [Fact]
        public void HasOverlap_WhenSaturdayOvernightWrapsIntoSundayShift_ShouldReturnTrue()
        {
            var days = new[]
            {
                new DayScheduleInput(DayOfWeek.Saturday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Saturday, new TimeOnly(22, 0), new TimeOnly(2, 0), 1)
                }),
                new DayScheduleInput(DayOfWeek.Sunday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Sunday, new TimeOnly(1, 30), new TimeOnly(8, 0), 0)
                })
            };

            var hasOverlap = WorkingScheduleInterval.HasOverlap(days, out _);

            Assert.True(hasOverlap);
        }

        [Fact]
        public void HasOverlap_WhenMidnightCloseTouchesNextDayOpen24Hours_ShouldReturnFalse()
        {
            var days = new[]
            {
                new DayScheduleInput(DayOfWeek.Sunday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Sunday, new TimeOnly(12, 0), new TimeOnly(0, 0), 1)
                }),
                new DayScheduleInput(DayOfWeek.Monday, ScheduleTypeEnum.Open24Hours, Array.Empty<SchedulePeriodInput>())
            };

            var hasOverlap = WorkingScheduleInterval.HasOverlap(days, out _);

            Assert.False(hasOverlap);
        }

        [Fact]
        public void HasOverlap_WhenOvernightShiftOverlapsNextDayOpen24Hours_ShouldReturnTrue()
        {
            var days = new[]
            {
                new DayScheduleInput(DayOfWeek.Sunday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Sunday, new TimeOnly(22, 0), new TimeOnly(2, 0), 1)
                }),
                new DayScheduleInput(DayOfWeek.Monday, ScheduleTypeEnum.Open24Hours, Array.Empty<SchedulePeriodInput>())
            };

            var hasOverlap = WorkingScheduleInterval.HasOverlap(days, out _);

            Assert.True(hasOverlap);
        }

        #endregion

        #region CONTAINMENT & APPOINTMENT TESTS

        [Fact]
        public void ContainsAppointment_WhenOvernightAppointmentSpillsIntoNextDay_ShouldReturnTrue()
        {
            var clinicDays = new[]
            {
                new DayScheduleInput(DayOfWeek.Monday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Monday, new TimeOnly(22, 0), new TimeOnly(2, 0), 1)
                })
            };
            var merged = WorkingScheduleInterval.ToMergedIntervals(clinicDays);

            var result = WorkingScheduleInterval.ContainsAppointment(
                merged,
                DayOfWeek.Tuesday,
                new TimeOnly(1, 0),
                TimeSpan.FromMinutes(30).Ticks);

            Assert.True(result);
        }

        [Fact]
        public void ContainsAppointment_WhenAppointmentStraddlesBreakBetweenPeriods_ShouldReturnFalse()
        {
            var clinicDays = new[]
            {
                new DayScheduleInput(DayOfWeek.Monday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0), 0),
                    new SchedulePeriodInput(DayOfWeek.Monday, new TimeOnly(13, 0), new TimeOnly(17, 0), 0)
                })
            };
            var merged = WorkingScheduleInterval.ToMergedIntervals(clinicDays);

            var result = WorkingScheduleInterval.ContainsAppointment(
                merged,
                DayOfWeek.Monday,
                new TimeOnly(11, 45),
                TimeSpan.FromMinutes(30).Ticks);

            Assert.False(result);
        }

        [Fact]
        public void AreAllContainedIn_WhenDoctorShiftCrossesAdjacent24HourDays_ShouldReturnTrue()
        {
            var clinicDays = new[]
            {
                new DayScheduleInput(DayOfWeek.Monday, ScheduleTypeEnum.Open24Hours, Array.Empty<SchedulePeriodInput>()),
                new DayScheduleInput(DayOfWeek.Tuesday, ScheduleTypeEnum.Open24Hours, Array.Empty<SchedulePeriodInput>())
            };
            var doctorDays = new[]
            {
                new DayScheduleInput(DayOfWeek.Monday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Monday, new TimeOnly(22, 0), new TimeOnly(2, 0), 1)
                })
            };

            var contained = WorkingScheduleInterval.AreAllContainedIn(doctorDays, clinicDays);

            Assert.True(contained);
        }

        [Fact]
        public void ContainsAppointment_WhenSaturdayToSundayWrapAroundCrossesMidnight_ShouldReturnTrue()
        {
            var clinicDays = new[]
            {
                new DayScheduleInput(DayOfWeek.Saturday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Saturday, new TimeOnly(22, 0), new TimeOnly(2, 0), 1)
                })
            };
            var merged = WorkingScheduleInterval.ToMergedIntervals(clinicDays);

            var result = WorkingScheduleInterval.ContainsAppointment(
                merged,
                DayOfWeek.Saturday,
                new TimeOnly(23, 45),
                TimeSpan.FromMinutes(30).Ticks);

            Assert.True(result);
        }

        #endregion

        #region SLOT GENERATION TESTS

        [Fact]
        public void GetSlotsForDay_WhenSaturdayOvernightWrapsToSunday_ShouldPreserveShiftAlignedSlots()
        {
            var clinicDays = new[]
            {
                new DayScheduleInput(DayOfWeek.Saturday, ScheduleTypeEnum.Custom, new[]
                {
                    new SchedulePeriodInput(DayOfWeek.Saturday, new TimeOnly(22, 15), new TimeOnly(2, 15), 1)
                })
            };
            var clinicMerged = WorkingScheduleInterval.ToMergedIntervals(clinicDays);

            var satSlots = WorkingScheduleInterval.GetSlotsForDay(clinicMerged, clinicMerged, DayOfWeek.Saturday, 30);
            var sunSlots = WorkingScheduleInterval.GetSlotsForDay(clinicMerged, clinicMerged, DayOfWeek.Sunday, 30);

            Assert.Equal(4, satSlots.Count);
            Assert.Equal(new TimeOnly(22, 15), satSlots[0].StartTime);
            Assert.Equal(new TimeOnly(23, 45), satSlots[^1].StartTime);
            Assert.Equal(new TimeOnly(0, 15), satSlots[^1].EndTime);

            Assert.Equal(4, sunSlots.Count);
            Assert.Equal(new TimeOnly(0, 15), sunSlots[0].StartTime);
            Assert.Equal(new TimeOnly(1, 45), sunSlots[^1].StartTime);
            Assert.Equal(new TimeOnly(2, 15), sunSlots[^1].EndTime);
        }

        #endregion
    }
}
