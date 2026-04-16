using GunsApi.Main;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GunsApi.OwnerModules
{
	public interface IOwnerRepository
	{
		Task<IEnumerable<Owner>> GetAllAsync();
		Task<Owner?> GetByIdAsync(long id);
		Task<IEnumerable<Owner>> GetByUserIdAsync(long userId);
		Task AddAsync(Owner entity);
		Task UpdateAsync(Owner entity);
		Task DeleteAsync(long id);
		Task<bool> ExistsAsync(long id);
		Task<bool> IsInUseAsync(long id);
		Task<PaginationModel<Owner>> GetPaginatedAsync(int pageNumber, int pageSize);
	}
}
