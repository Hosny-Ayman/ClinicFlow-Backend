using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicFlow.Application.Features.MedicalRecords.DTOs.Requests;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Infrastructure.Data;
using ClinicFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicFlow.IntegrationTests.MedicalRecords
{
    public class MedicalRecordIntegrationTests : IntegrationTestBase
    {
        public MedicalRecordIntegrationTests(CustomWebApplicationFactory factory) : base(factory)
        {
        }

        private async Task SetSeededAppointmentInProgressAsync()
        {
            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var appointment = await dbContext.Appointments.FirstAsync(a => a.Id == 1);
            appointment.Status = AppointmentStatusEnum.InProgress;
            await dbContext.SaveChangesAsync();
        }

        [Fact]
        public async Task CreateMedicalRecord_Unauthenticated_ReturnsUnauthorized()
        {
            var client = Factory.CreateClient();
            var request = new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Flu",
                TreatmentPlan = "Rest"
            };

            var response = await client.PostAsJsonAsync("/api/MedicalRecords", request);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateMedicalRecord_AsDoctor_WhenAppointmentInProgress_ReturnsSuccessAndPersists()
        {
            await SetSeededAppointmentInProgressAsync();
            var client = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            var request = new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Seasonal Flu",
                TreatmentPlan = "Hydration and rest",
                Symptoms = "Fever",
                Notes = "Check again in 3 days"
            };

            var response = await client.PostAsJsonAsync("/api/MedicalRecords", request);

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
            var createdId = jsonDoc.RootElement.GetProperty("data").GetInt32();

            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var record = await dbContext.MedicalRecords.FirstOrDefaultAsync(m => m.Id == createdId);
            Assert.NotNull(record);
            Assert.Equal("Seasonal Flu", record.Diagnosis);
            Assert.Equal(1, record.AppointmentId);
        }

        [Fact]
        public async Task GetMedicalRecordById_AsClinicBUser_ReturnsNotFoundForTenantIsolation()
        {
            await SetSeededAppointmentInProgressAsync();
            var doctorAClient = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            var createResponse = await doctorAClient.PostAsJsonAsync("/api/MedicalRecords", new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Clinic A Diagnosis",
                TreatmentPlan = "Clinic A Plan"
            });
            var createBody = await createResponse.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(createBody);
            var recordId = doc.RootElement.GetProperty("data").GetInt32();

            var ownerBClient = await AuthenticationHelper.GetClinicBOwnerClientAsync(Factory);
            var response = await ownerBClient.GetAsync($"/api/MedicalRecords/{recordId}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetMedicalRecordByAppointmentId_AsDoctor_ReturnsSuccess()
        {
            await SetSeededAppointmentInProgressAsync();
            var client = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            await client.PostAsJsonAsync("/api/MedicalRecords", new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Migraine",
                TreatmentPlan = "Pain relief"
            });

            var response = await client.GetAsync("/api/MedicalRecords/ByAppointment/1");

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
            Assert.Equal("Migraine", jsonDoc.RootElement.GetProperty("data").GetProperty("diagnosis").GetString());
        }

        [Fact]
        public async Task UpdateMedicalRecord_AsDoctor_UpdatesDatabase()
        {
            await SetSeededAppointmentInProgressAsync();
            var client = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            var createResponse = await client.PostAsJsonAsync("/api/MedicalRecords", new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Initial Diagnosis",
                TreatmentPlan = "Initial Plan"
            });
            using var createDoc = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
            var recordId = createDoc.RootElement.GetProperty("data").GetInt32();

            var updateRequest = new UpdateMedicalRecordDtoRequest
            {
                Id = recordId,
                Diagnosis = "Updated Diagnosis",
                TreatmentPlan = "Updated Plan"
            };

            var updateResponse = await client.PutAsJsonAsync("/api/MedicalRecords", updateRequest);

            var body = await updateResponse.Content.ReadAsStringAsync();
            Assert.True(updateResponse.StatusCode == HttpStatusCode.OK, $"Expected OK, got {updateResponse.StatusCode}. Body: {body}");

            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var updated = await dbContext.MedicalRecords.FirstOrDefaultAsync(m => m.Id == recordId);
            Assert.NotNull(updated);
            Assert.Equal("Updated Diagnosis", updated.Diagnosis);
        }

        [Fact]
        public async Task CreateMedicalRecord_AsReceptionist_ReturnsForbidden()
        {
            var client = await AuthenticationHelper.GetClinicAReceptionistClientAsync(Factory);
            var request = new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Flu",
                TreatmentPlan = "Rest"
            };

            var response = await client.PostAsJsonAsync("/api/MedicalRecords", request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
