using ClinicFlow.Application.Common.DTOs;
using ClinicFlow.Application.Common.Responses;
using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Requests;
using ClinicFlow.Application.Features.ClinicWorkingHours.DTOs.Responses;

namespace ClinicFlow.Application.Features.ClinicWorkingHours
{
    public interface IClinicWorkingHoursService
    {
        Task<OperationResult<bool>> CreateWorkingHoursAndDaysAsync(
            CreateClinicWorkingHourDtoRequest request);

        Task<OperationResult<GetAllWorkingHoursAndDaysDtoResponse>> GetAllWorkingHoursAndDaysAsync();

        Task<OperationResult<bool>> UpdateWorkingHoursAndDaysAsync(
            UpdateClinicWorkingHoursAndDaysDtoRequest request);

        Task<bool> IsTheClinicOpenAtThisAppointmentInsideProject(
            Bookappointment appointment);
    }
}
