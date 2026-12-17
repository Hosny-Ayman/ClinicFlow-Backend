using ClinicFlow.Application.Common.DTOs;
using ClinicFlow.Application.Common.Errors;
using ClinicFlow.Application.Common.Interfaces;
using ClinicFlow.Application.Common.Responses;
using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Responses;
using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Interfaces;

namespace ClinicFlow.Application.Features.ClinicWorkingHours
{
    public class ClinicWorkingHoursService : IClinicWorkingHoursService
    {
        private readonly IClinicWorkingHourRepository _clinicWorkingHourRepository;
        private readonly IClinicRepository _clinicRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;

        public ClinicWorkingHoursService(
            IClinicWorkingHourRepository clinicWorkingHourRepository,
            IClinicRepository clinicRepository,
            IAppointmentRepository appointmentRepository,
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUserService)
        {
            _clinicWorkingHourRepository = clinicWorkingHourRepository;
            _clinicRepository = clinicRepository;
            _appointmentRepository = appointmentRepository;
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
        }

        public async Task<OperationResult<bool>> CreateWorkingHoursAndDaysAsync(CreateClinicWorkingHourDtoRequest request)
        {
            int clinicId = _currentUserService.ClinicId!.Value;

            if (await _clinicWorkingHourRepository.HasAnyWorkingDaysAsync(clinicId))
            {
                return OperationResult<bool>.Conflict(GeneralErrors.Conflict("تم إعداد ساعات عمل العيادة مسبقاً"));
            }

            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId, Tracking: true);
            if (clinic == null)
            {
                return OperationResult<bool>.NotFound(GeneralErrors.NotFound("العيادة غير موجودة"));
            }

            var requestByDay = request.Days.ToDictionary(d => d.Day);
            var daysToCreate = new List<ClinicWorkingDay>(7);

            foreach (DayOfWeek dayOfWeek in Enum.GetValues<DayOfWeek>())
            {
                if (requestByDay.TryGetValue(dayOfWeek, out var dayDto))
                {
                    daysToCreate.Add(BuildEntity(clinicId, dayDto));
                }
                else
                {
                    daysToCreate.Add(new ClinicWorkingDay
                    {
                        ClinicId = clinicId,
                        Day = dayOfWeek,
                        ScheduleType = ScheduleTypeEnum.Closed,
                        Periods = new List<ClinicWorkingPeriod>()
                    });
                }
            }

            var weekInputs = WorkingScheduleInterval.FromClinicWorkingDays(daysToCreate);
            if (WorkingScheduleInterval.HasOverlap(weekInputs, out _))
            {
                return OperationResult<bool>.BadRequest(GeneralErrors.BadRequest("توجد فترات عمل متداخلة"));
            }

            clinic.AppointmentDurationInMinutes = request.AppointmentDurationInMinutes;

            await _clinicWorkingHourRepository.AddWorkingDaysAsync(daysToCreate);
            await _unitOfWork.SaveChangesAsync();

            return OperationResult<bool>.Success(true);
        }

        public async Task<OperationResult<GetAllWorkingHoursAndDaysDtoResponse>> GetAllWorkingHoursAndDaysAsync()
        {
            int clinicId = _currentUserService.ClinicId!.Value;

            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId);
            if (clinic == null)
            {
                return OperationResult<GetAllWorkingHoursAndDaysDtoResponse>.NotFound(GeneralErrors.NotFound("العيادة غير موجودة"));
            }

            var workingDays = await _clinicWorkingHourRepository.GetAllWorkingDaysAsync(clinicId);

            var response = new GetAllWorkingHoursAndDaysDtoResponse
            {
                AppointmentDurationInMinutes = clinic.AppointmentDurationInMinutes,
                Days = workingDays
                    .OrderBy(d => d.Day)
                    .Select(d => new ClinicWorkingDayDtoResponse
                    {
                        Id = d.Id,
                        Day = d.Day,
                        ScheduleType = d.ScheduleType,
                        Periods = d.Periods
                            .OrderBy(p => p.OpenTime)
                            .Select(p => new ClinicWorkingPeriodDtoResponse
                            {
                                Id = p.Id,
                                OpenTime = p.OpenTime,
                                CloseTime = p.CloseTime,
                                EndDayOffset = p.EndDayOffset
                            }).ToList()
                    }).ToList()
            };

