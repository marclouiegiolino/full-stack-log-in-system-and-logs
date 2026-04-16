using GunsApi.GunsModules;

namespace GunsApi.GunsModules
{
    public interface IGunsRepository
    {
        Task<IEnumerable<Gun>> GetAllAsync();
        Task<Gun?> GetByIdAsync(long id);
        Task UpdateAsync(Gun entity);
        Task AddAsync(Gun entity);
        Task DeleteAsync(long id);
        Task<GunsApi.Main.PaginationModel<Gun>> GetPaginatedAsync(int pageNumber, int pageSize);
    }
}