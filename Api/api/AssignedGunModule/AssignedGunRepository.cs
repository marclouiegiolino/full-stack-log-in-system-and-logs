using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using GunsApi.Main;

namespace GunsApi.AssignedGunModule
{
    public class AssignedGunRepository : BaseRepository, IAssignedGunRepository
    {
        public AssignedGunRepository(MyCon dbConnection) : base(dbConnection) { }

        private AssignedGun MapReader(DbDataReader reader)
        {
            var item = new AssignedGun
            {
                AssignmentId = reader["assignment_id"] != DBNull.Value ? Convert.ToInt32(reader["assignment_id"]) : 0,
                GunId = reader["gun_id"] != DBNull.Value ? Convert.ToInt32(reader["gun_id"]) : 0,
                UserId = reader["UserId"] != DBNull.Value ? Convert.ToInt32(reader["UserId"]) : 0,
                AssignedBy = reader["assigned_by"] != DBNull.Value ? Convert.ToInt32(reader["assigned_by"]) : 0,
                DateAssigned = reader["dateAssigned"] != DBNull.Value ? Convert.ToDateTime(reader["dateAssigned"]) : DateTime.Now,
                
                GunName = reader["gun_name"]?.ToString() ?? "",
                GunTypeName = reader["guntype_name"]?.ToString() ?? "",
                CaliberName = reader["caliber_name"]?.ToString() ?? "",
                UserName = reader["UserName"]?.ToString() ?? "",
                AssignedByUsername = reader["AssignedByUsername"]?.ToString() ?? ""
            };
            return item;
        }

        private const string SelectSql = @"
            SELECT 
                ag.assignment_id, ag.gun_id, ag.UserId, ag.assigned_by, ag.dateAssigned,
                ISNULL(g.gun_name, '') AS gun_name,
                ISNULL(gt.guntype_name, '') AS guntype_name,
                ISNULL(c.caliber_name, '') AS caliber_name,
                ISNULL(um.UserName, '') AS UserName,
                ISNULL(uab.UserName, '') AS AssignedByUsername
            FROM gunAssigned ag
            LEFT JOIN guns g ON ag.gun_id = g.gun_id
            LEFT JOIN gunType gt ON g.gunType_id = gt.gunType_id
            LEFT JOIN caliber c ON g.caliber_id = c.caliber_id
            LEFT JOIN UserMan um ON ag.UserId = um.UserId
            LEFT JOIN UserMan uab ON ag.assigned_by = uab.UserId";

        public async Task<IEnumerable<AssignedGun>> GetAllAsync()
        {
            string sql = SelectSql + " ORDER BY ag.dateAssigned DESC";
            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<IEnumerable<AssignedGun>> GetByUserIdAsync(int userId)
        {
            string sql = SelectSql + " WHERE ag.UserId = @userId ORDER BY ag.dateAssigned DESC";
            return await ExecuteReaderToListAsync(sql, MapReader, new[] { CreateParameter("userId", userId) });
        }

        public async Task<AssignedGun?> GetByIdAsync(int id)
        {
            string sql = SelectSql + " WHERE ag.assignment_id = @id";
            var items = await ExecuteReaderToListAsync(sql, MapReader, new[] { CreateParameter("id", id) });
            return items.FirstOrDefault();
        }

        public async Task AddAsync(AssignedGun entity)
        {
            string sql = @"INSERT INTO gunAssigned (gun_id, UserId, assigned_by, dateAssigned) 
                           OUTPUT INSERTED.assignment_id 
                           VALUES (@gun_id, @UserId, @assigned_by, @dateAssigned)";

            var result = await ExecuteScalarAsync<int>(sql, new[]
            {
                CreateParameter("gun_id", entity.GunId),
                CreateParameter("UserId", entity.UserId),
                CreateParameter("assigned_by", entity.AssignedBy),
                CreateParameter("dateAssigned", entity.DateAssigned == default ? DateTime.Now : entity.DateAssigned)
            });
            entity.AssignmentId = result;
        }

        public async Task DeleteAsync(int id)
        {
            string sql = "DELETE FROM gunAssigned WHERE assignment_id = @id";
            await ExecuteNonQueryAsync(sql, new[] { CreateParameter("id", id) });
        }
    }
}
