using System.Security.Claims;
using ClinicFlow.Application.Common.Authorization;
using ClinicFlow.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ClinicFlow.UnitTests.Common.Authorization
{
    public class PermissionHandlerTests
    {
        #region HANDLE REQUIREMENT TESTS

        [Fact]
        public async Task HandleRequirementAsync_WhenUserHasRequiredPermissionBit_ShouldSucceed()
        {
            // Arrange
            var permissionsValue = (long)(PermissionEnum.PatientsView | PermissionEnum.PatientsCreate);
            var identity = new ClaimsIdentity(new[]
            {
                new Claim("Permissions", permissionsValue.ToString())
            }, "TestAuth");
            var user = new ClaimsPrincipal(identity);
            var requirement = new PermissionRequirement(PermissionEnum.PatientsCreate);
            var context = new AuthorizationHandlerContext(new[] { requirement }, user, null);
            var handler = new PermissionHandler();

            // Act
            await handler.HandleAsync(context);

            // Assert
            Assert.True(context.HasSucceeded);
        }

        [Fact]
        public async Task HandleRequirementAsync_WhenUserLacksRequiredPermissionBit_ShouldNotSucceed()
        {
            // Arrange
            var permissionsValue = (long)PermissionEnum.PatientsView;
            var identity = new ClaimsIdentity(new[]
            {
                new Claim("Permissions", permissionsValue.ToString())
            }, "TestAuth");
            var user = new ClaimsPrincipal(identity);
            var requirement = new PermissionRequirement(PermissionEnum.PatientsDelete);
            var context = new AuthorizationHandlerContext(new[] { requirement }, user, null);
            var handler = new PermissionHandler();

            // Act
            await handler.HandleAsync(context);

            // Assert
            Assert.False(context.HasSucceeded);
        }

        [Fact]
        public async Task HandleRequirementAsync_WhenPermissionsClaimIsMissing_ShouldNotSucceed()
        {
            // Arrange
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            }, "TestAuth");
            var user = new ClaimsPrincipal(identity);
            var requirement = new PermissionRequirement(PermissionEnum.PatientsView);
            var context = new AuthorizationHandlerContext(new[] { requirement }, user, null);
            var handler = new PermissionHandler();

            // Act
            await handler.HandleAsync(context);

            // Assert
            Assert.False(context.HasSucceeded);
        }

        #endregion
    }
}
