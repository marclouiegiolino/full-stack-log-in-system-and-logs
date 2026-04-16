using System.Collections.Generic;
using System.Threading.Tasks;

namespace GunsApi.NotificationModule
{
    public interface INotificationRepository
    {
        Task<IEnumerable<Notification>> GetAllAsync();
        Task<IEnumerable<Notification>> GetByTargetUserIdAsync(int targetUserId);
        Task<Notification?> GetByIdAsync(int id);
        Task AddAsync(Notification entity);
        Task MarkAsReadAsync(int id);
        Task DeleteAsync(int id);
    }
}
