using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.UnitTests.Common.Builders
{
    public static class ClinicWorkingHoursBuilder
    {
        public static CreateClinicWorkingHourDtoRequest CreateRequest(int durationMinutes = 30)
        {
            return new CreateClinicWorkingHourDtoRequest
            {
                AppointmentDurationInMinutes = durationMinutes,
                Days = new List<ClinicWorkingDayDtoRequest>
                {
                    new()
                    {
                        Day = DayOfWeek.Sunday,
                        ScheduleType = ScheduleTypeEnum.Closed
                    },
                    new()
                    {
                        Day = DayOfWeek.Monday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                        }
                    }
                }
            };
        }

        public static UpdateClinicWorkingHoursAndDaysDtoRequest CreateUpdateRequest(
            int durationMinutes = 30,
            List<ClinicWorkingDayDtoRequest>? days = null)
        {
            return new UpdateClinicWorkingHoursAndDaysDtoRequest
            {
                AppointmentDurationInMinutes = durationMinutes,
                Days = days ?? new List<ClinicWorkingDayDtoRequest>
                {
                    new()
                    {
                        Day = DayOfWeek.Sunday,
                        ScheduleType = ScheduleTypeEnum.Custom,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(10, 0), CloseTime = new TimeOnly(18, 0), EndDayOffset = 0 }
                        }
                    },
                    new()
                    {
                        Day = DayOfWeek.Wednesday,
                        ScheduleType = ScheduleTypeEnum.Closed
                    }
                }
            };
        }

        public static List<ClinicWorkingDay> CreateEntitiesList(int clinicId)
        {
            return new List<ClinicWorkingDay>
            {
                new()
                {
                    Id = 1,
                    ClinicId = clinicId,
                    Day = DayOfWeek.Sunday,
                    ScheduleType = ScheduleTypeEnum.Closed,
                    Periods = new List<ClinicWorkingPeriod>()
                },
                new()
                {
                    Id = 2,
                    ClinicId = clinicId,
                    Day = DayOfWeek.Monday,
                    ScheduleType = ScheduleTypeEnum.Custom,
                    Periods = new List<ClinicWorkingPeriod>
                    {
                        new()
                        {
                            Id = 1,
                            ClinicWorkingDayId = 2,
                            OpenTime = new TimeOnly(9, 0),
                            CloseTime = new TimeOnly(17, 0),
                            EndDayOffset = 0
                        }
                    }
                }
            };
        }

        public static List<ClinicWorkingDay> CreateFullOpenWeek(int clinicId, TimeOnly open, TimeOnly close, byte offset = 0)
        {
            return Enum.GetValues<DayOfWeek>()
                .Select((day, idx) => new ClinicWorkingDay
                {
                    Id = idx + 1,
                    ClinicId = clinicId,
                    Day = day,
                    ScheduleType = ScheduleTypeEnum.Custom,
                    Periods = new List<ClinicWorkingPeriod>
                    {
                        new()
                        {
                            Id = idx + 1,
                            ClinicWorkingDayId = idx + 1,
                            OpenTime = open,
                            CloseTime = close,
                            EndDayOffset = offset
                        }
                    }
                }).ToList();
        }
    }
}
