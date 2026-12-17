using ClinicFlow.Application.Features.Clinics.ClinicValidators;
using ClinicFlow.Application.Features.Clinics.DTOs.Requests;
using ClinicFlow.Application.Features.Users.DTOs.Requests;
using Xunit;

namespace ClinicFlow.UnitTests.Clinics
{
    public class ClinicValidatorTests
    {
        #region CREATE AND EDIT CLINIC VALIDATOR TESTS

        [Fact]
        public void ClinicValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new CreateAndEditClinicDtoRequestValidator();
            var request = new CreateAndEditClinicDtoRequest
            {
                Name = "Clinic Flow Main",
                Phone = "01012345678",
                Email = "contact@clinicflow.com",
                Address = "123 Nile St, Cairo"
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void ClinicValidator_WhenFieldsInvalid_ShouldFail()
        {
            // Arrange
            var validator = new CreateAndEditClinicDtoRequestValidator();
            var request = new CreateAndEditClinicDtoRequest
            {
                Name = "",
                Phone = "abc",
                Email = "not-an-email",
                Address = ""
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Name));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Phone));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Email));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Address));
        }

        #endregion

        #region CREATE CLINIC WITH OWNER VALIDATOR TESTS

        [Fact]
        public void CreateClinicWithOwnerValidator_WhenBothValid_ShouldPass()
        {
            // Arrange
            var validator = new CreateClinicWithOwnerDtoRequestValidator();
            var request = new CreateClinicWithOwnerDtoRequest
            {
                Clinic = new CreateAndEditClinicDtoRequest
                {
                    Name = "Clinic Flow Main",
                    Phone = "01012345678",
                    Email = "contact@clinicflow.com",
                    Address = "123 Nile St, Cairo"
                },
                User = new CreateAndEditUserDtoRequest
                {
                    FirstName = "Ahmed",
                    LastName = "Ali",
                    Email = "ahmed@clinicflow.com",
                    PhoneNumber = "01098765432",
                    Password = "Password123!"
                }
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateClinicWithOwnerValidator_WhenUserEmailInvalid_ShouldFail()
        {
            // Arrange
            var validator = new CreateClinicWithOwnerDtoRequestValidator();
            var request = new CreateClinicWithOwnerDtoRequest
            {
                Clinic = new CreateAndEditClinicDtoRequest
                {
                    Name = "Clinic Flow Main",
                    Phone = "01012345678",
                    Email = "contact@clinicflow.com",
                    Address = "123 Nile St, Cairo"
                },
                User = new CreateAndEditUserDtoRequest
                {
                    FirstName = "Ahmed",
                    LastName = "Ali",
                    Email = "invalid",
                    PhoneNumber = "01098765432",
                    Password = "Password123!"
                }
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CreateAndEditUserDtoRequest.Email)));
        }

        #endregion
    }
}
