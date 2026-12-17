using ClinicFlow.Application.Features.Prescriptions.DTOs.Requests;
using ClinicFlow.Application.Features.Prescriptions.PrescriptionValidators;
using Xunit;

namespace ClinicFlow.UnitTests.Prescriptions
{
    public class PrescriptionValidatorTests
    {
        #region CREATE PRESCRIPTION VALIDATOR TESTS

        [Fact]
        public void CreateValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new CreatePrescriptionDtoRequestValidator();
            var request = new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = 1,
                Notes = "Take after meals",
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new()
                    {
                        MedicationName = "Amoxicillin",
                        Dosage = "500mg",
                        Frequency = "Twice daily",
                        Duration = "7 days",
                        Instructions = "With water"
                    }
                }
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateValidator_WhenItemsEmpty_ShouldFail()
        {
            // Arrange
            var validator = new CreatePrescriptionDtoRequestValidator();
            var request = new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = 1,
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>()
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.PrescriptionItems));
        }

        [Fact]
        public void CreateValidator_WhenItemHasMissingFields_ShouldFail()
        {
            // Arrange
            var validator = new CreatePrescriptionDtoRequestValidator();
            var request = new CreatePrescriptionDtoRequest
            {
                MedicalRecordId = 1,
                PrescriptionItems = new List<CreatePrescriptionItemDtoRequest>
                {
                    new()
                    {
                        MedicationName = "",
                        Dosage = "",
                        Frequency = "",
                        Duration = ""
                    }
                }
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CreatePrescriptionItemDtoRequest.MedicationName)));
            Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CreatePrescriptionItemDtoRequest.Dosage)));
        }

        #endregion

        #region UPDATE PRESCRIPTION VALIDATOR TESTS

        [Fact]
        public void UpdateValidator_WhenValid_ShouldPass()
        {
            // Arrange
            var validator = new UpdatePrescriptionDtoRequestValidator();
            var request = new UpdatePrescriptionDtoRequest
            {
                Id = 5,
                Notes = "Updated notes",
                PrescriptionItems = new List<UpdatePrescriptionItemDtoRequest>
                {
                    new()
                    {
                        Id = 0,
                        MedicationName = "Ibuprofen",
                        Dosage = "400mg",
                        Frequency = "Once daily",
                        Duration = "3 days"
                    }
                }
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.True(result.IsValid);
        }

        [Fact]
        public void UpdateValidator_WhenIdZeroOrItemIdNegative_ShouldFail()
        {
            // Arrange
            var validator = new UpdatePrescriptionDtoRequestValidator();
            var request = new UpdatePrescriptionDtoRequest
            {
                Id = 0,
                PrescriptionItems = new List<UpdatePrescriptionItemDtoRequest>
                {
                    new()
                    {
                        Id = -1,
                        MedicationName = "Ibuprofen",
                        Dosage = "400mg",
                        Frequency = "Once daily",
                        Duration = "3 days"
                    }
                }
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.Id));
            Assert.Contains(result.Errors, e => e.PropertyName.EndsWith(".Id"));
        }

        #endregion
    }
}
