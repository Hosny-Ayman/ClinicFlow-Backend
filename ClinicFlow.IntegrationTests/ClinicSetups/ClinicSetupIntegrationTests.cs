using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicFlow.Application.Features.ClinicSetups.DTOs.Requests;
using ClinicFlow.Infrastructure.Data;
using ClinicFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicFlow.IntegrationTests.ClinicSetups
{
    public class ClinicSetupIntegrationTests : IntegrationTestBase
    {
        public ClinicSetupIntegrationTests(CustomWebApplicationFactory factory) : base(factory)
        {
        }

        [Fact]
        public async Task GetClinicSetup_Unauthenticated_ReturnsUnauthorized()
        {
            var client = Factory.CreateClient();

            var response = await client.GetAsync("/api/ClinicSetups");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateClinicSetup_AsClinicOwner_ReturnsSuccessAndPersistsInDatabase()
        {
            var client = await AuthenticationHelper.GetClinicAOwnerClientAsync(Factory);
            var request = new CreateAndEditClinicSetupDtoRequest { HasSkippedSetup = false };

            var response = await client.PostAsJsonAsync("/api/ClinicSetups", request);

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());

            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var setup = await dbContext.ClinicSetups.FirstOrDefaultAsync(cs => cs.ClinicId == 1);
            Assert.NotNull(setup);
            Assert.False(setup.HasSkippedSetup);
        }

        [Fact]
        public async Task GetClinicSetup_AfterCreation_ReturnsSuccessWithExpectedData()
        {
            var client = await AuthenticationHelper.GetClinicAOwnerClientAsync(Factory);
            await client.PostAsJsonAsync("/api/ClinicSetups", new CreateAndEditClinicSetupDtoRequest { HasSkippedSetup = true });

            var response = await client.GetAsync("/api/ClinicSetups");

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
            Assert.True(jsonDoc.RootElement.GetProperty("data").GetProperty("hasSkippedSetup").GetBoolean());
        }

        [Fact]
        public async Task UpdateClinicSetup_AsClinicOwner_UpdatesDatabase()
        {
            var client = await AuthenticationHelper.GetClinicAOwnerClientAsync(Factory);
            await client.PostAsJsonAsync("/api/ClinicSetups", new CreateAndEditClinicSetupDtoRequest { HasSkippedSetup = false });

            var updateResponse = await client.PutAsJsonAsync("/api/ClinicSetups", new CreateAndEditClinicSetupDtoRequest { HasSkippedSetup = true });

            var body = await updateResponse.Content.ReadAsStringAsync();
            Assert.True(updateResponse.StatusCode == HttpStatusCode.OK, $"Expected OK, got {updateResponse.StatusCode}. Body: {body}");

            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var setup = await dbContext.ClinicSetups.FirstOrDefaultAsync(cs => cs.ClinicId == 1);
            Assert.NotNull(setup);
            Assert.True(setup.HasSkippedSetup);
        }

        [Fact]
        public async Task CreateClinicSetup_AsReceptionist_ReturnsForbidden()
        {
            var client = await AuthenticationHelper.GetClinicAReceptionistClientAsync(Factory);
            var request = new CreateAndEditClinicSetupDtoRequest { HasSkippedSetup = false };

            var response = await client.PostAsJsonAsync("/api/ClinicSetups", request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
