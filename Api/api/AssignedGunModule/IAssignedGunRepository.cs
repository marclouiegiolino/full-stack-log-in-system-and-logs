using System.Collections.Generic;
using System.Threading.Tasks;

namespace GunsApi.AssignedGunModule
{
    public interface IAssignedGunRepository
    {
        Task<IEnumerable<AssignedGun>> GetAllAsync();
        Task<IEnumerable<AssignedGun>> GetByUserIdAsync(int userId);
        Task<AssignedGun?> GetByIdAsync(int id);
        Task AddAsync(AssignedGun entity);
        Task DeleteAsync(int id);
    }
}
