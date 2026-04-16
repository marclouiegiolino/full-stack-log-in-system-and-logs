using System.Data.Common;
using GunsApi.Main;

namespace GunsApi.GunsModules
{
    public class GunsRepository : BaseRepository, IGunsRepository
    {
        public GunsRepository(MyCon dbConnection) : base(dbConnection) { }

        private const string BaseSelect = @"
            SELECT g.gun_id, g.gun_name,
                   g.gunType_id, gt.guntype_name,
                   g.manufacturer_id, m.manufacturer_name,
                   g.caliber_id, c.caliber_name,
                   g.productionYear_id, py.productionYear_date
            FROM guns g
            LEFT JOIN gunType gt ON g.gunType_id = gt.gunType_id
            LEFT JOIN manufacturer m ON g.manufacturer_id = m.manufacturer_id
            LEFT JOIN caliber c ON g.caliber_id = c.caliber_id
            LEFT JOIN production_year py ON g.productionYear_id = py.productionYear_id
        ";

        private Gun MapReader(DbDataReader reader)
        {
            return new Gun
            {
                GunId = Convert.ToInt64(reader["gun_id"]),
                GunName = reader["gun_name"]?.ToString() ?? "",
                GunTypeId = reader["gunType_id"] != DBNull.Value ? Convert.ToInt64(reader["gunType_id"]) : 0,
                GunTypeName = reader["guntype_name"]?.ToString() ?? "",
                ManufacturerId = reader["manufacturer_id"] != DBNull.Value ? Convert.ToInt64(reader["manufacturer_id"]) : 0,
                ManufacturerName = reader["manufacturer_name"]?.ToString() ?? "",
                CaliberId = reader["caliber_id"] != DBNull.Value ? Convert.ToInt64(reader["caliber_id"]) : 0,
                CaliberName = reader["caliber_name"]?.ToString() ?? "",
                ProductionYearId = reader["productionYear_id"] != DBNull.Value ? Convert.ToInt64(reader["productionYear_id"]) : 0,
                ProductionYearDate = reader["productionYear_date"]?.ToString() ?? ""
            };
        }

        public async Task<IEnumerable<Gun>> GetAllAsync()
        {
            string sql = BaseSelect + " ORDER BY g.gun_id";

            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<Gun?> GetByIdAsync(long id)
        {
            string sql = BaseSelect + " WHERE g.gun_id = @id";

            return (await ExecuteReaderToListAsync(sql, MapReader,
                new[] { CreateParameter("id", id) }
            )).FirstOrDefault();
        }

        public async Task AddAsync(Gun entity)
        {
            string sql = @"
                INSERT INTO guns
                (gun_name, gunType_id, manufacturer_id, caliber_id, productionYear_id)
                OUTPUT INSERTED.gun_id
                VALUES
                (@gun_name, @gunType_id, @manufacturer_id, @caliber_id, @productionYear_id)";

            var result = await ExecuteScalarAsync<long>(sql, new[]
            {
                CreateParameter("gun_name", entity.GunName),
                CreateParameter("gunType_id", entity.GunTypeId),
                CreateParameter("manufacturer_id", entity.ManufacturerId),
                CreateParameter("caliber_id", entity.CaliberId),
                CreateParameter("productionYear_id", entity.ProductionYearId),
            });
            entity.GunId = result;
        }

        public async Task UpdateAsync(Gun entity)
        {
            string sql = @"
                UPDATE guns
                SET gun_name = @gun_name,
                    gunType_id = @gunType_id,
                    manufacturer_id = @manufacturer_id,
                    caliber_id = @caliber_id,
                    productionYear_id = @productionYear_id
                WHERE gun_id = @gun_id";

            await ExecuteNonQueryAsync(sql, new[]
            {
                CreateParameter("gun_name", entity.GunName),
                CreateParameter("gunType_id", entity.GunTypeId),
                CreateParameter("manufacturer_id", entity.ManufacturerId),
                CreateParameter("caliber_id", entity.CaliberId),
                CreateParameter("productionYear_id", entity.ProductionYearId),
                CreateParameter("gun_id", entity.GunId)
            });
        }

        public async Task DeleteAsync(long id)
        {
            await ExecuteNonQueryAsync(
                "DELETE FROM guns WHERE gun_id = @id",
                new[] { CreateParameter("id", id) });
        }

        public async Task<IEnumerable<Gun>> GetByTypeIdAsync(long typeId)
        {
            string sql = BaseSelect + " WHERE g.gunType_id = @typeId ORDER BY g.gun_id";

            return await ExecuteReaderToListAsync(sql, MapReader,
                new[] { CreateParameter("typeId", typeId) });
        }

        public async Task<PaginationModel<Gun>> GetPaginatedAsync(int pageNumber, int pageSize)
        {
            string sql = BaseSelect + @"
                ORDER BY g.gun_id
                OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY";

            var items = await ExecuteReaderToListAsync(sql, MapReader, new[]
            {
                CreateParameter("offset", (pageNumber - 1) * pageSize),
                CreateParameter("size", pageSize)
            });

            int total = await ExecuteScalarAsync<int>("SELECT COUNT(*) FROM guns");

            return new PaginationModel<Gun>
            {
                Items = items.ToList(),
                TotalCount = total,
                PageSize = pageSize,
                CurrentPage = pageNumber
            };
        }
    }
}