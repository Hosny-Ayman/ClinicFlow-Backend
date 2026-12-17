using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Interfaces;
using Moq;

namespace ClinicFlow.UnitTests.Common.Mocks
{
    public static class DoctorScheduleMocks
    {
        public static Mock<IDoctorScheduleRepository> DoctorScheduleRepository() => new Mock<IDoctorScheduleRepository>();

        public static Mock<IDoctorRepository> DoctorRepository() => new Mock<IDoctorRepository>();

        public static Mock<IClinicWorkingHourRepository> ClinicWorkingHourRepository()
        {
            var mock = new Mock<IClinicWorkingHourRepository>();
            mock.Setup(r => r.GetAllWorkingDaysAsync(It.IsAny<int>(), It.IsAny<bool>()))
                .ReturnsAsync(new List<ClinicWorkingDay>());
            return mock;
        }

        public static Mock<IClinicRepository> ClinicRepository() => new Mock<IClinicRepository>();

        public static Mock<IAppointmentRepository> AppointmentRepository() => new Mock<IAppointmentRepository>();
    }
}
