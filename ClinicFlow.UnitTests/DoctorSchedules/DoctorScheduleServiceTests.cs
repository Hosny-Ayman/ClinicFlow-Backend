using ClinicFlow.Application.Common.Interfaces;
using ClinicFlow.Application.Common.Responses;
using ClinicFlow.Application.Features.DoctorSchedules;
using ClinicFlow.Application.Features.DoctorSchedules.DTOs.Requests;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Interfaces;
using ClinicFlow.UnitTests.Common.Builders;
using ClinicFlow.UnitTests.Common.Mocks;
using Moq;

namespace ClinicFlow.UnitTests.DoctorSchedules
{
    public class DoctorScheduleServiceTests
    {
        private const int ClinicId = 10;

        private static DoctorScheduleService CreateService(
            Mock<IDoctorScheduleRepository>? doctorScheduleRepo = null,
            Mock<IClinicWorkingHourRepository>? clinicWorkingHourRepo = null,
            Mock<IClinicRepository>? clinicRepo = null,
            Mock<IAppointmentRepository>? appointmentRepo = null,
            Mock<IUnitOfWork>? unitOfWork = null,
            Mock<ICurrentUserService>? currentUserService = null,
            Mock<IDoctorRepository>? doctorRepo = null)
        {
            var userMock = currentUserService ?? CommonMocks.CurrentUserService();
            userMock.Setup(c => c.ClinicId).Returns(ClinicId);

            var clinicWorkingMock = clinicWorkingHourRepo ?? DoctorScheduleMocks.ClinicWorkingHourRepository();
            if (clinicWorkingHourRepo == null)
            {
                clinicWorkingMock.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, false))
                    .ReturnsAsync(ClinicWorkingHoursBuilder.CreateFullOpenWeek(
                        ClinicId, new TimeOnly(8, 0), new TimeOnly(20, 0), 0));
            }

            var clinicRepoMock = clinicRepo ?? DoctorScheduleMocks.ClinicRepository();
            if (clinicRepo == null)
            {
                clinicRepoMock.Setup(c => c.GetClinicByIdAsync(ClinicId, It.IsAny<bool>()))
                    .ReturnsAsync(new Clinic
                    {
                        Id = ClinicId,
                        Name = "Clinic",
                        Phone = "01000000000",
                        Email = "c@test.com",
                        Address = "Addr",
                        AppointmentDurationInMinutes = 30
                    });
            }

            var apptRepoMock = appointmentRepo ?? DoctorScheduleMocks.AppointmentRepository();
            if (appointmentRepo == null)
            {
                apptRepoMock.Setup(a => a.GetFutureActiveDoctorAppointmentsAsync(ClinicId, It.IsAny<int>(), It.IsAny<DateOnly>()))
                    .ReturnsAsync(new List<Appointment>());
            }

