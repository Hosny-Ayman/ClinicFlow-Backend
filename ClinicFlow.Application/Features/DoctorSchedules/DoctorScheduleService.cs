using ClinicFlow.Application.Common.Errors;
using ClinicFlow.Application.Common.Interfaces;
using ClinicFlow.Application.Common.Responses;
using ClinicFlow.Application.Features.DoctorSchedules.DTOs.Requests;
using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Interfaces;

namespace ClinicFlow.Application.Features.DoctorSchedules
{
    public class DoctorScheduleService : IDoctorScheduleService
    {
        private readonly IDoctorScheduleRepository _doctorScheduleRepository;
        private readonly IClinicWorkingHourRepository _clinicWorkingHourRepository;
        private readonly IClinicRepository _clinicRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;
        private readonly IDoctorRepository _doctorRepository;

        public DoctorScheduleService(
            IDoctorScheduleRepository doctorScheduleRepository,
            IClinicWorkingHourRepository clinicWorkingHourRepository,
            IClinicRepository clinicRepository,
            IAppointmentRepository appointmentRepository,
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUserService,
            IDoctorRepository doctorRepository)
        {
            _doctorScheduleRepository = doctorScheduleRepository;
            _clinicWorkingHourRepository = clinicWorkingHourRepository;
            _clinicRepository = clinicRepository;
            _appointmentRepository = appointmentRepository;
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
            _doctorRepository = doctorRepository;
        }

        public async Task AddDoctorSchedulesInsideProjectAsync(Doctor doctor)
        {
            int clinicId = doctor.ClinicId > 0
                ? doctor.ClinicId
                : (_currentUserService.ClinicId ?? 0);

            var clinicDays = clinicId > 0
                ? await _clinicWorkingHourRepository.GetAllWorkingDaysAsync(clinicId)
                : new List<ClinicWorkingDay>();

            clinicDays ??= new List<ClinicWorkingDay>();

            var clinicByDay = clinicDays.ToDictionary(d => d.Day);
            var doctorSchedules = new List<DoctorSchedule>(7);

            foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
            {
                if (clinicByDay.TryGetValue(day, out var clinicDay) && clinicDay.ScheduleType != ScheduleTypeEnum.Closed)
                {
                    doctorSchedules.Add(new DoctorSchedule
                    {
                        Doctor = doctor,
                        DayOfWeek = day,
                        IsAvailable = true,
                        Is24Hours = clinicDay.ScheduleType == ScheduleTypeEnum.Open24Hours,
                        Periods = clinicDay.ScheduleType == ScheduleTypeEnum.Custom
                            ? clinicDay.Periods.Select(p => new DoctorSchedulePeriod
                            {
                                StartTime = p.OpenTime,
                                EndTime = p.CloseTime,
                                EndDayOffset = p.EndDayOffset
                            }).ToList()
                            : new List<DoctorSchedulePeriod>()
                    });
                }
                else
                {
                    doctorSchedules.Add(new DoctorSchedule
                    {
                        Doctor = doctor,
                        DayOfWeek = day,
                        IsAvailable = false,
                        Is24Hours = false,
                        Periods = new List<DoctorSchedulePeriod>()
                    });
                }
            }

            await _doctorScheduleRepository.AddDoctorSchedulesAsync(doctorSchedules);
        }

        public async Task<OperationResult<List<UpdateAndGetDoctorScheduleDtoRequest>>> GetAllDoctorSchedulesAsync(int userId)
        {
            int clinicId = _currentUserService.ClinicId!.Value;
            int? doctorId = await _doctorRepository.GetDoctorIdByUserId(userId, clinicId);

            if (doctorId == null)
            {
                return OperationResult<List<UpdateAndGetDoctorScheduleDtoRequest>>.NotFound(
                    GeneralErrors.NotFound("Doctor not found for the given user."));
            }

            var doctorSchedules = await _doctorScheduleRepository.GetAllDoctorSchedulesAsync(doctorId.Value, clinicId);

            var response = doctorSchedules
                .OrderBy(s => s.DayOfWeek)
                .Select(s => new UpdateAndGetDoctorScheduleDtoRequest
                {
                    Id = s.Id,
                    DayOfWeek = s.DayOfWeek,
                    IsAvailable = s.IsAvailable,
                    Is24Hours = s.Is24Hours,
                    Periods = s.Periods
                        .OrderBy(p => p.StartTime)
                        .Select(p => new DoctorSchedulePeriodDto
                        {
                            Id = p.Id,
                            StartTime = p.StartTime,
                            EndTime = p.EndTime,
                            EndDayOffset = p.EndDayOffset
                        }).ToList()
                }).ToList();

            return OperationResult<List<UpdateAndGetDoctorScheduleDtoRequest>>.Success(response);
        }

