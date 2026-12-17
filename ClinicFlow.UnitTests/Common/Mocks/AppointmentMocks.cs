using ClinicFlow.Application.Common.Interfaces;
using ClinicFlow.Application.Features.ClinicWorkingHours;
using ClinicFlow.Application.Features.DoctorSchedules;
using ClinicFlow.Application.Features.DoctorVacations;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Interfaces;
using ClinicFlow.UnitTests.Common.Builders;
using Moq;

namespace ClinicFlow.UnitTests.Common.Mocks
{
    public class AppointmentMocks
    {
        public static Mock<IAppointmentRepository> AppointmentRepository() => new Mock<IAppointmentRepository>();

        public static Mock<IPatientRepository> PatientRepository()
        {
            var mock = new Mock<IPatientRepository>();
            mock.Setup(p => p.GetPatientByIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>()))
                .ReturnsAsync((int patientId, int clinicId, bool _) => PatientBuilder.CreatePatientEntity(patientId, clinicId));
            return mock;
        }

        public static Mock<IDoctorRepository> DoctorRepository() => new Mock<IDoctorRepository>();

        public static Mock<IClinicRepository> ClinicRepository()
        {
            var mock = new Mock<IClinicRepository>();
            mock.Setup(c => c.GetClinicByIdAsync(It.IsAny<int>(), It.IsAny<bool>()))
                .ReturnsAsync((int clinicId, bool _) => new Clinic
                {
                    Id = clinicId,
                    Name = "Test Clinic",
                    Phone = "01000000000",
                    Email = "clinic@test.com",
                    Address = "Test Address",
                    AppointmentDurationInMinutes = 30
                });
            return mock;
        }

        public static Mock<IDoctorScheduleRepository> DoctorScheduleRepository() => new Mock<IDoctorScheduleRepository>();

        public static Mock<IDoctorVacationRepository> DoctorVacationRepository() => new Mock<IDoctorVacationRepository>();

        public static Mock<IClinicWorkingHourRepository> ClinicWorkingHourRepository()
        {
            var mock = new Mock<IClinicWorkingHourRepository>();
            mock.Setup(c => c.GetAllWorkingDaysAsync(It.IsAny<int>(), It.IsAny<bool>()))
                .ReturnsAsync((int clinicId, bool _) => ClinicWorkingHoursBuilder.CreateFullOpenWeek(
                    clinicId,
                    new TimeOnly(8, 0),
                    new TimeOnly(20, 0),
                    0));
            return mock;
        }

        public static Mock<IInvoiceRepository> InvoiceRepository() => new Mock<IInvoiceRepository>();
        public static Mock<IPaymentRepository> PaymentRepository() => new Mock<IPaymentRepository>();
        public static Mock<IAppointmentQueryService> AppointmentQueryService() => new Mock<IAppointmentQueryService>();

        public static Mock<IClinicWorkingHoursService> ClinicWorkingHoursService() => new Mock<IClinicWorkingHoursService>();
        public static Mock<IDoctorScheduleService> DoctorScheduleService() => new Mock<IDoctorScheduleService>();
        public static Mock<IDoctorVacationService> DoctorVacationService() => new Mock<IDoctorVacationService>();
    }
}
