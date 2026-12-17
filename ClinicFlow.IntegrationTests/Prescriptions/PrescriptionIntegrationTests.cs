using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicFlow.Application.Features.MedicalRecords.DTOs.Requests;
using ClinicFlow.Application.Features.Prescriptions.DTOs.Requests;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Infrastructure.Data;
using ClinicFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicFlow.IntegrationTests.Prescriptions
{
    public class PrescriptionIntegrationTests : IntegrationTestBase
    {
        public PrescriptionIntegrationTests(CustomWebApplicationFactory factory) : base(factory)
        {
        }

        private async Task<int> CreateMedicalRecordForInProgressAppointmentAsync(HttpClient doctorClient)
        {
            using (var scope = Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var appointment = await dbContext.Appointments.FirstAsync(a => a.Id == 1);
                appointment.Status = AppointmentStatusEnum.InProgress;
                await dbContext.SaveChangesAsync();
            }

            var response = await doctorClient.PostAsJsonAsync("/api/MedicalRecords", new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Bacterial Infection",
                TreatmentPlan = "Antibiotics"
            });
            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("data").GetInt32();
        }

        [Fact]
        public async Task CreatePrescription_Unauthenticated_ReturnsUnauthorized()
        {
            var client = Factory.CreateClient();
            var request = new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = 1,
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new() { MedicationName = "Med", Dosage = "10mg", Frequency = "Daily", Duration = "5 days" }
                }
            };

            var response = await client.PostAsJsonAsync("/api/Prescriptions", request);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreatePrescription_AsDoctor_ReturnsSuccessAndPersistsInDatabase()
        {
            var doctorClient = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            var medicalRecordId = await CreateMedicalRecordForInProgressAppointmentAsync(doctorClient);

            var request = new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = medicalRecordId,
                Notes = "Take with food",
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new()
                    {
                        MedicationName = "Amoxicillin",
                        Dosage = "500mg",
                        Frequency = "Twice daily",
                        Duration = "7 days",
                        Instructions = "After meals"
                    }
                }
            };

            var response = await doctorClient.PostAsJsonAsync("/api/Prescriptions", request);

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
            var prescriptionId = jsonDoc.RootElement.GetProperty("data").GetInt32();

            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var prescription = await dbContext.Prescriptions
                .Include(p => p.PrescriptionItems)
                .FirstOrDefaultAsync(p => p.Id == prescriptionId);
            Assert.NotNull(prescription);
            Assert.Single(prescription.PrescriptionItems);
            Assert.Equal("Amoxicillin", prescription.PrescriptionItems.First().MedicationName);
        }

        [Fact]
        public async Task GetPrescriptionById_AsClinicBUser_ReturnsNotFoundForTenantIsolation()
        {
            var doctorClient = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            var medicalRecordId = await CreateMedicalRecordForInProgressAppointmentAsync(doctorClient);

            var createResp = await doctorClient.PostAsJsonAsync("/api/Prescriptions", new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = medicalRecordId,
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new() { MedicationName = "Panadol", Dosage = "500mg", Frequency = "PRN", Duration = "3 days" }
                }
            });
            using var doc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
            var prescriptionId = doc.RootElement.GetProperty("data").GetInt32();

            var ownerBClient = await AuthenticationHelper.GetClinicBOwnerClientAsync(Factory);
            var response = await ownerBClient.GetAsync($"/api/Prescriptions/{prescriptionId}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetPrescriptionByMedicalRecordId_AsDoctor_ReturnsSuccess()
        {
            var doctorClient = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            var medicalRecordId = await CreateMedicalRecordForInProgressAppointmentAsync(doctorClient);

            await doctorClient.PostAsJsonAsync("/api/Prescriptions", new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = medicalRecordId,
                Notes = "Stay hydrated",
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new() { MedicationName = "Vitamin C", Dosage = "1000mg", Frequency = "Once daily", Duration = "10 days" }
                }
            });

            var response = await doctorClient.GetAsync($"/api/Prescriptions/ByMedicalRecord/{medicalRecordId}");

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected OK, got {response.StatusCode}. Body: {body}");

            using var jsonDoc = JsonDocument.Parse(body);
            Assert.True(jsonDoc.RootElement.GetProperty("isSuccess").GetBoolean());
            Assert.Equal("Stay hydrated", jsonDoc.RootElement.GetProperty("data").GetProperty("notes").GetString());
        }

        [Fact]
        public async Task UpdatePrescription_AsDoctor_UpdatesDatabase()
        {
            var doctorClient = await AuthenticationHelper.GetClinicADoctor1ClientAsync(Factory);
            var medicalRecordId = await CreateMedicalRecordForInProgressAppointmentAsync(doctorClient);

            var createResp = await doctorClient.PostAsJsonAsync("/api/Prescriptions", new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = medicalRecordId,
                Notes = "Old notes",
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new() { MedicationName = "Aspirin", Dosage = "100mg", Frequency = "Once daily", Duration = "5 days" }
                }
            });
            using var createDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
            var prescriptionId = createDoc.RootElement.GetProperty("data").GetInt32();

            var updateRequest = new UpdatePrescriptionDtoRequest
            {
                Id = prescriptionId,
                Notes = "Updated notes",
                PrescriptionItems = new List<UpdatePrescriptionItemDtoRequest>
                {
                    new() { Id = 0, MedicationName = "Ibuprofen", Dosage = "400mg", Frequency = "Twice daily", Duration = "3 days" }
                }
            };

            var updateResp = await doctorClient.PutAsJsonAsync("/api/Prescriptions", updateRequest);

            var body = await updateResp.Content.ReadAsStringAsync();
            Assert.True(updateResp.StatusCode == HttpStatusCode.OK, $"Expected OK, got {updateResp.StatusCode}. Body: {body}");

            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var updated = await dbContext.Prescriptions
                .Include(p => p.PrescriptionItems)
                .FirstOrDefaultAsync(p => p.Id == prescriptionId);
            Assert.NotNull(updated);
            Assert.Equal("Updated notes", updated.Notes);
        }

        [Fact]
        public async Task CreatePrescription_AsReceptionist_ReturnsForbidden()
        {
            var client = await AuthenticationHelper.GetClinicAReceptionistClientAsync(Factory);
            var request = new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = 1,
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new() { MedicationName = "Med", Dosage = "10mg", Frequency = "Daily", Duration = "5 days" }
                }
            };

            var response = await client.PostAsJsonAsync("/api/Prescriptions", request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
