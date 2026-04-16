using GunsApi.Main;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GunsApi.CaliberModules
{
	public interface ICaliberRepository
	{
		Task<IEnumerable<Caliber>> GetAllAsync();
		Task<Caliber?> GetByIdAsync(long id);
		Task AddAsync(Caliber entity);
		Task UpdateAsync(Caliber entity);
		Task DeleteAsync(long id);
		Task<bool> IsInUseAsync(long id);
		Task<PaginationModel<Caliber>> GetPaginatedAsync(int pageNumber, int pageSize);
	}
}
