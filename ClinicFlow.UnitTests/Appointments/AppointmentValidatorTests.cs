using ClinicFlow.Application.Features.Appointments.AppointmentValidators;
using ClinicFlow.Application.Features.Appointments.DTOs;
using ClinicFlow.Application.Features.Appointments.DTOs.Requests;
using ClinicFlow.Domain.Enums;
using Xunit;

namespace ClinicFlow.UnitTests.Appointments
{
    public class AppointmentValidatorTests
    {
        #region CREATE AND EDIT APPOINTMENT VALIDATOR TESTS

        [Fact]
        public void CreateAndEditAppointmentValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new CreateAndEditAppointmentDtoValidator();
            var dto = new CreateAndEditAppointmentDto
            {
                PatientId = 1,
                DoctorId = 2,
                AppointmentDate = new DateOnly(2026, 5, 1),
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(10, 30),
                Status = AppointmentStatusEnum.Scheduled
            };

            // Act
            var result = validator.Validate(dto);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateAndEditAppointmentValidator_WhenEndTimeNotAfterStartTime_ShouldFail()
        {
            // Arrange
            var validator = new CreateAndEditAppointmentDtoValidator();
            var dto = new CreateAndEditAppointmentDto
            {
                PatientId = 1,
                DoctorId = 2,
                AppointmentDate = new DateOnly(2026, 5, 1),
                StartTime = new TimeOnly(10, 30),
                EndTime = new TimeOnly(10, 30),
                Status = AppointmentStatusEnum.Scheduled
            };

            // Act
            var result = validator.Validate(dto);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(dto.EndTime));
        }

        [Fact]
        public void CreateAndEditAppointmentValidator_WhenPatientIdOrDoctorIdMissing_ShouldFail()
        {
            // Arrange
            var validator = new CreateAndEditAppointmentDtoValidator();
            var dto = new CreateAndEditAppointmentDto
            {
                PatientId = 0,
                DoctorId = 0,
                AppointmentDate = new DateOnly(2026, 5, 1),
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(10, 30),
                Status = AppointmentStatusEnum.Scheduled
            };

            // Act
            var result = validator.Validate(dto);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(dto.PatientId));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(dto.DoctorId));
        }

        #endregion

        #region DOCTOR AVAILABLE SLOTS VALIDATOR TESTS

        [Fact]
        public void DoctorAvailableSlotsValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new DoctorAvailableSlotsDtoRequestValidator();
            var dto = new DoctorAvailableSlotsDtoRequest
            {
                doctorId = 1,
                appointmentDate = new DateOnly(2026, 5, 1)
            };

            // Act
            var result = validator.Validate(dto);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void DoctorAvailableSlotsValidator_WhenDoctorIdIsZero_ShouldFail()
        {
            // Arrange
            var validator = new DoctorAvailableSlotsDtoRequestValidator();
            var dto = new DoctorAvailableSlotsDtoRequest
            {
                doctorId = 0,
                appointmentDate = new DateOnly(2026, 5, 1)
            };

            // Act
            var result = validator.Validate(dto);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(dto.doctorId));
        }

        #endregion
    }
}
