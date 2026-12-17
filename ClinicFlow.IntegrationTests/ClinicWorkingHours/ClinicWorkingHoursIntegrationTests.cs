using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Infrastructure.Data;
using ClinicFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicFlow.IntegrationTests.ClinicWorkingHours
{
    public class ClinicWorkingHoursIntegrationTests : IntegrationTestBase
    {
        public ClinicWorkingHoursIntegrationTests(CustomWebApplicationFactory factory) : base(factory)
        {
        }

        [Fact]
        public async Task GetAll_Unauthenticated_ReturnsUnauthorized()
        {
            var client = Factory.CreateClient();

            var response = await client.GetAsync("/api/ClinicWorkingHours");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetAll_AsAuthorizedUser_ReturnsSeededWorkingDays()
        {
            var client = await AuthenticationHelper.GetClinicAOwnerClientAsync(Factory);

            var response = await client.GetAsync("/api/ClinicWorkingHours");

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
            var data = jsonDoc.RootElement.GetProperty("data");
            Assert.Equal(15, data.GetProperty("appointmentDurationInMinutes").GetInt32());
            Assert.Equal(7, data.GetProperty("days").GetArrayLength());
        }

        [Fact]
        public async Task Update_AsClinicOwner_UpdatesWorkingHoursAndDurationInDatabase()
        {
            var client = await AuthenticationHelper.GetClinicAOwnerClientAsync(Factory);
            var days = Enum.GetValues<DayOfWeek>()
                .Select(day => new ClinicWorkingDayDtoRequest
                {
                    Day = day,
                    ScheduleType = day == DayOfWeek.Friday ? ScheduleTypeEnum.Closed : ScheduleTypeEnum.Custom,
                    Periods = day == DayOfWeek.Friday
                        ? new List<ClinicWorkingPeriodDtoRequest>()
                        : new List<ClinicWorkingPeriodDtoRequest>
                        {
                            new() { OpenTime = new TimeOnly(8, 0), CloseTime = new TimeOnly(16, 0), EndDayOffset = 0 }
                        }
                })
                .ToList();

            var request = new UpdateClinicWorkingHoursAndDaysDtoRequest
            {
                AppointmentDurationInMinutes = 30,
                Days = days
            };

            var response = await client.PutAsJsonAsync("/api/ClinicWorkingHours", request);

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var clinic = await dbContext.Clinics.FirstOrDefaultAsync(c => c.Id == 1);
            Assert.NotNull(clinic);
            Assert.Equal(30, clinic.AppointmentDurationInMinutes);
        }

        [Fact]
        public async Task Update_AsReceptionist_ReturnsForbidden()
        {
            var client = await AuthenticationHelper.GetClinicAReceptionistClientAsync(Factory);
            var request = new UpdateClinicWorkingHoursAndDaysDtoRequest
            {
                AppointmentDurationInMinutes = 30,
                Days = new List<ClinicWorkingDayDtoRequest>()
            };

            var response = await client.PutAsJsonAsync("/api/ClinicWorkingHours", request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
