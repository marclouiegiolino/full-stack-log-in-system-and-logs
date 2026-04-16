using System.Collections.Generic;
using System.Threading.Tasks;

namespace GunsApi.ActivityLogModules
{
    public interface IActivityLogRepository
    {
        Task<IEnumerable<ActivityLog>> GetAllAsync();
        Task<IEnumerable<ActivityLog>> GetRecentAsync(int count);
        Task<IEnumerable<ActivityLog>> GetByUserIdAsync(int userId);
        Task<ActivityLog?> GetByIdAsync(int id);
        Task AddAsync(ActivityLog entity);
    }
}
