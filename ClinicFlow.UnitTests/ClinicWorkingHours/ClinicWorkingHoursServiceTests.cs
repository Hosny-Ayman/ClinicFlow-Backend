using ClinicFlow.Application.Common.DTOs;
using ClinicFlow.Application.Common.Interfaces;
using ClinicFlow.Application.Common.Responses;
using ClinicFlow.Application.Features.ClinicWorkingHours;
using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Interfaces;
using ClinicFlow.UnitTests.Common.Builders;
using ClinicFlow.UnitTests.Common.Mocks;
using Moq;

namespace ClinicFlow.UnitTests.ClinicWorkingHours
{
    public class ClinicWorkingHoursServiceTests
    {
        private const int ClinicId = 10;

        private static ClinicWorkingHoursService CreateService(
            Mock<IClinicWorkingHourRepository>? workingHourRepo = null,
            Mock<IClinicRepository>? clinicRepo = null,
            Mock<IAppointmentRepository>? appointmentRepo = null,
            Mock<IUnitOfWork>? unitOfWork = null,
            Mock<ICurrentUserService>? currentUserService = null)
        {
            var userMock = currentUserService ?? CommonMocks.CurrentUserService();
            userMock.Setup(c => c.ClinicId).Returns(ClinicId);

            var clinicRepoMock = clinicRepo ?? ClinicWorkingHoursMocks.ClinicRepository();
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

            var apptRepoMock = appointmentRepo ?? ClinicWorkingHoursMocks.AppointmentRepository();
            if (appointmentRepo == null)
            {
                apptRepoMock.Setup(a => a.GetFutureActiveClinicAppointmentsAsync(ClinicId, It.IsAny<DateOnly>()))
                    .ReturnsAsync(new List<Appointment>());
            }

            return new ClinicWorkingHoursService(
                (workingHourRepo ?? ClinicWorkingHoursMocks.ClinicWorkingHourRepository()).Object,
                clinicRepoMock.Object,
                apptRepoMock.Object,
                (unitOfWork ?? CommonMocks.UnitOfWork()).Object,
                userMock.Object);
        }

        #region CREATE TESTS

        [Fact]
        public async Task CreateWorkingHoursAndDaysAsync_WhenValid_ShouldSetClinicIdCreateSevenDaysAndSave()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            var clinicRepo = ClinicWorkingHoursMocks.ClinicRepository();
            var clinic = new Clinic { Id = ClinicId, Name = "C", Phone = "1", Email = "e", Address = "a", AppointmentDurationInMinutes = 15 };

            workingHourRepo.Setup(r => r.HasAnyWorkingDaysAsync(ClinicId)).ReturnsAsync(false);
            clinicRepo.Setup(r => r.GetClinicByIdAsync(ClinicId, true)).ReturnsAsync(clinic);
            workingHourRepo.Setup(r => r.AddWorkingDaysAsync(It.IsAny<List<ClinicWorkingDay>>())).Returns(Task.CompletedTask);
            unitOfWork.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = ClinicWorkingHoursBuilder.CreateRequest(durationMinutes: 30);
            var service = CreateService(workingHourRepo, clinicRepo, unitOfWork: unitOfWork);

            // Act
            var result = await service.CreateWorkingHoursAndDaysAsync(request);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(OperationStatus.Success, result.Status);
            Assert.Equal(30, clinic.AppointmentDurationInMinutes);
            workingHourRepo.Verify(r => r.AddWorkingDaysAsync(
                It.Is<List<ClinicWorkingDay>>(list => list.Count == 7 && list.All(item => item.ClinicId == ClinicId))), Times.Once);
            unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task CreateWorkingHoursAndDaysAsync_WhenAlreadyConfigured_ShouldReturnConflict()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            workingHourRepo.Setup(r => r.HasAnyWorkingDaysAsync(ClinicId)).ReturnsAsync(true);

            var request = ClinicWorkingHoursBuilder.CreateRequest();
            var service = CreateService(workingHourRepo, unitOfWork: unitOfWork);

            // Act
            var result = await service.CreateWorkingHoursAndDaysAsync(request);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.Conflict, result.Status);
            unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        #endregion

        #region GET TESTS