            return OperationResult<GetAllWorkingHoursAndDaysDtoResponse>.Success(response);
        }

        public async Task<OperationResult<bool>> UpdateWorkingHoursAndDaysAsync(UpdateClinicWorkingHoursAndDaysDtoRequest request)
        {
            int clinicId = _currentUserService.ClinicId!.Value;

            var existingDays = await _clinicWorkingHourRepository.GetAllWorkingDaysAsync(clinicId, tracking: true);
            if (existingDays.Count == 0)
            {
                return OperationResult<bool>.NotFound(GeneralErrors.NotFound("لم يتم العثور على ساعات عمل للعيادة"));
            }

            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId, Tracking: true);
            if (clinic == null)
            {
                return OperationResult<bool>.NotFound(GeneralErrors.NotFound("العيادة غير موجودة"));
            }

            var existingByDay = existingDays.ToDictionary(x => x.Day);
            var requestByDay = request.Days.ToDictionary(x => x.Day);

            // Build candidate full-week representation to validate cross-day overlaps & future appointments before mutating tracked entities.
            var candidateWeek = new List<DayScheduleInput>(7);
            foreach (DayOfWeek dayOfWeek in Enum.GetValues<DayOfWeek>())
            {
                if (requestByDay.TryGetValue(dayOfWeek, out var dto))
                {
                    candidateWeek.Add(new DayScheduleInput(
                        dto.Day,
                        dto.ScheduleType,
                        dto.Periods.Select(p => new SchedulePeriodInput(dto.Day, p.OpenTime, p.CloseTime, p.EndDayOffset)).ToList()));
                }
                else if (existingByDay.TryGetValue(dayOfWeek, out var existing))
                {
                    candidateWeek.Add(new DayScheduleInput(
                        existing.Day,
                        existing.ScheduleType,
                        existing.Periods.Select(p => new SchedulePeriodInput(existing.Day, p.OpenTime, p.CloseTime, p.EndDayOffset)).ToList()));
                }
                else
                {
                    candidateWeek.Add(new DayScheduleInput(dayOfWeek, ScheduleTypeEnum.Closed, Array.Empty<SchedulePeriodInput>()));
                }
            }

            if (WorkingScheduleInterval.HasOverlap(candidateWeek, out _))
            {
                return OperationResult<bool>.BadRequest(GeneralErrors.BadRequest("توجد فترات عمل متداخلة عبر الأيام"));
            }

            long minDurationTicks = TimeSpan.FromMinutes(request.AppointmentDurationInMinutes).Ticks;
            foreach (var day in candidateWeek.Where(d => d.ScheduleType == ScheduleTypeEnum.Custom))
            {
                foreach (var period in day.Periods)
                {
                    if (!WorkingScheduleInterval.IsValidPeriod(period.StartTime, period.EndTime, period.EndDayOffset) ||
                        WorkingScheduleInterval.GetPeriodDurationTicks(period.StartTime, period.EndTime, period.EndDayOffset) < minDurationTicks)
                    {
                        return OperationResult<bool>.BadRequest(GeneralErrors.BadRequest("كل فترة عمل يجب أن تكون صالحة ولا تقل عن مدة الموعد"));
                    }
                }
            }

            var newMergedIntervals = WorkingScheduleInterval.ToMergedIntervals(candidateWeek);
            var futureAppointments = await _appointmentRepository.GetFutureActiveClinicAppointmentsAsync(
                clinicId,
                DateOnly.FromDateTime(DateTime.Now));

            foreach (var appt in futureAppointments)
            {
                if (appt.AppointmentDate.ToDateTime(appt.StartTime) <= DateTime.Now)
                {
                    continue;
                }

                long apptDurationTicks = appt.EndTime > appt.StartTime
                    ? appt.EndTime.Ticks - appt.StartTime.Ticks
                    : WorkingScheduleInterval.TicksPerDay + appt.EndTime.Ticks - appt.StartTime.Ticks;

                if (!WorkingScheduleInterval.ContainsAppointment(newMergedIntervals, appt.AppointmentDate.DayOfWeek, appt.StartTime, apptDurationTicks))
                {
                    return OperationResult<bool>.Conflict(GeneralErrors.Conflict(
                        "لا يمكن تعديل ساعات العمل لوجود مواعيد مستقبلية محجوزة تقع خارج الأوقات الجديدة"));
                }
            }

            var missingDaysToAdd = new List<ClinicWorkingDay>();
            foreach (var dto in request.Days)
            {
                if (existingByDay.TryGetValue(dto.Day, out var entity))
                {
                    entity.ScheduleType = dto.ScheduleType;
                    entity.Periods.Clear();

                    if (dto.ScheduleType == ScheduleTypeEnum.Custom)
                    {
                        foreach (var periodDto in dto.Periods)
                        {
                            entity.Periods.Add(new ClinicWorkingPeriod
                            {
                                OpenTime = periodDto.OpenTime,
                                CloseTime = periodDto.CloseTime,
                                EndDayOffset = periodDto.EndDayOffset
                            });
                        }
                    }
                }
                else
                {
                    missingDaysToAdd.Add(BuildEntity(clinicId, dto));
                }
            }

            if (missingDaysToAdd.Count > 0)
            {
                await _clinicWorkingHourRepository.AddWorkingDaysAsync(missingDaysToAdd);
            }

            clinic.AppointmentDurationInMinutes = request.AppointmentDurationInMinutes;

            await _unitOfWork.SaveChangesAsync();

            return OperationResult<bool>.Success(true);
        }

        public async Task<bool> IsTheClinicOpenAtThisAppointmentInsideProject(Bookappointment appointment)
        {
            int clinicId = _currentUserService.ClinicId!.Value;

            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId);
            if (clinic == null || clinic.AppointmentDurationInMinutes <= 0)
            {
                return false;
            }

            var workingDays = await _clinicWorkingHourRepository.GetAllWorkingDaysAsync(clinicId);
            if (workingDays.Count == 0)
            {
                return false;
            }

            var merged = WorkingScheduleInterval.ToMergedIntervals(WorkingScheduleInterval.FromClinicWorkingDays(workingDays));
            long durationTicks = TimeSpan.FromMinutes(clinic.AppointmentDurationInMinutes).Ticks;

            return WorkingScheduleInterval.ContainsAppointment(merged, appointment.Day, appointment.StartTime, durationTicks);
        }

        private static ClinicWorkingDay BuildEntity(int clinicId, ClinicWorkingDayDtoRequest dto)
        {
            return new ClinicWorkingDay
            {
                ClinicId = clinicId,
                Day = dto.Day,
                ScheduleType = dto.ScheduleType,
                Periods = dto.ScheduleType == ScheduleTypeEnum.Custom
                    ? dto.Periods.Select(p => new ClinicWorkingPeriod
                    {
                        OpenTime = p.OpenTime,
                        CloseTime = p.CloseTime,
                        EndDayOffset = p.EndDayOffset
                    }).ToList()
                    : new List<ClinicWorkingPeriod>()
            };
        }
    }
}
