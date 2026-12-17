using ClinicFlow.Application.Features.Users.DTOs.Requests;
using ClinicFlow.Application.Features.Users.UserValidators;
using Xunit;

namespace ClinicFlow.UnitTests.Users
{
    public class UserValidatorTests
    {
        #region CREATE USER VALIDATOR TESTS

        [Fact]
        public void CreateUserValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new CreateUserDtoRequestValidator();
            var request = new CreateAndEditUserDtoRequest
            {
                FirstName = "Ali",
                LastName = "Hassan",
                Email = "ali.hassan@clinicflow.com",
                PhoneNumber = "01012345678",
                Password = "Password123!"
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateUserValidator_WhenPasswordTooShort_ShouldFail()
        {
            // Arrange
            var validator = new CreateUserDtoRequestValidator();
            var request = new CreateAndEditUserDtoRequest
            {
                FirstName = "Ali",
                LastName = "Hassan",
                Email = "ali.hassan@clinicflow.com",
                PhoneNumber = "01012345678",
                Password = "123"
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Password));
        }

        #endregion

        #region UPDATE USER INFORMATION VALIDATOR TESTS

        [Fact]
        public void UpdateUserValidator_WhenPasswordOmitted_ShouldPass()
        {
            // Arrange
            var validator = new UpdateUserInformationDtoRequestValidator();
            var request = new UpdateUserInformationDtoRequest
            {
                Id = 5,
                FirstName = "Ali",
                LastName = "Hassan",
                Email = "ali.hassan@clinicflow.com",
                PhoneNumber = "01012345678",
                Password = null
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void UpdateUserValidator_WhenPasswordProvidedAndInvalid_ShouldFail()
        {
            // Arrange
            var validator = new UpdateUserInformationDtoRequestValidator();
            var request = new UpdateUserInformationDtoRequest
            {
                Id = 5,
                FirstName = "Ali",
                LastName = "Hassan",
                Email = "ali.hassan@clinicflow.com",
                PhoneNumber = "01012345678",
                Password = "123"
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Password));
        }

        [Fact]
        public void UpdateUserValidator_WhenIdIsZero_ShouldFail()
        {
            // Arrange
            var validator = new UpdateUserInformationDtoRequestValidator();
            var request = new UpdateUserInformationDtoRequest
            {
                Id = 0,
                FirstName = "Ali",
                LastName = "Hassan",
                Email = "ali.hassan@clinicflow.com",
                PhoneNumber = "01012345678"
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
