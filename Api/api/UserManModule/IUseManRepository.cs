using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GunsApi.Main;

namespace GunsApi.UserManModule
{
    public interface IUserManRepository
    {
        Task<IEnumerable<UserMan>> GetAllAsync();
        Task AddAsync(UserMan entity);
        Task UpdateAsync(UserMan entity);
        Task DeleteAsync(int userId);
        Task<UserMan?> GetByIdAsync(int userId);
        Task<UserMan?> GetByUserNameAsync(string userName);
        Task<UserMan?> GetByEmailAsync(string email);
        Task<IEnumerable<UserMan>> GetByUserRoleIdAsync(int userRoleId);
    }
}