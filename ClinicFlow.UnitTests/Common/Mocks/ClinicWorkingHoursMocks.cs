using ClinicFlow.Domain.Interfaces;
using Moq;

namespace ClinicFlow.UnitTests.Common.Mocks
{
    public static class ClinicWorkingHoursMocks
    {
        public static Mock<IClinicWorkingHourRepository> ClinicWorkingHourRepository()
            => new Mock<IClinicWorkingHourRepository>();

        public static Mock<IClinicRepository> ClinicRepository()
            => new Mock<IClinicRepository>();

        public static Mock<IAppointmentRepository> AppointmentRepository()
            => new Mock<IAppointmentRepository>();
    }
}
