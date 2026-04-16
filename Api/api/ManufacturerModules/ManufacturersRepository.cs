using System.Data.Common;
using GunsApi.Main;

namespace GunsApi.ManufacturerModules
{
    public class ManufacturerRepository : BaseRepository, IManufacturersRepository
    {
        public ManufacturerRepository(MyCon dbConnection) : base(dbConnection) { }

        private Manufacturer MapReader(DbDataReader reader)
        {
            return new Manufacturer
            {
                ManufacturerId = reader.GetInt32(reader.GetOrdinal("manufacturer_id")),
                ManufacturerName = reader["manufacturer_name"]?.ToString() ?? ""
            };
        }

        public async Task<IEnumerable<Manufacturer>> GetAllAsync()
        {
            string sql = @"
                SELECT manufacturer_id, manufacturer_name
                FROM manufacturer
                ORDER BY manufacturer_name";

            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<Manufacturer?> GetByIdAsync(long id)
        {
            string sql = @"
                SELECT manufacturer_id, manufacturer_name
                FROM manufacturer
                WHERE manufacturer_id = @id";

            return (await ExecuteReaderToListAsync(
                sql,
                MapReader,
                new[] { CreateParameter("id", id) }
            )).FirstOrDefault();
        }

        public async Task AddAsync(Manufacturer entity)
        {
            string sql = @"
                INSERT INTO manufacturer (manufacturer_name)
                OUTPUT INSERTED.manufacturer_id
                VALUES (@manufacturer_name)";

            var result = await ExecuteScalarAsync<long>(sql, new[]
            {
                CreateParameter("manufacturer_name", entity.ManufacturerName)
            });
            entity.ManufacturerId = result;
        }

        public async Task<bool> ExistsAsync(string name)
        {
            string sql = "SELECT COUNT(*) FROM manufacturer WHERE manufacturer_name = @name";
            var count = await ExecuteScalarAsync<int>(sql, new[] { CreateParameter("name", name) });
            return count > 0;
        }

        public async Task UpdateAsync(Manufacturer entity)
        {
            string sql = @"
                UPDATE manufacturer
                SET manufacturer_name = @manufacturer_name
                WHERE manufacturer_id = @manufacturer_id";

            await ExecuteNonQueryAsync(sql, new[]
            {
                CreateParameter("manufacturer_name", entity.ManufacturerName),
                CreateParameter("manufacturer_id", entity.ManufacturerId)
            });
        }

        public async Task DeleteAsync(long id)
        {
            string sql = "DELETE FROM manufacturer WHERE manufacturer_id = @id";

            await ExecuteNonQueryAsync(sql,
                new[] { CreateParameter("id", id) });
        }

        public async Task<bool> IsInUseAsync(long id)
        {
            string sql = "SELECT COUNT(*) FROM guns WHERE manufacturer_id = @id";
            var count = await ExecuteScalarAsync<int>(sql, new[] { CreateParameter("id", id) });
            return count > 0;
        }

        public async Task<PaginationModel<Manufacturer>> GetPaginatedAsync(int pageNumber, int pageSize)
        {
            string sql = @"
                SELECT manufacturer_id, manufacturer_name
                FROM manufacturer
                ORDER BY manufacturer_name
                OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY";

            var items = await ExecuteReaderToListAsync(sql, MapReader, new[]
            {
                CreateParameter("offset", (pageNumber - 1) * pageSize),
                CreateParameter("size", pageSize)
            });

            string countSql = "SELECT COUNT(*) FROM manufacturer";
            int total = await ExecuteScalarAsync<int>(countSql);

            return new PaginationModel<Manufacturer>
            {
                Items = items.ToList(),
                TotalCount = total,
                PageSize = pageSize,
                CurrentPage = pageNumber
            };
        }
    }
}