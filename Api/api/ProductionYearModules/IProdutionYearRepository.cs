using GunsApi.Main;

namespace GunsApi.ProductionYearModules
{
    public interface IProductionYearRepository
    {
        Task<IEnumerable<ProductionYear>> GetAllAsync();

        Task<ProductionYear?> GetByIdAsync(long id);

        Task AddAsync(ProductionYear entity);

        Task UpdateAsync(ProductionYear entity);

        Task DeleteAsync(long id);

        Task<PaginationModel<ProductionYear>> GetPaginatedAsync(int pageNumber, int pageSize);
    }
}