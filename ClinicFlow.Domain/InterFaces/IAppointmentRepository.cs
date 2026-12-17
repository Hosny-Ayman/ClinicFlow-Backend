using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Domain.Interfaces
{
    public interface IAppointmentRepository
    {
        Task AddAppointmentAsync(Appointment appointment);

        Task<bool> IsAppointmentReservedAsync(DateOnly appointmentDate, TimeOnly startTime, int clinicId, int doctorId);

        Task<List<Appointment>> GetAllAppointmentsAsync(DateOnly appointmentDate, int clinicId, int doctorId);

        Task<Appointment?> GetAppointmentByIdAsync(int id, int clinicId, bool tracking = false);

        Task<List<Appointment>> GetAppointmentsByIdsAsync(List<int> ids, bool tracking = false);

        Task<List<Appointment>> GetFutureActiveClinicAppointmentsAsync(int clinicId, DateOnly fromDate);

        Task<List<Appointment>> GetFutureActiveDoctorAppointmentsAsync(int clinicId, int doctorId, DateOnly fromDate);
    }
}