            return new DoctorScheduleService(
                (doctorScheduleRepo ?? DoctorScheduleMocks.DoctorScheduleRepository()).Object,
                clinicWorkingMock.Object,
                clinicRepoMock.Object,
                apptRepoMock.Object,
                (unitOfWork ?? CommonMocks.UnitOfWork()).Object,
                userMock.Object,
                (doctorRepo ?? DoctorScheduleMocks.DoctorRepository()).Object);
        }

        #region CREATE DEFAULT TESTS

        [Fact]
        public async Task AddDoctorSchedulesInsideProjectAsync_ShouldAddSevenDaysSchedule()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var clinicWorkingHourRepo = DoctorScheduleMocks.ClinicWorkingHourRepository();
            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);

            clinicWorkingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, false))
                .ReturnsAsync(new List<ClinicWorkingDay>());
            doctorScheduleRepo.Setup(repo => repo.AddDoctorSchedulesAsync(It.IsAny<List<DoctorSchedule>>()))
                .Returns(Task.CompletedTask);

            var service = CreateService(doctorScheduleRepo, clinicWorkingHourRepo);

            // Act
            await service.AddDoctorSchedulesInsideProjectAsync(doctor);

            // Assert
            doctorScheduleRepo.Verify(repo => repo.AddDoctorSchedulesAsync(
                It.Is<List<DoctorSchedule>>(schedules => schedules.Count == 7)), Times.Once);
        }

        [Fact]
        public async Task AddDoctorSchedulesInsideProjectAsync_WhenClinicHoursExist_ShouldMirrorClinicHours()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var clinicWorkingHourRepo = DoctorScheduleMocks.ClinicWorkingHourRepository();
            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);

            var clinicDays = new List<ClinicWorkingDay>
            {
                new() { Day = DayOfWeek.Sunday, ScheduleType = ScheduleTypeEnum.Closed },
                new() { Day = DayOfWeek.Monday, ScheduleType = ScheduleTypeEnum.Open24Hours },
                new()
                {
                    Day = DayOfWeek.Tuesday,
                    ScheduleType = ScheduleTypeEnum.Custom,
                    Periods = new List<ClinicWorkingPeriod>
                    {
                        new() { OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(17, 0), EndDayOffset = 0 }
                    }
                }
            };
            clinicWorkingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, false)).ReturnsAsync(clinicDays);

            List<DoctorSchedule>? captured = null;
            doctorScheduleRepo.Setup(repo => repo.AddDoctorSchedulesAsync(It.IsAny<List<DoctorSchedule>>()))
                .Callback<List<DoctorSchedule>>(list => captured = list)
                .Returns(Task.CompletedTask);

            var service = CreateService(doctorScheduleRepo, clinicWorkingHourRepo);

            // Act
            await service.AddDoctorSchedulesInsideProjectAsync(doctor);

            // Assert
            Assert.NotNull(captured);
            Assert.Equal(7, captured.Count);
            Assert.False(captured.First(x => x.DayOfWeek == DayOfWeek.Sunday).IsAvailable);
            Assert.True(captured.First(x => x.DayOfWeek == DayOfWeek.Monday).Is24Hours);
            Assert.Single(captured.First(x => x.DayOfWeek == DayOfWeek.Tuesday).Periods);
        }

        #endregion

        #region GET TESTS

        [Fact]
        public async Task GetAllDoctorSchedulesAsync_WhenDoctorNotFound_ShouldReturnNotFound()
        {
            // Arrange
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync((int?)null);

            var service = CreateService(doctorRepo: doctorRepo);

            // Act
            var result = await service.GetAllDoctorSchedulesAsync(1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.NotFound, result.Status);
        }

        [Fact]
        public async Task GetAllDoctorSchedulesAsync_WhenDoctorExists_ShouldReturnMappedSchedules()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            int expectedDoctorId = 5;

            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync(expectedDoctorId);

            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);
            var schedules = DoctorScheduleBuilder.CreateDoctorSchedules(doctor);
            doctorScheduleRepo.Setup(repo => repo.GetAllDoctorSchedulesAsync(expectedDoctorId, ClinicId, false))
                .ReturnsAsync(schedules);

            var service = CreateService(doctorScheduleRepo, doctorRepo: doctorRepo);

            // Act
            var result = await service.GetAllDoctorSchedulesAsync(1);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Equal(schedules.Count, result.Data.Count);
        }

        #endregion

        #region UPDATE TESTS

        [Fact]
        public async Task UpdateSchedulesInsideProjectAsync_WhenDoctorNotFound_ShouldReturnNotFound()
        {
            // Arrange
            var unitOfWork = CommonMocks.UnitOfWork();
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync((int?)null);

            var request = DoctorScheduleBuilder.CreateUpdateRequests();
            var service = CreateService(unitOfWork: unitOfWork, doctorRepo: doctorRepo);

            // Act
            var result = await service.UpdateSchedulesInsideProjectAsync(request, 1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.NotFound, result.Status);
            unitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateSchedulesInsideProjectAsync_WhenDoctorExistsAndWithinClinicHours_ShouldUpdateAndSave()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            int expectedDoctorId = 5;

            var request = DoctorScheduleBuilder.CreateUpdateRequests();
            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);
            var existingSchedules = DoctorScheduleBuilder.CreateDoctorSchedules(doctor);

            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync(expectedDoctorId);
            doctorScheduleRepo.Setup(repo => repo.GetAllDoctorSchedulesAsync(expectedDoctorId, ClinicId, true))
                .ReturnsAsync(existingSchedules);
            unitOfWork.Setup(uow => uow.SaveChangesAsync()).ReturnsAsync(1);

            var service = CreateService(doctorScheduleRepo, unitOfWork: unitOfWork, doctorRepo: doctorRepo);

            // Act
            var result = await service.UpdateSchedulesInsideProjectAsync(request, 1);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(OperationStatus.Success, result.Status);
            unitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdateSchedulesInsideProjectAsync_WhenOutsideClinicHours_ShouldReturnBadRequest()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var clinicWorkingHourRepo = DoctorScheduleMocks.ClinicWorkingHourRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            int expectedDoctorId = 5;

            var clinicWeek = ClinicWorkingHoursBuilder.CreateFullOpenWeek(ClinicId, new TimeOnly(9, 0), new TimeOnly(17, 0));
            clinicWorkingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, false)).ReturnsAsync(clinicWeek);

            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);
            var existingSchedules = DoctorScheduleBuilder.CreateDoctorSchedules(doctor);

            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync(expectedDoctorId);
            doctorScheduleRepo.Setup(repo => repo.GetAllDoctorSchedulesAsync(expectedDoctorId, ClinicId, true))
                .ReturnsAsync(existingSchedules);

            var request = new List<UpdateAndGetDoctorScheduleDtoRequest>
            {
                new()
                {
                    DayOfWeek = DayOfWeek.Monday,
                    IsAvailable = true,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriodDto>
                    {
                        new() { StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(18, 0), EndDayOffset = 0 }
                    }
                }
            };

            var service = CreateService(doctorScheduleRepo, clinicWorkingHourRepo, unitOfWork: unitOfWork, doctorRepo: doctorRepo);

            // Act
            var result = await service.UpdateSchedulesInsideProjectAsync(request, 1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.BadRequest, result.Status);
            unitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateSchedulesInsideProjectAsync_WhenFutureAppointmentConflicts_ShouldReturnConflict()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var appointmentRepo = DoctorScheduleMocks.AppointmentRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            int expectedDoctorId = 5;

            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);
            var existingSchedules = DoctorScheduleBuilder.CreateDoctorSchedules(doctor);
            var futureDate = DateOnly.FromDateTime(DateTime.Now.AddDays(2));

            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync(expectedDoctorId);
            doctorScheduleRepo.Setup(repo => repo.GetAllDoctorSchedulesAsync(expectedDoctorId, ClinicId, true))
                .ReturnsAsync(existingSchedules);
            appointmentRepo.Setup(a => a.GetFutureActiveDoctorAppointmentsAsync(ClinicId, expectedDoctorId, It.IsAny<DateOnly>()))
                .ReturnsAsync(new List<Appointment>
                {
                    new()
                    {
                        Id = 55,
                        ClinicId = ClinicId,
                        DoctorId = expectedDoctorId,
                        AppointmentDate = futureDate,
                        StartTime = new TimeOnly(11, 0),
                        EndTime = new TimeOnly(11, 30),
                        Status = AppointmentStatusEnum.Scheduled
                    }
                });

            var request = new List<UpdateAndGetDoctorScheduleDtoRequest>
            {
                new()
                {
                    DayOfWeek = futureDate.DayOfWeek,
                    IsAvailable = false,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriodDto>()
                }
            };

            var service = CreateService(doctorScheduleRepo, appointmentRepo: appointmentRepo, unitOfWork: unitOfWork, doctorRepo: doctorRepo);

            // Act
            var result = await service.UpdateSchedulesInsideProjectAsync(request, 1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.Conflict, result.Status);
            unitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateSchedulesInsideProjectAsync_WhenDoctorRequestsIs24HoursOnNon24HourClinicDay_ShouldReturnBadRequest()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var clinicWorkingHourRepo = DoctorScheduleMocks.ClinicWorkingHourRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            int expectedDoctorId = 5;

            var clinicWeek = ClinicWorkingHoursBuilder.CreateFullOpenWeek(ClinicId, new TimeOnly(9, 0), new TimeOnly(17, 0));
            clinicWorkingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, false)).ReturnsAsync(clinicWeek);

            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);
            var existingSchedules = DoctorScheduleBuilder.CreateDoctorSchedules(doctor);
            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync(expectedDoctorId);
            doctorScheduleRepo.Setup(repo => repo.GetAllDoctorSchedulesAsync(expectedDoctorId, ClinicId, true))
                .ReturnsAsync(existingSchedules);

            var request = new List<UpdateAndGetDoctorScheduleDtoRequest>
            {
                new()
                {
                    DayOfWeek = DayOfWeek.Monday,
                    IsAvailable = true,
                    Is24Hours = true,
                    Periods = new List<DoctorSchedulePeriodDto>()
                }
            };

            var service = CreateService(doctorScheduleRepo, clinicWorkingHourRepo, unitOfWork: unitOfWork, doctorRepo: doctorRepo);

            // Act
            var result = await service.UpdateSchedulesInsideProjectAsync(request, 1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.BadRequest, result.Status);
            unitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateSchedulesInsideProjectAsync_WhenFutureCheckedInAppointmentConflicts_ShouldReturnConflict()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            var appointmentRepo = DoctorScheduleMocks.AppointmentRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            var doctorRepo = DoctorScheduleMocks.DoctorRepository();
            int expectedDoctorId = 5;

            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);
            var existingSchedules = DoctorScheduleBuilder.CreateDoctorSchedules(doctor);
            var futureDate = DateOnly.FromDateTime(DateTime.Now.AddDays(1));

            doctorRepo.Setup(repo => repo.GetDoctorIdByUserId(1, ClinicId)).ReturnsAsync(expectedDoctorId);
            doctorScheduleRepo.Setup(repo => repo.GetAllDoctorSchedulesAsync(expectedDoctorId, ClinicId, true))
                .ReturnsAsync(existingSchedules);
            appointmentRepo.Setup(a => a.GetFutureActiveDoctorAppointmentsAsync(ClinicId, expectedDoctorId, It.IsAny<DateOnly>()))
                .ReturnsAsync(new List<Appointment>
                {
                    new()
                    {
                        Id = 56,
                        ClinicId = ClinicId,
                        DoctorId = expectedDoctorId,
                        AppointmentDate = futureDate,
                        StartTime = new TimeOnly(15, 0),
                        EndTime = new TimeOnly(15, 30),
                        Status = AppointmentStatusEnum.CheckedIn
                    }
                });

            var request = new List<UpdateAndGetDoctorScheduleDtoRequest>
            {
                new()
                {
                    DayOfWeek = futureDate.DayOfWeek,
                    IsAvailable = true,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriodDto>
                    {
                        new() { StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(13, 0), EndDayOffset = 0 }
                    }
                }
            };

            var service = CreateService(doctorScheduleRepo, appointmentRepo: appointmentRepo, unitOfWork: unitOfWork, doctorRepo: doctorRepo);

            // Act
            var result = await service.UpdateSchedulesInsideProjectAsync(request, 1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.Conflict, result.Status);
            unitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task IsDoctorScheduleAvailableAsync_WhenWithinAndOutsideSchedule_ShouldReturnExpectedResult()
        {
            // Arrange
            var doctorScheduleRepo = DoctorScheduleMocks.DoctorScheduleRepository();
            int doctorId = 5;
            var doctor = DoctorScheduleBuilder.CreateDoctor(ClinicId);
            var schedules = new List<DoctorSchedule>
            {
                new()
                {
                    DoctorId = doctorId,
                    DayOfWeek = DayOfWeek.Wednesday,
                    IsAvailable = true,
                    Is24Hours = false,
                    Periods = new List<DoctorSchedulePeriod>
                    {
                        new() { StartTime = new TimeOnly(22, 0), EndTime = new TimeOnly(2, 0), EndDayOffset = 1 }
                    }
                }
            };
            doctorScheduleRepo.Setup(r => r.GetAllDoctorSchedulesAsync(doctorId, ClinicId, false)).ReturnsAsync(schedules);

            var service = CreateService(doctorScheduleRepo);

            // Act
            var validOvernight = await service.IsDoctorScheduleAvailableAsync(DayOfWeek.Thursday, doctorId, new TimeOnly(1, 0));
            var outsideHours = await service.IsDoctorScheduleAvailableAsync(DayOfWeek.Wednesday, doctorId, new TimeOnly(12, 0));

            // Assert
            Assert.True(validOvernight);
            Assert.False(outsideHours);
        }

        #endregion
    }
}
