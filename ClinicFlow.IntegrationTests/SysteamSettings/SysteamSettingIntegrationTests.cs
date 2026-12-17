using System.Net;
using System.Text.Json;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Infrastructure.Data;
using ClinicFlow.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicFlow.IntegrationTests.SysteamSettings
{
    public class SysteamSettingIntegrationTests : IntegrationTestBase
    {
        public SysteamSettingIntegrationTests(CustomWebApplicationFactory factory) : base(factory)
        {
        }

        [Fact]
        public async Task GetSystemImage_WhenKeyDoesNotExist_ReturnsNotFound()
        {
            var client = Factory.CreateClient();

            var response = await client.GetAsync("/api/SysteamSettings/Image?imageKey=non_existent_key");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetSystemImage_WhenKeyExists_ReturnsSuccess()
        {
            using (var scope = Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.SysteamSettings.Add(new SysteamSetting
                {
                    SettingKey = "LoginBanner",
                    SettingValue = "clinicflow/banner.png",
                    Description = "Test banner"
                });
                await dbContext.SaveChangesAsync();
            }

            var client = Factory.CreateClient();

            var response = await client.GetAsync("/api/SysteamSettings/Image?imageKey=LoginBanner");

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
        }
    }
}
