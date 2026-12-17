using System.Net;
using System.Text.Json;
using ClinicFlow.IntegrationTests.Infrastructure;
using Xunit;

namespace ClinicFlow.IntegrationTests.Specialties
{
    public class SpecialtyIntegrationTests : IntegrationTestBase
    {
        public SpecialtyIntegrationTests(CustomWebApplicationFactory factory) : base(factory)
        {
        }

        [Fact]
        public async Task GetAllSpecialties_Unauthenticated_ReturnsUnauthorized()
        {
            var client = Factory.CreateClient();

            var response = await client.GetAsync("/api/Specialites");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetAllSpecialties_AsAuthorizedUser_ReturnsSeededSpecialties()
        {
            var client = await AuthenticationHelper.GetClinicAOwnerClientAsync(Factory);

            var response = await client.GetAsync("/api/Specialites");

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
            var data = jsonDoc.RootElement.GetProperty("data");
            Assert.True(data.GetArrayLength() >= 2);
        }
    }
}
