using System.Data.Common;
using GunsApi.Main;

namespace GunsApi.CaliberModules
{
    public class CaliberRepository : BaseRepository, ICaliberRepository
    {
        public CaliberRepository(MyCon dbConnection) : base(dbConnection) { }

        private Caliber MapReader(DbDataReader reader)
        {
            return new Caliber
            {
                CaliberId = !reader.IsDBNull(reader.GetOrdinal("caliber_id")) 
                    ? Convert.ToInt64(reader["caliber_id"]) 
                    : 0,
                CaliberName = reader["caliber_name"]?.ToString() ?? ""
            };
        }

        public async Task<IEnumerable<Caliber>> GetAllAsync()
        {
            string sql = "SELECT caliber_id, caliber_name FROM caliber ORDER BY caliber_name";
            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<Caliber?> GetByIdAsync(long id)
        {
            string sql = "SELECT caliber_id, caliber_name FROM caliber WHERE caliber_id = @id";
            var items = await ExecuteReaderToListAsync(sql, MapReader,
                new[] { CreateParameter("id", id) });
            return items.FirstOrDefault();
        }

        public async Task AddAsync(Caliber entity)
        {
            string sql = @"INSERT INTO caliber (caliber_name) 
                          OUTPUT INSERTED.caliber_id 
                          VALUES (@caliber_name)";

            var result = await ExecuteScalarAsync<long>(sql, new[]
            {
                CreateParameter("caliber_name", entity.CaliberName)
            });
            entity.CaliberId = result;
        }

        public async Task UpdateAsync(Caliber entity)
        {
            string sql = @"
                UPDATE caliber
                SET caliber_name = @caliber_name
                WHERE caliber_id = @caliber_id";
            await ExecuteNonQueryAsync(sql, new[]
            {
                CreateParameter("caliber_name", entity.CaliberName),
                CreateParameter("caliber_id", entity.CaliberId)
            });
        }

        public async Task DeleteAsync(long id)
        {
            string sql = "DELETE FROM caliber WHERE caliber_id = @id";
            await ExecuteNonQueryAsync(sql, new[] { CreateParameter("id", id) });
        }

        public async Task<bool> IsInUseAsync(long id)
        {
            string sql = "SELECT COUNT(*) FROM guns WHERE caliber_id = @id";
            var count = await ExecuteScalarAsync<int>(sql, new[] { CreateParameter("id", id) });
            return count > 0;
        }

        public async Task<PaginationModel<Caliber>> GetPaginatedAsync(int pageNumber, int pageSize)
        {
            string sql = @"
                SELECT caliber_id, caliber_name
                FROM caliber
                ORDER BY caliber_name
                OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY";

            var items = await ExecuteReaderToListAsync(sql, MapReader, new[]
            {
                CreateParameter("offset", (pageNumber - 1) * pageSize),
                CreateParameter("size", pageSize)
            });

            int total = await ExecuteScalarAsync<int>("SELECT COUNT(*) FROM caliber");

            return new PaginationModel<Caliber>
            {
                Items = items.ToList(),
                TotalCount = total,
                PageSize = pageSize,
                CurrentPage = pageNumber
            };
        }
    }
}