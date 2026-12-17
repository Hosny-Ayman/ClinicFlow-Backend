using ClinicFlow.Application.Features.Patients.DTOs.Requests;
using ClinicFlow.Application.Features.Patients.PatientValidators;
using ClinicFlow.Domain.Enums;
using Xunit;

namespace ClinicFlow.UnitTests.Patients
{
    public class PatientValidatorTests
    {
        #region CREATE PATIENT VALIDATOR TESTS

        [Fact]
        public void CreateValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new CreatePatientDtoRequestValidator();
            var request = new CreatePatientDtoRequest
            {
                FirstName = "Sara",
                LastName = "Ali",
                PhoneNumber = "01012345678",
                DateOfBirth = new DateOnly(1995, 5, 10),
                Gender = GenderEnum.Female
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateValidator_WhenDateOfBirthInFuture_ShouldFail()
        {
            // Arrange
            var validator = new CreatePatientDtoRequestValidator();
            var request = new CreatePatientDtoRequest
            {
                FirstName = "Sara",
                LastName = "Ali",
                PhoneNumber = "01012345678",
                DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                Gender = GenderEnum.Female
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.DateOfBirth));
        }

        [Fact]
        public void CreateValidator_WhenRequiredFieldsMissing_ShouldFail()
        {
            // Arrange
            var validator = new CreatePatientDtoRequestValidator();
            var request = new CreatePatientDtoRequest
            {
                FirstName = "",
                LastName = "",
                PhoneNumber = "",
                DateOfBirth = default,
                Gender = 0
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.FirstName));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.LastName));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.PhoneNumber));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.DateOfBirth));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Gender));
        }

        #endregion

        #region UPDATE PATIENT VALIDATOR TESTS

        [Fact]
        public void UpdateValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new UpdatePatientDtoRequestValidator();
            var request = new UpdatePatientDtoRequest
            {
                Id = 1,
                FirstName = "Sara",
                LastName = "Ali",
                PhoneNumber = "01012345678",
                DateOfBirth = new DateOnly(1995, 5, 10),
                Gender = GenderEnum.Female
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void UpdateValidator_WhenIdIsZero_ShouldFail()
        {
            // Arrange
            var validator = new UpdatePatientDtoRequestValidator();
            var request = new UpdatePatientDtoRequest
            {
                Id = 0,
                FirstName = "Sara",
                LastName = "Ali",
                PhoneNumber = "01012345678",
                DateOfBirth = new DateOnly(1995, 5, 10),
                Gender = GenderEnum.Female
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Id));
        }

        #endregion
    }
}
