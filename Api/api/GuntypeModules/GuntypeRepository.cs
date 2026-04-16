using System.Data.Common;
using GunsApi.Main;

namespace GunsApi.GuntypeModules
{
    public class GunTypeRepository : BaseRepository, IGuntypeRepository
    {
        public GunTypeRepository(MyCon dbConnection) : base(dbConnection) { }

        private GunType MapReader(DbDataReader reader)
        {
            return new GunType
            {
                GunTypeId = reader.GetInt32(reader.GetOrdinal("gunType_id")),
                GunTypeName = reader["guntype_name"]?.ToString() ?? ""
            };
        }

        public async Task<IEnumerable<GunType>> GetAllAsync()
        {
            string sql = "SELECT gunType_id, guntype_name FROM gunType ORDER BY guntype_name";

            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<GunType?> GetByIdAsync(long id)
        {
            string sql = "SELECT gunType_id, guntype_name FROM gunType WHERE gunType_id = @id";

            return (await ExecuteReaderToListAsync(
                sql,
                MapReader,
                new[] { CreateParameter("id", id) }
            )).FirstOrDefault();
        }

        public async Task AddAsync(GunType entity)
        {
            string sql = @"INSERT INTO gunType (guntype_name) 
                          OUTPUT INSERTED.gunType_id 
                          VALUES (@guntype_name)";

            var result = await ExecuteScalarAsync<long>(sql, new[]
            {
                CreateParameter("guntype_name", entity.GunTypeName)
            });
            entity.GunTypeId = result;
        }

        public async Task UpdateAsync(GunType entity)
        {
            string sql = @"UPDATE gunType
                           SET guntype_name = @guntype_name
                           WHERE gunType_id = @gunType_id";

            await ExecuteNonQueryAsync(sql, new[]
            {
                CreateParameter("guntype_name", entity.GunTypeName),
                CreateParameter("gunType_id", entity.GunTypeId)
            });
        }

        public async Task DeleteAsync(long id)
        {
            string sql = "DELETE FROM gunType WHERE gunType_id = @id";

            await ExecuteNonQueryAsync(sql,
                new[] { CreateParameter("id", id) });
        }

        public async Task<PaginationModel<GunType>> GetPaginatedAsync(int pageNumber, int pageSize)
        {
            string sql = @"SELECT gunType_id, guntype_name
                           FROM gunType
                           ORDER BY guntype_name
                           OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY;";

            var items = await ExecuteReaderToListAsync(sql, MapReader, new[]
            {
                CreateParameter("offset", (pageNumber - 1) * pageSize),
                CreateParameter("size", pageSize)
            });


            string countSql = "SELECT COUNT(*) FROM gunType";
            int totalCount = await ExecuteScalarAsync<int>(countSql);

            return new PaginationModel<GunType>
            {
                Items = items.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                CurrentPage = pageNumber
            };
        }
    }
}