using AutoMapper;
using ClinicFlow.Application.Common.DTOs;
using ClinicFlow.Application.Common.Errors;
using ClinicFlow.Application.Common.Helper;
using ClinicFlow.Application.Common.Interfaces;
using ClinicFlow.Application.Common.Responses;
using ClinicFlow.Application.Features.Appointments.DTOs;
using ClinicFlow.Application.Features.Appointments.DTOs.Requests;
using ClinicFlow.Application.Features.Appointments.DTOs.Responses;
using ClinicFlow.Application.Features.ClinicWorkingHours;
using ClinicFlow.Application.Features.DoctorSchedules;
using ClinicFlow.Application.Features.DoctorVacations;
using ClinicFlow.Application.Features.Patients.DTOs;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace ClinicFlow.Application.Features.Appointments
{
    public class AppointmentService
    {
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IPatientRepository _patientRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IClinicRepository _clinicRepository;
        private readonly IDoctorScheduleRepository _doctorScheduleRepository;
        private readonly IDoctorVacationRepository _doctorVacationRepository;
        private readonly IClinicWorkingHoursService _clinicWorkingHoursService;
        private readonly IDoctorVacationService _doctorVacationService;
        private readonly IDoctorScheduleService _doctorScheduleService;
        private readonly IClinicWorkingHourRepository _clinicWorkingHourRepository;
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPaymentRepository _paymentRepository;
        private readonly IAppointmentQueryService _appointmentQueryService;
        private readonly ILogger<AppointmentService> _logger;

        public AppointmentService(IAppointmentRepository appointmentRepository, IUnitOfWork unitOfWork, IMapper mapper,
            ICurrentUserService currentUserService, IPatientRepository patientRepository, IDoctorRepository doctorRepository,
            IClinicRepository clinicRepository, IDoctorScheduleRepository doctorScheduleRepository,
            IDoctorVacationRepository doctorVacationRepository, IClinicWorkingHoursService clinicWorkingHoursService,
            IDoctorScheduleService doctorScheduleService , IDoctorVacationService doctorVacationService
            , IClinicWorkingHourRepository clinicWorkingHourRepository, IInvoiceRepository invoiceRepository,
            IPaymentRepository PaymentRepository, IAppointmentQueryService appointmentQueryService,
            ILogger<AppointmentService> logger)
        {
            _appointmentRepository = appointmentRepository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _patientRepository = patientRepository;
            _doctorRepository = doctorRepository;
            _clinicRepository = clinicRepository;
            _doctorScheduleRepository = doctorScheduleRepository;
            _doctorVacationRepository = doctorVacationRepository;
            _clinicWorkingHoursService = clinicWorkingHoursService;
            _doctorVacationService = doctorVacationService;
            _doctorScheduleService = doctorScheduleService;
            _clinicWorkingHourRepository = clinicWorkingHourRepository;
            _invoiceRepository = invoiceRepository;
            _paymentRepository = PaymentRepository;
            _appointmentQueryService = appointmentQueryService;
            _logger = logger;

        }

       
        public async Task<OperationResult<int>> AddAppointmentAsync(CreateAndEditAppointmentDto request)
        {

            if(request.Status != AppointmentStatusEnum.Scheduled && request.Status != AppointmentStatusEnum.CheckedIn)
            {
                return OperationResult<int>.BadRequest(GeneralErrors.BadRequest("الحالة يجب ان تكون Scheduled او CheckedIn"));
            }

            var Patient = await _patientRepository.GetPatientByIdAsync(request.PatientId, _currentUserService.ClinicId!.Value);

            if (Patient == null)
            {
                return OperationResult<int>.NotFound(GeneralErrors.NotFound("المريض غير موجود في هذة العيادة"));
            }

            var validationResult = await ValidateAppointmentBookingAsync<int>(request,_currentUserService.ClinicId!.Value);

            if (!validationResult.IsSuccess)
            {
                return validationResult; 
            }

            var appointment = _mapper.Map<Appointment>(request);

            appointment.ClinicId = _currentUserService.ClinicId!.Value;

            await _appointmentRepository.AddAppointmentAsync(appointment);

            if(request.Status == AppointmentStatusEnum.CheckedIn)
            {
                var result = await CreateInvoiceAndPayment<int>(request.DoctorId, appointment);

                if(!result.IsSuccess)
                {
                    return result;
                }
            }

            
            await _unitOfWork.SaveChangesAsync();

            try
            {
                if (!string.IsNullOrWhiteSpace(Patient.Person.Email))
                {
                    await _appointmentQueryService.SendAppointmentBookedAsync(new NotificationAppointmentPatientInfoDto
                    {
                        PatientEmail = Patient.Person.Email ?? "",
                        PatientName = $"{Patient.Person.FirstName} {Patient.Person.LastName}",
                        AppointmentDate = appointment.AppointmentDate,
                        AppointmentTime = appointment.StartTime
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,"Failed to send appointment booked email for appointment {AppointmentId}", appointment.Id);
            }

 
            return OperationResult<int>.Success(appointment.Id);

        }

        private async Task<OperationResult<T>> CreateInvoiceAndPayment<T>(int DoctorId, Appointment appointment)
        {

            var doctor = await _doctorRepository.GetDoctorByIdAsync(DoctorId, _currentUserService.ClinicId!.Value);

            if (doctor == null)
            {
                return OperationResult<T>.NotFound(GeneralErrors.NotFound("الطبيب غير موجود في هذة العيادة"));
            }

            var invoice = new Invoice
            {
                Appointment = appointment,
                SubTotal = doctor.ConsultationFee,
                DiscountAmount = 0,
                TotalAmount = doctor.ConsultationFee,
                Status = PaymentStatusEnum.Paid,
                IssuedAt = DateTime.UtcNow
            };

            var payment = new Payment
            {
                Invoice = invoice,
                Amount = doctor.ConsultationFee,
                Status = PaymentStatusEnum.Paid,
                PaidAt = DateTime.UtcNow,
                PaymentMethodId = (int)PaymentMethodEnum.Cash
            };

            await _invoiceRepository.AddInvoiceAsync(invoice);
            await _paymentRepository.AddPaymentAsync(payment);

            return OperationResult<T>.Success(default!);
        }

        private async Task<OperationResult<T>> ValidateAppointmentBookingAsync<T>(CreateAndEditAppointmentDto request, int clinicId)
        {
            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId);

            if (clinic == null)
            {
                return OperationResult<T>.NotFound(GeneralErrors.NotFound("العيادة غير موجودة"));
            }

            if (request.EndTime != request.StartTime.AddMinutes(clinic.AppointmentDurationInMinutes))
            {
                return OperationResult<T>.BadRequest(GeneralErrors.BadRequest($"مدة الموعد يجب ان تكون {clinic.AppointmentDurationInMinutes} دقيقة"));
            }


            if (! await _doctorRepository.IsDoctorBelongToClinic(request.DoctorId, clinicId))
            {
                return OperationResult<T>.NotFound(GeneralErrors.NotFound("الدكتور غير موجود في هذي العيادة"));
            }

            if (!await _patientRepository.IsPatientInClinicAsync(request.PatientId, clinicId))
            {
                return OperationResult<T>.NotFound(GeneralErrors.NotFound("المريض غير مسجل في العيادة"));
            }

            if (!await _clinicWorkingHoursService.IsTheClinicOpenAtThisAppointmentInsideProject(new Bookappointment
            {
                Day = request.AppointmentDate.DayOfWeek,
                StartTime = request.StartTime
            }))
            {
                return OperationResult<T>.BadRequest(GeneralErrors.BadRequest("العيادة مغلقة في هذا الوقت"));
            }

            if (await _doctorVacationService.HasDoctorVacationOnDate(request.AppointmentDate, request.DoctorId))
            {
                return OperationResult<T>.BadRequest(GeneralErrors.BadRequest("الطبيب في إجازة في هذا الوقت"));
            }

            if (!await _doctorScheduleService.IsDoctorScheduleAvailableAsync(request.AppointmentDate.DayOfWeek, request.DoctorId, request.StartTime))
            {
                return OperationResult<T>.BadRequest(GeneralErrors.BadRequest("الطبيب غير متاح في هذا الوقت"));
            }

            if (await _appointmentRepository.IsAppointmentReservedAsync(request.AppointmentDate, request.StartTime, clinicId, request.DoctorId))
            {
                return OperationResult<T>.Conflict(GeneralErrors.Conflict("الطبيب لديه موعد آخر في هذا الوقت"));
            }

            if(DateTime.Now > request.AppointmentDate.ToDateTime(request.StartTime))
            {
                return OperationResult<T>.BadRequest(GeneralErrors.BadRequest("الوقت المحدد للموعد قد مضى، يرجى اختيار وقت آخر"));
            }

            return OperationResult<T>.Success(default!);
        }

        public async Task<OperationResult<List<SlotDto>>> GetDoctorAvailableSlotsByDateAsync(DoctorAvailableSlotsDtoRequest request)
        {
            var clinicId = _currentUserService.ClinicId!.Value;

            if (!await _doctorRepository.IsDoctorBelongToClinic(request.doctorId, clinicId))
            {
                return OperationResult<List<SlotDto>>.NotFound(GeneralErrors.NotFound("الدكتور غير موجود في هذة العيادة"));
            }

            if (await _doctorVacationService.HasDoctorVacationOnDate(request.appointmentDate, request.doctorId))
            {
                return OperationResult<List<SlotDto>>.BadRequest(GeneralErrors.BadRequest("الطبيب غير متوفر اليوم"));
            }

            var clinic = await _clinicRepository.GetClinicByIdAsync(clinicId);
            if (clinic == null)
            {
                return OperationResult<List<SlotDto>>.NotFound(GeneralErrors.NotFound("العيادة غير موجودة"));
            }

            var doctorSchedules = await _doctorScheduleRepository.GetAllDoctorSchedulesAsync(request.doctorId, clinicId);

            if (doctorSchedules.Count == 0)
            {
                return OperationResult<List<SlotDto>>.NotFound(GeneralErrors.NotFound("لا يوجد جدول زمني للطبيب"));
            }

            var appointments = await _appointmentRepository.GetAllAppointmentsAsync(request.appointmentDate, clinicId, request.doctorId);

            var clinicWorkingDays = await _clinicWorkingHourRepository.GetAllWorkingDaysAsync(clinicId);

            if (clinicWorkingDays.Count == 0)
            {
                return OperationResult<List<SlotDto>>
                    .NotFound(GeneralErrors.NotFound("لا يوجد عمل للعيادة"));
            }

            var appointmentsDictionary = appointments.Where(x => x.Status != AppointmentStatusEnum.Cancelled).ToDictionary(x => x.StartTime, x => x);

            var clinicMerged = ClinicFlow.Domain.Common.WorkingScheduleInterval.ToMergedIntervals(
                ClinicFlow.Domain.Common.WorkingScheduleInterval.FromClinicWorkingDays(clinicWorkingDays));
            var doctorMerged = ClinicFlow.Domain.Common.WorkingScheduleInterval.ToMergedIntervals(
                ClinicFlow.Domain.Common.WorkingScheduleInterval.FromDoctorSchedules(doctorSchedules));

            var rawSlots = ClinicFlow.Domain.Common.WorkingScheduleInterval.GetSlotsForDay(
                clinicMerged,
                doctorMerged,
                request.appointmentDate.DayOfWeek,
                clinic.AppointmentDurationInMinutes);

            List<SlotDto> slots = rawSlots.Select(s =>
            {
                bool hasAppointment = appointmentsDictionary.TryGetValue(s.StartTime, out var appointment);
                return new SlotDto
                {
                    AppointmentDate = request.appointmentDate,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    Status = GetSlotStatus(request.appointmentDate, s.StartTime, hasAppointment ? appointment!.Status : null)
                };
            }).ToList();

            return OperationResult<List<SlotDto>>.Success(slots);
        }

        private SlotStatus GetSlotStatus(DateOnly date, TimeOnly time, AppointmentStatusEnum? status)
        {
            if (status is AppointmentStatusEnum.Scheduled or AppointmentStatusEnum.CheckedIn or AppointmentStatusEnum.InProgress or AppointmentStatusEnum.Completed)
            {
                return SlotStatus.Booked;
            }

            if (DateTime.Now >= date.ToDateTime(time))
            {
                return SlotStatus.Unavailable;
            }

            return SlotStatus.Available;
        }

        public async Task<OperationResult<PagedResponse<GetAllAppointmentDtoResponse>>> GetAllAppointmentAsync(AppointmentSearchDtoRequest request)
        {
            var respons = await _appointmentQueryService.GetAllAppointmentAsync(request, _currentUserService.ClinicId!.Value);

            return  OperationResult<PagedResponse<GetAllAppointmentDtoResponse>>.Success(respons);
        }

        public async Task<OperationResult<GetAdminDashboardStatisticsDtoResponse>> GetAdminDashboardStatisticsAsync()
        {
            var clinicId = _currentUserService.ClinicId!.Value;
            var today = DateOnly.FromDateTime(DateTime.Now);

            var response = await _appointmentQueryService.GetAdminDashboardStatisticsAsync(clinicId, today);


            return OperationResult<GetAdminDashboardStatisticsDtoResponse>.Success(response);
        }

        public async Task<OperationResult<bool>> UpdateAppointmentStatusAsync(int appointmentId, AppointmentStatusEnum status)
        {
            var appointment = await _appointmentRepository.GetAppointmentByIdAsync(appointmentId, _currentUserService.ClinicId!.Value,true);

            if(appointment == null)
            {
                return OperationResult<bool>.NotFound(GeneralErrors.NotFound("لايوجد موعد"));
            }

            var Patient = await _patientRepository.GetPatientByIdAsync(appointment.PatientId, _currentUserService.ClinicId!.Value);

            if (Patient == null)
            {
                return OperationResult<bool>.NotFound(GeneralErrors.NotFound("المريض غير موجود في هذة العيادة"));
            }

            if (!IsStatusauthoritative(appointment.Status, status))
            {
                return OperationResult<bool>.BadRequest(GeneralErrors.BadRequest("الحاله غير صحيحة"));
            }

            if (status == AppointmentStatusEnum.CheckedIn)
            {
                var result = await CreateInvoiceAndPayment<bool>(appointment.DoctorId, appointment);

                if (!result.IsSuccess)
                {
                    return result;
                }
            }

            

            appointment.Status = status;

            await _unitOfWork.SaveChangesAsync();

            try
            {
                if (status == AppointmentStatusEnum.Cancelled)
                {
                    await _appointmentQueryService.SendAppointmentCancelledAsync(new NotificationAppointmentPatientInfoDto
                    {
                        PatientEmail = Patient.Person.Email ?? "",
                        PatientName = $"{Patient.Person.FirstName} {Patient.Person.LastName}",
                        AppointmentDate = appointment.AppointmentDate,
                        AppointmentTime = appointment.StartTime
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send appointment booked email for appointment {AppointmentId}", appointment.Id);
            }


            return OperationResult<bool>.Success(true);

        }

        private bool IsStatusauthoritative(AppointmentStatusEnum oldStatus, AppointmentStatusEnum newStatus)
        {
            switch(newStatus)
            {
                case AppointmentStatusEnum.CheckedIn:
                    return oldStatus == AppointmentStatusEnum.Scheduled;
                case AppointmentStatusEnum.InProgress:
                    return oldStatus == AppointmentStatusEnum.CheckedIn;               
                case AppointmentStatusEnum.Cancelled:
                    return oldStatus == AppointmentStatusEnum.Scheduled;
                case AppointmentStatusEnum.NoShow:
                    return oldStatus == AppointmentStatusEnum.Scheduled;
                case AppointmentStatusEnum.Completed:
                    return oldStatus == AppointmentStatusEnum.InProgress;
                default: return false;

            }
        }

        public async Task<OperationResult<GetAppointmentDashboardDtoResponse>> GetAppointmentDashboardAsync(DateOnly date)
        {
            var respons = await _appointmentQueryService.GetAppointmentDashboardAsync(date, _currentUserService.ClinicId!.Value);

            return OperationResult<GetAppointmentDashboardDtoResponse>.Success(respons);
        }

        public async Task<OperationResult<GetAppointmentDashboardDtoResponse>> GetDoctorAppointmentDashboardAsync(int doctorId, DateOnly date)
        {
            if (date < DateOnly.FromDateTime(DateTime.Now))
            {
                return OperationResult<GetAppointmentDashboardDtoResponse>.BadRequest(
                    GeneralErrors.BadRequest("لا يمكن عرض لوحة المواعيد لتاريخ سابق لليوم")
                );
            }

            var respons = await _appointmentQueryService.GetDoctorAppointmentDashboardAsync(doctorId, date, _currentUserService.ClinicId!.Value);

            return OperationResult<GetAppointmentDashboardDtoResponse>.Success(respons);
        }


    }
}