        [Fact]
        public async Task GetAllWorkingHoursAndDaysAsync_WhenDataExists_ShouldReturnMappedDaysAndDuration()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var existingEntities = ClinicWorkingHoursBuilder.CreateEntitiesList(ClinicId);
            workingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, false)).ReturnsAsync(existingEntities);

            var service = CreateService(workingHourRepo);

            // Act
            var result = await service.GetAllWorkingHoursAndDaysAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Equal(30, result.Data.AppointmentDurationInMinutes);
            Assert.Equal(existingEntities.Count, result.Data.Days.Count);
        }

        #endregion

        #region UPDATE TESTS

        [Fact]
        public async Task UpdateWorkingHoursAndDaysAsync_WhenNoExistingHoursFound_ShouldReturnNotFound()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            workingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, true)).ReturnsAsync(new List<ClinicWorkingDay>());

            var request = ClinicWorkingHoursBuilder.CreateUpdateRequest();
            var service = CreateService(workingHourRepo, unitOfWork: unitOfWork);

            // Act
            var result = await service.UpdateWorkingHoursAndDaysAsync(request);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.NotFound, result.Status);
            unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateWorkingHoursAndDaysAsync_WhenValidRequest_ShouldUpdateDaysAndSave()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var unitOfWork = CommonMocks.UnitOfWork();
            var existingEntities = ClinicWorkingHoursBuilder.CreateEntitiesList(ClinicId);
            workingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, true)).ReturnsAsync(existingEntities);
            workingHourRepo.Setup(r => r.AddWorkingDaysAsync(It.IsAny<List<ClinicWorkingDay>>())).Returns(Task.CompletedTask);
            unitOfWork.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = ClinicWorkingHoursBuilder.CreateUpdateRequest();
            var service = CreateService(workingHourRepo, unitOfWork: unitOfWork);

            // Act
            var result = await service.UpdateWorkingHoursAndDaysAsync(request);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(OperationStatus.Success, result.Status);
            Assert.Equal(ScheduleTypeEnum.Custom, existingEntities[0].ScheduleType);
            Assert.Single(existingEntities[0].Periods);
            workingHourRepo.Verify(r => r.AddWorkingDaysAsync(It.Is<List<ClinicWorkingDay>>(l => l.Count == 1)), Times.Once);
            unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdateWorkingHoursAndDaysAsync_WhenFutureScheduledAppointmentOutsideNewHours_ShouldReturnConflict()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var appointmentRepo = ClinicWorkingHoursMocks.AppointmentRepository();
            var unitOfWork = CommonMocks.UnitOfWork();

            var existingEntities = ClinicWorkingHoursBuilder.CreateFullOpenWeek(ClinicId, new TimeOnly(9, 0), new TimeOnly(17, 0));
            workingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, true)).ReturnsAsync(existingEntities);

            var futureDate = DateOnly.FromDateTime(DateTime.Now.AddDays(3));
            appointmentRepo.Setup(a => a.GetFutureActiveClinicAppointmentsAsync(ClinicId, It.IsAny<DateOnly>()))
                .ReturnsAsync(new List<Appointment>
                {
                    new()
                    {
                        Id = 99,
                        ClinicId = ClinicId,
                        AppointmentDate = futureDate,
                        StartTime = new TimeOnly(14, 0),
                        EndTime = new TimeOnly(14, 30),
                        Status = AppointmentStatusEnum.Scheduled
                    }
                });

            var request = ClinicWorkingHoursBuilder.CreateUpdateRequest(days: new List<ClinicWorkingDayDtoRequest>
            {
                new()
                {
                    Day = futureDate.DayOfWeek,
                    ScheduleType = ScheduleTypeEnum.Closed,
                    Periods = new List<ClinicWorkingPeriodDtoRequest>()
                }
            });

            var service = CreateService(workingHourRepo, appointmentRepo: appointmentRepo, unitOfWork: unitOfWork);

            // Act
            var result = await service.UpdateWorkingHoursAndDaysAsync(request);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.Conflict, result.Status);
            unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateWorkingHoursAndDaysAsync_WhenOvernightOverlapsExistingUnchangedNextDay_ShouldReturnBadRequest()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var unitOfWork = CommonMocks.UnitOfWork();

            var existingEntities = ClinicWorkingHoursBuilder.CreateFullOpenWeek(ClinicId, new TimeOnly(1, 0), new TimeOnly(9, 0));
            workingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, true)).ReturnsAsync(existingEntities);

            var request = ClinicWorkingHoursBuilder.CreateUpdateRequest(days: new List<ClinicWorkingDayDtoRequest>
            {
                new()
                {
                    Day = DayOfWeek.Monday,
                    ScheduleType = ScheduleTypeEnum.Custom,
                    Periods = new List<ClinicWorkingPeriodDtoRequest>
                    {
                        new() { OpenTime = new TimeOnly(22, 0), CloseTime = new TimeOnly(2, 0), EndDayOffset = 1 }
                    }
                }
            });

            var service = CreateService(workingHourRepo, unitOfWork: unitOfWork);

            // Act
            var result = await service.UpdateWorkingHoursAndDaysAsync(request);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OperationStatus.BadRequest, result.Status);
            unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateWorkingHoursAndDaysAsync_WhenOpen24Hours_ShouldClearPeriodsAndUpdateClinicDuration()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var clinicRepo = ClinicWorkingHoursMocks.ClinicRepository();
            var unitOfWork = CommonMocks.UnitOfWork();

            var clinic = new Clinic
            {
                Id = ClinicId,
                Name = "Clinic",
                Phone = "01000000000",
                Email = "c@test.com",
                Address = "Addr",
                AppointmentDurationInMinutes = 30
            };
            var existingEntities = ClinicWorkingHoursBuilder.CreateFullOpenWeek(ClinicId, new TimeOnly(9, 0), new TimeOnly(17, 0));
            workingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, true)).ReturnsAsync(existingEntities);
            clinicRepo.Setup(r => r.GetClinicByIdAsync(ClinicId, true)).ReturnsAsync(clinic);
            unitOfWork.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = ClinicWorkingHoursBuilder.CreateUpdateRequest(
                durationMinutes: 45,
                days: new List<ClinicWorkingDayDtoRequest>
                {
                    new()
                    {
                        Day = DayOfWeek.Sunday,
                        ScheduleType = ScheduleTypeEnum.Open24Hours,
                        Periods = new List<ClinicWorkingPeriodDtoRequest>()
                    }
                });

            var service = CreateService(workingHourRepo, clinicRepo, unitOfWork: unitOfWork);

            // Act
            var result = await service.UpdateWorkingHoursAndDaysAsync(request);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(45, clinic.AppointmentDurationInMinutes);
            var sunday = existingEntities.First(d => d.Day == DayOfWeek.Sunday);
            Assert.Equal(ScheduleTypeEnum.Open24Hours, sunday.ScheduleType);
            Assert.Empty(sunday.Periods);
            unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        #endregion

        #region AVAILABILITY CHECK TESTS

        [Fact]
        public async Task IsTheClinicOpenAtThisAppointmentInsideProject_WhenAppointmentInOvernightSpillover_ShouldReturnTrue()
        {
            // Arrange
            var workingHourRepo = ClinicWorkingHoursMocks.ClinicWorkingHourRepository();
            var days = new List<ClinicWorkingDay>
            {
                new()
                {
                    Id = 1,
                    ClinicId = ClinicId,
                    Day = DayOfWeek.Monday,
                    ScheduleType = ScheduleTypeEnum.Custom,
                    Periods = new List<ClinicWorkingPeriod>
                    {
                        new() { OpenTime = new TimeOnly(22, 0), CloseTime = new TimeOnly(2, 0), EndDayOffset = 1 }
                    }
                }
            };
            workingHourRepo.Setup(r => r.GetAllWorkingDaysAsync(ClinicId, false)).ReturnsAsync(days);

            var service = CreateService(workingHourRepo);

            // Act
            var isOpen = await service.IsTheClinicOpenAtThisAppointmentInsideProject(new Bookappointment
            {
                Day = DayOfWeek.Tuesday,
                StartTime = new TimeOnly(1, 0)
            });

            // Assert
            Assert.True(isOpen);
        }

        #endregion
    }
}
