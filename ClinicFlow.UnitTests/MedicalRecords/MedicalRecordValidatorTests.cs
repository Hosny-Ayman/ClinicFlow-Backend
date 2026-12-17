using ClinicFlow.Application.Features.MedicalRecords.DTOs.Requests;
using ClinicFlow.Application.Features.MedicalRecords.MedicalRecordValidators;
using Xunit;

namespace ClinicFlow.UnitTests.MedicalRecords
{
    public class MedicalRecordValidatorTests
    {
        #region CREATE MEDICAL RECORD VALIDATOR TESTS

        [Fact]
        public void CreateValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new CreateMedicalRecordDtoRequestValidator();
            var request = new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = "Acute Bronchitis",
                TreatmentPlan = "Rest and fluids",
                Symptoms = "Cough",
                Notes = "Follow up in 5 days"
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateValidator_WhenRequiredFieldsMissing_ShouldFail()
        {
            // Arrange
            var validator = new CreateMedicalRecordDtoRequestValidator();
            var request = new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 0,
                Diagnosis = "",
                TreatmentPlan = ""
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.AppointmentId));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Diagnosis));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.TreatmentPlan));
        }

        [Fact]
        public void CreateValidator_WhenMaxLengthsExceeded_ShouldFail()
        {
            // Arrange
            var validator = new CreateMedicalRecordDtoRequestValidator();
            var request = new CreateMedicalRecordDtoRequest
            {
                AppointmentId = 1,
                Diagnosis = new string('A', 1001),
                TreatmentPlan = new string('B', 1001),
                Symptoms = new string('C', 2001),
                Notes = new string('D', 3001)
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Diagnosis));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.TreatmentPlan));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Symptoms));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Notes));
        }

        #endregion

        #region UPDATE MEDICAL RECORD VALIDATOR TESTS

        [Fact]
        public void UpdateValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new UpdateMedicalRecordDtoRequestValidator();
            var request = new UpdateMedicalRecordDtoRequest
            {
                Id = 10,
                Diagnosis = "Updated Diagnosis",
                TreatmentPlan = "Updated Plan"
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void UpdateValidator_WhenIdIsZero_ShouldFail()
        {
            // Arrange
            var validator = new UpdateMedicalRecordDtoRequestValidator();
            var request = new UpdateMedicalRecordDtoRequest
            {
                Id = 0,
                Diagnosis = "Diagnosis",
                TreatmentPlan = "Plan"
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
