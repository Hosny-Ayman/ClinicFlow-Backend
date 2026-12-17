using ClinicFlow.Application.Features.ClinicWorkingHours.ClinicWorkingHoursValidators;
using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.UnitTests.ClinicWorkingHours
{
    public class ClinicWorkingHoursValidatorTests
    {
        private readonly CreateClinicWorkingHourDtoRequestValidation _validator = new();

        [Fact]
        public void Validate_WhenSameDayMidnightOvernight24HoursAndSplitShifts_ShouldBeValid()
        {
            var model = new CreateClinicWorkingHourDtoRequest
            {
                AppointmentDurationInMinutes = 30,
                Days = new List<ClinicWorkingDayDtoRequest>
                {
                    new() { Day = DayOfWeek.Sunday, ScheduleType = ScheduleTypeEnum.Closed },
                    new() { Day = DayOfWeek.Monday, ScheduleType = ScheduleTypeEnum.Open24Hours },
                    new()
                    {
                        Day = DayOfWeek.Tuesday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(13, 0), EndDayOffset = 0 },
                            new() { OpenTime = new TimeOnly(17, 0), CloseTime = new TimeOnly(0, 0), EndDayOffset = 1 }
                        }
                    },
                    new()
                    {
                        Day = DayOfWeek.Wednesday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(22, 0), CloseTime = new TimeOnly(2, 0), EndDayOffset = 1 }
                        }
                    }
                }
            };

            var result = _validator.Validate(model);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_WhenIdenticalStartAndEndWithout24Hours_ShouldFail()
        {
            var model = new CreateClinicWorkingHourDtoRequest
            {
                AppointmentDurationInMinutes = 30,
                Days = new List<ClinicWorkingDayDtoRequest>
                {
                    new()
                    {
                        Day = DayOfWeek.Sunday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(9, 0), EndDayOffset = 0 }
                        }
                    }
                }
            };

            var result = _validator.Validate(model);

            Assert.False(result.IsValid);
        }

        [Fact]
        public void Validate_WhenPeriodShorterThanAppointmentDuration_ShouldFail()
        {
            var model = new CreateClinicWorkingHourDtoRequest
            {
                AppointmentDurationInMinutes = 30,
                Days = new List<ClinicWorkingDayDtoRequest>
                {
                    new()
                    {
                        Day = DayOfWeek.Sunday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(9, 15), EndDayOffset = 0 }
                        }
                    }
                }
            };

            var result = _validator.Validate(model);

            Assert.False(result.IsValid);
        }

        [Fact]
        public void Validate_WhenPeriodsOverlapAcrossDays_ShouldFail()
        {
            var model = new CreateClinicWorkingHourDtoRequest
            {
                AppointmentDurationInMinutes = 30,
                Days = new List<ClinicWorkingDayDtoRequest>
                {
                    new()
                    {
                        Day = DayOfWeek.Saturday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(22, 0), CloseTime = new TimeOnly(2, 0), EndDayOffset = 1 }
                        }
                    },
                    new()
                    {
                        Day = DayOfWeek.Sunday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(1, 0), CloseTime = new TimeOnly(5, 0), EndDayOffset = 0 }
                        }
                    }
                }
            };

            var result = _validator.Validate(model);

            Assert.False(result.IsValid);
        }

        [Theory]
        [InlineData(4, false)]
        [InlineData(5, true)]
        [InlineData(240, true)]
        [InlineData(241, false)]
        public void Validate_AppointmentDurationBoundaries_ShouldRespectMinAndMaxLimits(int minutes, bool expectedValid)
        {
            var model = new CreateClinicWorkingHourDtoRequest
            {
                AppointmentDurationInMinutes = minutes,
                Days = new List<ClinicWorkingDayDtoRequest>
                {
                    new() { Day = DayOfWeek.Sunday, ScheduleType = ScheduleTypeEnum.Open24Hours }
                }
            };

            var result = _validator.Validate(model);

            Assert.Equal(expectedValid, result.IsValid);
        }
    }
}