        public async Task<OperationResult<bool>> UpdateSchedulesInsideProjectAsync(
            List<UpdateAndGetDoctorScheduleDtoRequest> request,
            int userId)
        {
            int clinicId = _currentUserService.ClinicId!.Value;
            int? doctorId = await _doctorRepository.GetDoctorIdByUserId(userId, clinicId);

            if (doctorId == null)
            {
                return OperationResult<bool>.NotFound(GeneralErrors.NotFound("Doctor not found for the given user."));
            }

            var existingSchedules = await _doctorScheduleRepository.GetAllDoctorSchedulesAsync(
                doctorId.Value, clinicId, tracking: true);

            var existingByDay = existingSchedules.ToDictionary(x => x.DayOfWeek);
            var requestByDay = request.ToDictionary(x => x.DayOfWeek);

            // Build full 7-day candidate week so partial updates still validate cross-day overlaps & clinic bounds.
            var candidateWeek = new List<DayScheduleInput>(7);
            foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
            {
                if (requestByDay.TryGetValue(day, out var dto))
                {
                    var type = !dto.IsAvailable
                        ? ScheduleTypeEnum.Closed
                        : dto.Is24Hours
                            ? ScheduleTypeEnum.Open24Hours
                            : ScheduleTypeEnum.Custom;

                    candidateWeek.Add(new DayScheduleInput(
                        day,
                        type,
                        dto.Periods.Select(p => new SchedulePeriodInput(day, p.StartTime, p.EndTime, p.EndDayOffset)).ToList()));
                }
                else if (existingByDay.TryGetValue(day, out var existing))
                {
                    var type = !existing.IsAvailable
                        ? ScheduleTypeEnum.Closed
                        : existing.Is24Hours
                            ? ScheduleTypeEnum.Open24Hours
                            : ScheduleTypeEnum.Custom;

                    candidateWeek.Add(new DayScheduleInput(
                        day,
                        type,
                        existing.Periods.Select(p => new SchedulePeriodInput(day, p.StartTime, p.EndTime, p.EndDayOffset)).ToList()));
                }
                else
                {
                    candidateWeek.Add(new DayScheduleInput(day, ScheduleTypeEnum.Closed, Array.Empty<SchedulePeriodInput>()));
                }
            }

            if (WorkingScheduleInterval.HasOverlap(candidateWeek, out _))
            {
                return OperationResult<bool>.BadRequest(GeneralErrors.BadRequest("توجد فترات عمل متداخلة في جدول الطبيب"));
            }

            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId);
            if (clinic != null && clinic.AppointmentDurationInMinutes > 0)
            {
                long minTicks = TimeSpan.FromMinutes(clinic.AppointmentDurationInMinutes).Ticks;
                foreach (var day in candidateWeek.Where(d => d.ScheduleType == ScheduleTypeEnum.Custom))
                {
                    foreach (var period in day.Periods)
                    {
                        if (!WorkingScheduleInterval.IsValidPeriod(period.StartTime, period.EndTime, period.EndDayOffset) ||
                            WorkingScheduleInterval.GetPeriodDurationTicks(period.StartTime, period.EndTime, period.EndDayOffset) < minTicks)
                        {
                            return OperationResult<bool>.BadRequest(GeneralErrors.BadRequest(
                                $"كل فترة عمل للطبيب يجب أن تكون صالحة ولا تقل عن مدة الموعد ({clinic.AppointmentDurationInMinutes} دقيقة)"));
                        }
                    }
                }
            }

