using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using GunsApi.Main;

namespace GunsApi.ActivityLogModules
{
    public class ActivityLogRepository : BaseRepository, IActivityLogRepository
    {
        public ActivityLogRepository(MyCon dbConnection) : base(dbConnection) { }

        private ActivityLog MapReader(DbDataReader reader)
        {
            return new ActivityLog
            {
                ActivityId = !reader.IsDBNull(reader.GetOrdinal("activity_id")) ? Convert.ToInt32(reader["activity_id"]) : 0,
                UserId = !reader.IsDBNull(reader.GetOrdinal("UserId")) ? Convert.ToInt32(reader["UserId"]) : (int?)null,
                UserRole = reader["UserRole"]?.ToString() ?? "",
                Activity = reader["activity"]?.ToString() ?? "",
                Modules = reader["modules"]?.ToString() ?? "",
                Description = reader["description"]?.ToString() ?? "",
                TargetUserId = !reader.IsDBNull(reader.GetOrdinal("targetUser_id")) ? Convert.ToInt32(reader["targetUser_id"]) : (int?)null,
                TargetGunId = !reader.IsDBNull(reader.GetOrdinal("targetGun_id")) ? Convert.ToInt32(reader["targetGun_id"]) : (int?)null,
                UserAgent = reader["UserAgent"]?.ToString() ?? "",
                VisibilityLevel = reader["visibility_level"]?.ToString() ?? "staff",
                ActivityDate = !reader.IsDBNull(reader.GetOrdinal("activityDate")) ? Convert.ToDateTime(reader["activityDate"]) : DateTime.Now
            };
        }

        private const string SelectSql = @"
            SELECT 
                activity_id, UserId, UserRole, activity, modules, description,
                targetUser_id, targetGun_id, UserAgent, visibility_level, activityDate
            FROM activitylogs";

        public async Task<IEnumerable<ActivityLog>> GetAllAsync()
        {
            string sql = SelectSql + " ORDER BY activityDate DESC";
            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<IEnumerable<ActivityLog>> GetRecentAsync(int count)
        {
            string sql = $@"
            SELECT TOP (@count)
                activity_id, UserId, UserRole, activity, modules, description,
                targetUser_id, targetGun_id, UserAgent, visibility_level, activityDate
            FROM activitylogs
            ORDER BY activityDate DESC";
            
            return await ExecuteReaderToListAsync(sql, MapReader, new[] { CreateParameter("count", count) });
        }

        public async Task<IEnumerable<ActivityLog>> GetByUserIdAsync(int userId)
        {
            string sql = SelectSql + " WHERE UserId = @userId ORDER BY activityDate DESC";
            return await ExecuteReaderToListAsync(sql, MapReader, new[] { CreateParameter("userId", userId) });
        }

        public async Task<ActivityLog?> GetByIdAsync(int id)
        {
            string sql = SelectSql + " WHERE activity_id = @id";
            var items = await ExecuteReaderToListAsync(sql, MapReader, new[] { CreateParameter("id", id) });
            return items.FirstOrDefault();
        }

        public async Task AddAsync(ActivityLog entity)
        {
            string sql = @"INSERT INTO activitylogs 
                           (UserId, UserRole, activity, modules, description, targetUser_id, targetGun_id, UserAgent, visibility_level, activityDate) 
                           OUTPUT INSERTED.activity_id 
                           VALUES (@UserId, @UserRole, @activity, @modules, @description, @targetUser_id, @targetGun_id, @UserAgent, @visibility_level, @activityDate)";

            var result = await ExecuteScalarAsync<int>(sql, new[]
            {
                CreateParameter("UserId", entity.UserId.HasValue ? (object)entity.UserId.Value : DBNull.Value),
                CreateParameter("UserRole", entity.UserRole),
                CreateParameter("activity", entity.Activity),
                CreateParameter("modules", entity.Modules),
                CreateParameter("description", entity.Description),
                CreateParameter("targetUser_id", entity.TargetUserId.HasValue ? (object)entity.TargetUserId.Value : DBNull.Value),
                CreateParameter("targetGun_id", entity.TargetGunId.HasValue ? (object)entity.TargetGunId.Value : DBNull.Value),
                CreateParameter("UserAgent", entity.UserAgent),
                CreateParameter("visibility_level", entity.VisibilityLevel),
                CreateParameter("activityDate", entity.ActivityDate == default ? DateTime.Now : entity.ActivityDate)
            });
            entity.ActivityId = result;
        }
    }
}
