using GunsApi.Main;

namespace GunsApi.GuntypeModules
{
    public interface IGuntypeRepository
    {
        Task<IEnumerable<GunType>> GetAllAsync();

        Task<GunType?> GetByIdAsync(long id);

        Task AddAsync(GunType entity);

        Task UpdateAsync(GunType entity);

        Task DeleteAsync(long id);

        Task<PaginationModel<GunType>> GetPaginatedAsync(int pageNumber, int pageSize);
    }
}