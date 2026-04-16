using System.Data.Common;
using GunsApi.Main;

namespace GunsApi.ProductionYearModules
{
    public class ProductionYearRepository : BaseRepository, IProductionYearRepository
    {
        public ProductionYearRepository(MyCon dbConnection) : base(dbConnection) { }

        private ProductionYear MapReader(DbDataReader reader)
        {
            return new ProductionYear
            {
                ProductionYearId = reader.GetInt32(reader.GetOrdinal("productionYear_id")),
                ProductionYearDate = reader["productionYear_date"]?.ToString() ?? ""
            };
        }

        public async Task<IEnumerable<ProductionYear>> GetAllAsync()
        {
            string sql = "SELECT productionYear_id, productionYear_date FROM production_year ORDER BY productionYear_date";

            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<ProductionYear?> GetByIdAsync(long id)
        {
            string sql = "SELECT productionYear_id, productionYear_date FROM production_year WHERE productionYear_id = @id";

            return (await ExecuteReaderToListAsync(
                sql,
                MapReader,
                new[] { CreateParameter("id", id) }
            )).FirstOrDefault();
        }

        public async Task AddAsync(ProductionYear entity)
        {
            string sql = @"INSERT INTO production_year (productionYear_date) 
                          OUTPUT INSERTED.productionYear_id 
                          VALUES (@productionYear_date)";

            var result = await ExecuteScalarAsync<long>(sql, new[]
            {
                CreateParameter("productionYear_date", entity.ProductionYearDate)
            });
            entity.ProductionYearId = result;
        }

        public async Task UpdateAsync(ProductionYear entity)
        {
            string sql = @"UPDATE production_year
                           SET productionYear_date = @productionYear_date
                           WHERE productionYear_id = @productionYear_id";

            await ExecuteNonQueryAsync(sql, new[]
            {
                CreateParameter("productionYear_date", entity.ProductionYearDate),
                CreateParameter("productionYear_id", entity.ProductionYearId)
            });
        }

        public async Task DeleteAsync(long id)
        {
            string sql = "DELETE FROM production_year WHERE productionYear_id = @id";

            await ExecuteNonQueryAsync(sql,
                new[] { CreateParameter("id", id) });
        }

        public async Task<PaginationModel<ProductionYear>> GetPaginatedAsync(int pageNumber, int pageSize)
        {
            string sql = @"SELECT productionYear_id, productionYear_date
                           FROM production_year
                           ORDER BY productionYear_date
                           OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY;";

            var items = await ExecuteReaderToListAsync(sql, MapReader, new[]
            {
                CreateParameter("offset", (pageNumber - 1) * pageSize),
                CreateParameter("size", pageSize)
            });


            string countSql = "SELECT COUNT(*) FROM production_year";
            int totalCount = await ExecuteScalarAsync<int>(countSql);

            return new PaginationModel<ProductionYear>
            {
                Items = items.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                CurrentPage = pageNumber
            };
        }
    }
}