using ClinicFlow.Application.Features.Authentication.AuthenticationValidators;
using ClinicFlow.Application.Features.Authentication.DTOs.Requests;
using Xunit;

namespace ClinicFlow.UnitTests.Authentication
{
    public class LoginRequestValidatorTests
    {
        private readonly LoginRequestValidator _validator;

        public LoginRequestValidatorTests()
        {
            _validator = new LoginRequestValidator();
        }

        #region VALIDATION TESTS

        [Fact]
        public void Validate_WhenEmailAndPasswordAreValid_ShouldPass()
        {
            // Arrange
            var request = new LoginDtoRequest
            {
                Email = "user@clinicflow.com",
                Password = "Password123!"
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("invalid-email")]
        public void Validate_WhenEmailIsInvalid_ShouldFail(string email)
        {
            // Arrange
            var request = new LoginDtoRequest
            {
                Email = email,
                Password = "Password123!"
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Email));
        }

        [Theory]
        [InlineData("")]
        [InlineData("short")]
        public void Validate_WhenPasswordIsTooShortOrEmpty_ShouldFail(string password)
        {
            // Arrange
            var request = new LoginDtoRequest
            {
                Email = "user@clinicflow.com",
                Password = password
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Password));
        }

        #endregion
    }
}
