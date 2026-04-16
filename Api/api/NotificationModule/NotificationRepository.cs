using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using GunsApi.Main;

namespace GunsApi.NotificationModule
{
    public class NotificationRepository : BaseRepository, INotificationRepository
    {
        public NotificationRepository(MyCon dbConnection) : base(dbConnection) { }

        private Notification MapReader(DbDataReader reader)
        {
            return new Notification
            {
                NotificationId = !reader.IsDBNull(reader.GetOrdinal("notification_id")) ? Convert.ToInt32(reader["notification_id"]) : 0,
                Title = reader["title"]?.ToString() ?? "",
                Message = reader["message"]?.ToString() ?? "",
                TargetUserId = !reader.IsDBNull(reader.GetOrdinal("target_user_id")) ? Convert.ToInt32(reader["target_user_id"]) : (int?)null,
                TargetRoleId = !reader.IsDBNull(reader.GetOrdinal("target_role_id")) ? Convert.ToInt32(reader["target_role_id"]) : (int?)null,
                IsRead = !reader.IsDBNull(reader.GetOrdinal("is_read")) && Convert.ToBoolean(reader["is_read"]),
                CreatedByUserId = !reader.IsDBNull(reader.GetOrdinal("created_by_user_id")) ? Convert.ToInt32(reader["created_by_user_id"]) : 0,
                CreatedAt = !reader.IsDBNull(reader.GetOrdinal("created_at")) ? Convert.ToDateTime(reader["created_at"]) : DateTime.Now
            };
        }

        private const string SelectSql = @"
            SELECT 
                notification_id, title, message, target_user_id, target_role_id, is_read, created_by_user_id, created_at
            FROM Notification";   // Assuming the existing table script was run

        public async Task<IEnumerable<Notification>> GetAllAsync()
        {
            string sql = SelectSql + " ORDER BY created_at DESC";
            return await ExecuteReaderToListAsync(sql, MapReader);
        }

        public async Task<IEnumerable<Notification>> GetByTargetUserIdAsync(int targetUserId)
        {
            string sql = SelectSql + " WHERE target_user_id = @targetUserId OR target_user_id IS NULL ORDER BY created_at DESC";
            return await ExecuteReaderToListAsync(sql, MapReader, new[] { CreateParameter("targetUserId", targetUserId) });
        }

        public async Task<Notification?> GetByIdAsync(int id)
        {
            string sql = SelectSql + " WHERE notification_id = @id";
            var items = await ExecuteReaderToListAsync(sql, MapReader, new[] { CreateParameter("id", id) });
            return items.FirstOrDefault();
        }

        public async Task AddAsync(Notification entity)
        {
            string sql = @"INSERT INTO Notification (title, message, target_user_id, target_role_id, is_read, created_by_user_id, created_at) 
                           OUTPUT INSERTED.notification_id 
                           VALUES (@title, @message, @target_user_id, @target_role_id, @is_read, @created_by_user_id, @created_at)";

            var result = await ExecuteScalarAsync<int>(sql, new[]
            {
                CreateParameter("title", entity.Title),
                CreateParameter("message", entity.Message),
                CreateParameter("target_user_id", entity.TargetUserId.HasValue ? (object)entity.TargetUserId.Value : DBNull.Value),
                CreateParameter("target_role_id", entity.TargetRoleId.HasValue ? (object)entity.TargetRoleId.Value : DBNull.Value),
                CreateParameter("is_read", entity.IsRead),
                CreateParameter("created_by_user_id", entity.CreatedByUserId),
                CreateParameter("created_at", entity.CreatedAt == default ? DateTime.Now : entity.CreatedAt)
            });
            entity.NotificationId = result;
        }

        public async Task MarkAsReadAsync(int id)
        {
            string sql = "UPDATE Notification SET is_read = 1 WHERE notification_id = @id";
            await ExecuteNonQueryAsync(sql, new[] { CreateParameter("id", id) });
        }

        public async Task DeleteAsync(int id)
        {
            string sql = "DELETE FROM Notification WHERE notification_id = @id";
            await ExecuteNonQueryAsync(sql, new[] { CreateParameter("id", id) });
        }
    }
}
