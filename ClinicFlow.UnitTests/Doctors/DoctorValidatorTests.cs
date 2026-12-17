using ClinicFlow.Application.Features.Doctors.DoctorValidators;
using ClinicFlow.Application.Features.Doctors.DTOs.Requests;
using ClinicFlow.Domain.Enums;
using Xunit;

namespace ClinicFlow.UnitTests.Doctors
{
    public class DoctorValidatorTests
    {
        #region CREATE DOCTOR VALIDATOR TESTS

        [Fact]
        public void CreateDoctorValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new CreateDoctorDtoRequestValidator();
            var request = new CreateAndEditDoctorDtoRequest
            {
                SpecialtyId = 1,
                ConsultationFee = 250,
                Gender = GenderEnum.Male,
                ExperienceYears = 5
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateDoctorValidator_WhenRequiredFieldsZero_ShouldFail()
        {
            // Arrange
            var validator = new CreateDoctorDtoRequestValidator();
            var request = new CreateAndEditDoctorDtoRequest
            {
                SpecialtyId = 0,
                ConsultationFee = 0,
                Gender = 0,
                ExperienceYears = 0
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.SpecialtyId));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.ConsultationFee));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Gender));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.ExperienceYears));
        }

        #endregion

        #region UPDATE DOCTOR VALIDATOR TESTS

        [Fact]
        public void UpdateDoctorValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new UpdateDoctorInforamtionDtoRequestValidator();
            var request = new UpdateDoctorInforamtionDtoRequest
            {
                Id = 1,
                SpecialtyId = 1,
                ConsultationFee = 300,
                Gender = GenderEnum.Female,
                ExperienceYears = 7
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void UpdateDoctorValidator_WhenIdZero_ShouldFail()
        {
            // Arrange
            var validator = new UpdateDoctorInforamtionDtoRequestValidator();
            var request = new UpdateDoctorInforamtionDtoRequest
            {
                Id = 0,
                SpecialtyId = 1,
                ConsultationFee = 300,
                Gender = GenderEnum.Female,
                ExperienceYears = 7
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
