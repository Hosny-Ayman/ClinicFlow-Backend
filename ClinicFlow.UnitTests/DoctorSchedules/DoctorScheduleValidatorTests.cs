using ClinicFlow.Application.Features.DoctorSchedules.DoctorScheduleValidators;
using ClinicFlow.Application.Features.DoctorSchedules.DTOs.Requests;

namespace ClinicFlow.UnitTests.DoctorSchedules
{
    public class DoctorScheduleValidatorTests
    {
        private readonly UpdateAndGetDoctorScheduleDtoRequestValidator _validator = new();
        private readonly UpdateDoctorScheduleListValidator _listValidator = new();

        [Fact]
        public void Validate_WhenDayOfWeekIsSunday_ShouldBeValid()
        {
            var model = new UpdateAndGetDoctorScheduleDtoRequest
            {
                DayOfWeek = DayOfWeek.Sunday,
                IsAvailable = true,
                Is24Hours = false,
                Periods = new List<DoctorSchedulePeriodDto>
                {
                    new() { StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                }
            };

            var result = _validator.Validate(model);

            Assert.True(result.IsValid);
        }

        [Theory]
        [InlineData(DayOfWeek.Sunday)]
        [InlineData(DayOfWeek.Monday)]
        [InlineData(DayOfWeek.Tuesday)]
        [InlineData(DayOfWeek.Wednesday)]
        [InlineData(DayOfWeek.Thursday)]
        [InlineData(DayOfWeek.Friday)]
        [InlineData(DayOfWeek.Saturday)]
        public void Validate_WhenDayOfWeekIsValidEnum_ShouldBeValid(DayOfWeek dayOfWeek)
        {
            var model = new UpdateAndGetDoctorScheduleDtoRequest
            {
                DayOfWeek = dayOfWeek,
                IsAvailable = true,
                Is24Hours = false,
                Periods = new List<DoctorSchedulePeriodDto>
                {
                    new() { StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                }
            };

            var result = _validator.Validate(model);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_WhenDayOfWeekIsInvalidEnum_ShouldHaveValidationError()
        {
            var model = new UpdateAndGetDoctorScheduleDtoRequest
            {
                DayOfWeek = (DayOfWeek)99,
                IsAvailable = true,
                Periods = new List<DoctorSchedulePeriodDto>
                {
                    new() { StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                }
            };

            var result = _validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(model.DayOfWeek) && e.ErrorMessage == "DayOfWeek must be a valid day.");
        }

        [Fact]
        public void Validate_WhenOvernightPeriod_ShouldBeValid()
        {
            var model = new UpdateAndGetDoctorScheduleDtoRequest
            {
                DayOfWeek = DayOfWeek.Monday,
                IsAvailable = true,
                Is24Hours = false,
                Periods = new List<DoctorSchedulePeriodDto>
                {
                    new() { StartTime = new TimeOnly(22, 0), EndTime = new TimeOnly(2, 0), EndDayOffset = 1 }
                }
            };

            var result = _validator.Validate(model);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_WhenIs24HoursAndPeriodsEmpty_ShouldBeValid()
        {
            var model = new UpdateAndGetDoctorScheduleDtoRequest
            {
                DayOfWeek = DayOfWeek.Monday,
                IsAvailable = true,
                Is24Hours = true,
                Periods = new List<DoctorSchedulePeriodDto>()
            };

            var result = _validator.Validate(model);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void ValidateList_WhenDoctorPeriodsOverlapAcrossDays_ShouldFail()
        {
            var list = new List<UpdateAndGetDoctorScheduleDtoRequest>
            {
                new()
                {
                    DayOfWeek = DayOfWeek.Monday,
                    IsAvailable = true,
                    Periods = new List<DoctorSchedulePeriodDto>
                    {
                        new() { StartTime = new TimeOnly(22, 0), EndTime = new TimeOnly(2, 0), EndDayOffset = 1 }
                    }
                },
                new()
                {
                    DayOfWeek = DayOfWeek.Tuesday,
                    IsAvailable = true,
                    Periods = new List<DoctorSchedulePeriodDto>
                    {
                        new() { StartTime = new TimeOnly(1, 0), EndTime = new TimeOnly(5, 0), EndDayOffset = 0 }
                    }
                }
            };

            var result = _listValidator.Validate(list);

            Assert.False(result.IsValid);
        }
    }
}
