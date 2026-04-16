using System.Data.Common;
using GunsApi.Main;

namespace GunsApi.OwnerModules
{
    public class OwnerRepository : BaseRepository, IOwnerRepository
    {
        public OwnerRepository(MyCon dbConnection) : base(dbConnection) { }

        private Owner MapReader(DbDataReader reader)
        {
            return new Owner
            {
                OwnerId = !reader.IsDBNull(reader.GetOrdinal("owner_id")) 
                    ? Convert.ToInt64(reader["owner_id"]) 
                    : 0,
                FirstName = reader["first_name"]?.ToString() ?? "",
                LastName = reader["last_name"]?.ToString() ?? "",
                Department = reader["department"]?.ToString() ?? "",
                GunId = !reader.IsDBNull(reader.GetOrdinal("gun_id")) ? Convert.ToInt64(reader["gun_id"]) : (long?)null,
                GunName = reader["gun_name"]?.ToString() ?? "",
                GunTypeName = reader["guntype_name"]?.ToString() ?? "",
                CaliberName = reader["caliber_name"]?.ToString() ?? "",
                UserId = !reader.IsDBNull(reader.GetOrdinal("UserId")) ? Convert.ToInt64(reader["UserId"]) : (long?)null,
                UserName = reader["UserName"]?.ToString() ?? "",
                UserRoleId = !reader.IsDBNull(reader.GetOrdinal("UserRoleId")) ? Convert.ToInt64(reader["UserRoleId"]) : (long?)null,
                UserRole = reader["UserRole"]?.ToString() ?? ""
            };
        }

        private const string SelectSql = @"
            SELECT 
                o.owner_id, o.first_name, o.last_name, o.department, o.gun_id,
                ISNULL(g.gun_name, '') AS gun_name,
                ISNULL(gt.guntype_name, '') AS guntype_name,
                ISNULL(c.caliber_name, '') AS caliber_name,
                o.UserId,
                ISNULL(um.UserName, '') AS UserName,
                ISNULL(ur.UserRoleId, 0) AS UserRoleId,
                ISNULL(ur.UserRole, '') AS UserRole
            FROM owner o
            LEFT JOIN guns g ON o.gun_id = g.gun_id
            LEFT JOIN gunType gt ON g.gunType_id = gt.gunType_id
            LEFT JOIN caliber c ON g.caliber_id = c.caliber_id
            LEFT JOIN UserMan um ON o.UserId = um.UserId
            LEFT JOIN UserRole ur ON um.UserRoleId = ur.UserRoleId";

        public async Task<IEnumerable<Owner>> GetAllAsync()
        {
            string sql = SelectSql + " ORDER BY o.owner_id";
            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<Owner?> GetByIdAsync(long id)
        {
            string sql = SelectSql + " WHERE o.owner_id = @id";
            var items = await ExecuteReaderToListAsync(sql, MapReader,
                new[] { CreateParameter("id", id) });
            return items.FirstOrDefault();
        }

        public async Task<IEnumerable<Owner>> GetByUserIdAsync(long userId)
        {
            string sql = SelectSql + " WHERE o.UserId = @userId";
            return await ExecuteReaderToListAsync(sql, MapReader,
                new[] { CreateParameter("userId", userId) });
        }

        public async Task<bool> ExistsAsync(long id)
        {
            string sql = "SELECT COUNT(*) FROM owner WHERE owner_id = @id";
            var count = await ExecuteScalarAsync<int>(sql, new[] { CreateParameter("id", id) });
            return count > 0;
        }

        public async Task AddAsync(Owner entity)
        {
            string sql = @"INSERT INTO owner (first_name, last_name, department, gun_id, UserId) 
                          OUTPUT INSERTED.owner_id 
                          VALUES (@first_name, @last_name, @department, @gun_id, @UserId)";

            var result = await ExecuteScalarAsync<long>(sql, new[]
            {
                CreateParameter("first_name", entity.FirstName),
                CreateParameter("last_name", entity.LastName),
                CreateParameter("department", entity.Department),
                CreateParameter("gun_id", entity.GunId.HasValue && entity.GunId.Value != 0
                    ? (object)entity.GunId.Value
                    : DBNull.Value),
                CreateParameter("UserId", entity.UserId.HasValue && entity.UserId.Value != 0
                    ? (object)entity.UserId.Value
                    : DBNull.Value)
            });
            entity.OwnerId = result;
        }

        public async Task UpdateAsync(Owner entity)
        {
            string sql = @"
                UPDATE owner
                SET first_name = @first_name,
                    last_name = @last_name,
                    department = @department,
                    gun_id = @gun_id,
                    UserId = @UserId
                WHERE owner_id = @owner_id";
            await ExecuteNonQueryAsync(sql, new[]
            {
                CreateParameter("first_name", entity.FirstName),
                CreateParameter("last_name", entity.LastName),
                CreateParameter("department", entity.Department),
                CreateParameter("gun_id", entity.GunId.HasValue && entity.GunId.Value != 0
                    ? (object)entity.GunId.Value
                    : DBNull.Value),
                CreateParameter("UserId", entity.UserId.HasValue && entity.UserId.Value != 0
                    ? (object)entity.UserId.Value
                    : DBNull.Value),
                CreateParameter("owner_id", entity.OwnerId)
            });
        }

        public async Task DeleteAsync(long id)
        {
            string sql = "DELETE FROM owner WHERE owner_id = @id";
            await ExecuteNonQueryAsync(sql, new[] { CreateParameter("id", id) });
        }

        public async Task<bool> IsInUseAsync(long id)
        {
            string sql = "SELECT COUNT(*) FROM guns WHERE owner_id = @id";
            var count = await ExecuteScalarAsync<int>(sql, new[] { CreateParameter("id", id) });
            return count > 0;
        }

        public async Task<PaginationModel<Owner>> GetPaginatedAsync(int pageNumber, int pageSize)
        {
            string sql = SelectSql + @"
                ORDER BY o.owner_id
                OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY";

            var items = await ExecuteReaderToListAsync(sql, MapReader, new[]
            {
                CreateParameter("offset", (pageNumber - 1) * pageSize),
                CreateParameter("size", pageSize)
            });

            int total = await ExecuteScalarAsync<int>("SELECT COUNT(*) FROM owner");

            return new PaginationModel<Owner>
            {
                Items = items.ToList(),
                TotalCount = total,
                PageSize = pageSize,
                CurrentPage = pageNumber
            };
        }
    }
}