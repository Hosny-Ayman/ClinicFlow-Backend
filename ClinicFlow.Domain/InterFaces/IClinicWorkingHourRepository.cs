using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Domain.Interfaces
{
    public interface IClinicWorkingHourRepository
    {
        Task AddWorkingDaysAsync(List<ClinicWorkingDay> days);

        Task<List<ClinicWorkingDay>> GetAllWorkingDaysAsync(int clinicId, bool tracking = false);

        Task<bool> HasAnyWorkingDaysAsync(int clinicId);
    }
}
