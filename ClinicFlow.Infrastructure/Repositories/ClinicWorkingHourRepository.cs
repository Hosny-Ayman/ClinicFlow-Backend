using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Interfaces;
using ClinicFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Infrastructure.Repositories
{
    public class ClinicWorkingHourRepository : IClinicWorkingHourRepository
    {
        private readonly AppDbContext _appDbContext;

        public ClinicWorkingHourRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        public async Task AddWorkingDaysAsync(List<ClinicWorkingDay> days)
        {
            await _appDbContext.ClinicWorkingDays.AddRangeAsync(days);
        }

        public async Task<List<ClinicWorkingDay>> GetAllWorkingDaysAsync(int clinicId, bool tracking = false)
        {
            var query = _appDbContext.ClinicWorkingDays
                .Include(x => x.Periods)
                .AsQueryable();

            if (!tracking)
            {
                query = query.AsNoTracking();
            }

            return await query
                .Where(x => x.ClinicId == clinicId)
                .OrderBy(x => x.Day)
                .ToListAsync();
        }

        public async Task<bool> HasAnyWorkingDaysAsync(int clinicId)
        {
            return await _appDbContext.ClinicWorkingDays
                .AsNoTracking()
                .AnyAsync(x => x.ClinicId == clinicId);
        }
    }
}