            var clinicWorkingDays = await _clinicWorkingHourRepository.GetAllWorkingDaysAsync(clinicId);
            if (clinicWorkingDays.Count > 0)
            {
                var clinicWeek = WorkingScheduleInterval.FromClinicWorkingDays(clinicWorkingDays);
                if (!WorkingScheduleInterval.AreAllContainedIn(candidateWeek, clinicWeek))
                {
                    return OperationResult<bool>.BadRequest(GeneralErrors.BadRequest(
                        "مواعيد الطبيب يجب أن تقع بالكامل داخل ساعات عمل العيادة"));
                }
            }

            var newDoctorIntervals = WorkingScheduleInterval.ToMergedIntervals(candidateWeek);
            var futureAppointments = await _appointmentRepository.GetFutureActiveDoctorAppointmentsAsync(
                clinicId,
                doctorId.Value,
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

                if (!WorkingScheduleInterval.ContainsAppointment(newDoctorIntervals, appt.AppointmentDate.DayOfWeek, appt.StartTime, apptDurationTicks))
                {
                    return OperationResult<bool>.Conflict(GeneralErrors.Conflict(
                        "لا يمكن تعديل جدول الطبيب لوجود مواعيد مستقبلية محجوزة تقع خارج الأوقات الجديدة"));
                }
            }

            var missingSchedules = new List<DoctorSchedule>();
            foreach (var dto in request)
            {
                if (existingByDay.TryGetValue(dto.DayOfWeek, out var schedule))
                {
                    schedule.IsAvailable = dto.IsAvailable;
                    schedule.Is24Hours = dto.IsAvailable && dto.Is24Hours;
                    schedule.Periods.Clear();

                    if (dto.IsAvailable && !dto.Is24Hours)
                    {
                        foreach (var p in dto.Periods)
                        {
                            schedule.Periods.Add(new DoctorSchedulePeriod
                            {
                                StartTime = p.StartTime,
                                EndTime = p.EndTime,
                                EndDayOffset = p.EndDayOffset
                            });
                        }
                    }
                }
                else
                {
                    missingSchedules.Add(new DoctorSchedule
                    {
                        DoctorId = doctorId.Value,
                        DayOfWeek = dto.DayOfWeek,
                        IsAvailable = dto.IsAvailable,
                        Is24Hours = dto.IsAvailable && dto.Is24Hours,
                        Periods = dto.IsAvailable && !dto.Is24Hours
                            ? dto.Periods.Select(p => new DoctorSchedulePeriod
                            {
                                StartTime = p.StartTime,
                                EndTime = p.EndTime,
                                EndDayOffset = p.EndDayOffset
                            }).ToList()
                            : new List<DoctorSchedulePeriod>()
                    });
                }
            }

            if (missingSchedules.Count > 0)
            {
                await _doctorScheduleRepository.AddDoctorSchedulesAsync(missingSchedules);
            }

            await _unitOfWork.SaveChangesAsync();

            return OperationResult<bool>.Success(true);
        }

        public async Task<bool> IsDoctorScheduleAvailableAsync(DayOfWeek day, int doctorId, TimeOnly appointmentTime)
        {
            int clinicId = _currentUserService.ClinicId!.Value;

            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId);
            if (clinic == null || clinic.AppointmentDurationInMinutes <= 0)
            {
                return false;
            }

            var doctorSchedules = await _doctorScheduleRepository.GetAllDoctorSchedulesAsync(doctorId, clinicId);
            if (doctorSchedules.Count == 0)
            {
                return false;
            }

            var merged = WorkingScheduleInterval.ToMergedIntervals(WorkingScheduleInterval.FromDoctorSchedules(doctorSchedules));
            long durationTicks = TimeSpan.FromMinutes(clinic.AppointmentDurationInMinutes).Ticks;

            return WorkingScheduleInterval.ContainsAppointment(merged, day, appointmentTime, durationTicks);
        }
    }
}
