using GunsApi.Main;

namespace GunsApi.ManufacturerModules
{
    public interface IManufacturersRepository
    {
        Task<IEnumerable<Manufacturer>> GetAllAsync();
        Task<Manufacturer?> GetByIdAsync(long id);
        Task UpdateAsync(Manufacturer entity);
        Task AddAsync(Manufacturer entity);
        Task<bool> ExistsAsync(string name);
        Task DeleteAsync(long id);
        Task<bool> IsInUseAsync(long id);
        Task<PaginationModel<Manufacturer>> GetPaginatedAsync(int pageNumber, int pageSize);
    }
}