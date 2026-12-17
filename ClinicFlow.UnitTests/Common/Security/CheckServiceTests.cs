using ClinicFlow.Application.Common.Security;
using ClinicFlow.Domain.Enums;
using ClinicFlow.UnitTests.Common.Mocks;
using Xunit;

namespace ClinicFlow.UnitTests.Common.Security
{
    public class CheckServiceTests
    {
        #region ENSURE CAN MANAGE USER TESTS

        [Fact]
        public void EnsureCanManageUser_WhenCurrentUserIsClinicOwner_ShouldReturnTrue()
        {
            // Arrange
            var currentUser = CommonMocks.CurrentUserService();
            currentUser.Setup(u => u.UserId).Returns(10);
            currentUser.Setup(u => u.Roles).Returns(new List<string> { nameof(RoleEnum.ClinicOwner) });
            var service = new CheckService(currentUser.Object);

            // Act
            var result = service.EnsureCanManageUser(targetUserId: 99);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void EnsureCanManageUser_WhenCurrentUserIsSuperAdmin_ShouldReturnTrue()
        {
            // Arrange
            var currentUser = CommonMocks.CurrentUserService();
            currentUser.Setup(u => u.UserId).Returns(1);
            currentUser.Setup(u => u.Roles).Returns(new List<string> { nameof(RoleEnum.SuperAdmin) });
            var service = new CheckService(currentUser.Object);

            // Act
            var result = service.EnsureCanManageUser(targetUserId: 99);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void EnsureCanManageUser_WhenCurrentUserIsTargetUser_ShouldReturnTrue()
        {
            // Arrange
            var currentUser = CommonMocks.CurrentUserService();
            currentUser.Setup(u => u.UserId).Returns(42);
            currentUser.Setup(u => u.Roles).Returns(new List<string> { nameof(RoleEnum.Doctor) });
            var service = new CheckService(currentUser.Object);

            // Act
            var result = service.EnsureCanManageUser(targetUserId: 42);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void EnsureCanManageUser_WhenNonPrivilegedUserTargetsOtherUser_ShouldReturnFalse()
        {
            // Arrange
            var currentUser = CommonMocks.CurrentUserService();
            currentUser.Setup(u => u.UserId).Returns(42);
            currentUser.Setup(u => u.Roles).Returns(new List<string> { nameof(RoleEnum.Receptionist) });
            var service = new CheckService(currentUser.Object);

            // Act
            var result = service.EnsureCanManageUser(targetUserId: 99);

            // Assert
            Assert.False(result);
        }

        #endregion
    }
}
