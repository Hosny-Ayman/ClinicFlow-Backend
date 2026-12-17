using ClinicFlow.Application.Features.DoctorSchedules.DTOs.Requests;
using ClinicFlow.Domain.Entities;

namespace ClinicFlow.UnitTests.Common.Builders
{
    public static class DoctorScheduleBuilder
    {
        public static Doctor CreateDoctor(int clinicId = 10)
        {
            return new Doctor
            {
                Id = 5,
                UserId = 1,
                ClinicId = clinicId
            };
        }

        public static List<DoctorSchedule> CreateDoctorSchedules(Doctor doctor)
        {
            return new List<DoctorSchedule>
            {
                new()
                {
                    Id = 1,
                    DoctorId = doctor.Id,
                    DayOfWeek = DayOfWeek.Sunday,
                    IsAvailable = true,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriod>
                    {
                        new() { Id = 1, DoctorScheduleId = 1, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                    }
                },
                new()
                {
                    Id = 2,
                    DoctorId = doctor.Id,
                    DayOfWeek = DayOfWeek.Monday,
                    IsAvailable = true,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriod>
                    {
                        new() { Id = 2, DoctorScheduleId = 2, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                    }
                }
            };
        }

        public static List<UpdateAndGetDoctorScheduleDtoRequest> CreateUpdateRequests()
        {
            return new List<UpdateAndGetDoctorScheduleDtoRequest>
            {
                new()
                {
                    DayOfWeek = DayOfWeek.Sunday,
                    IsAvailable = false,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriodDto>()
                },
                new()
                {
                    DayOfWeek = DayOfWeek.Monday,
                    IsAvailable = true,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriodDto>
                    {
                        new() { StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                    }
                }
            };
        }
    }
}
