using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using GunsApi.Main;

namespace GunsApi.UserManModule
{
    public class UserManRepository : BaseRepository, IUserManRepository
    {
        public UserManRepository(MyCon dbConnection) : base(dbConnection) { }

        private UserMan MapReaderToUserMan(DbDataReader reader)
        {
            try
            {
                return new UserMan()
                {
                    UserId = reader.IsDBNull(reader.GetOrdinal("UserId")) ? 0 : reader.GetInt32(reader.GetOrdinal("UserId")),
                    UserName = reader.IsDBNull(reader.GetOrdinal("UserName")) ? string.Empty : reader.GetString(reader.GetOrdinal("UserName")),
                    UserPass = reader.IsDBNull(reader.GetOrdinal("UserPass")) ? string.Empty : reader.GetString(reader.GetOrdinal("UserPass")),
                    UserRoleId = reader.IsDBNull(reader.GetOrdinal("UserRoleId")) ? 0 : reader.GetInt32(reader.GetOrdinal("UserRoleId")),
                    UserRole = reader.IsDBNull(reader.GetOrdinal("UserRole")) ? string.Empty : reader.GetString(reader.GetOrdinal("UserRole")),
                    UserEmail = reader.IsDBNull(reader.GetOrdinal("UserEmail")) ? string.Empty : reader.GetString(reader.GetOrdinal("UserEmail"))    
                };
            }
            catch (Exception)
            {
                return new UserMan();
            }
        }

        /// <summary>
        /// Retrieves all entities from the database with role names
        /// </summary>
        public async Task<IEnumerable<UserMan>> GetAllAsync()
        {
            var sql = @"SELECT u.UserId, u.UserName, u.UserPass, u.UserRoleId, r.UserRole, u.UserEmail 
                        FROM UserMan u 
                        LEFT JOIN UserRole r ON u.UserRoleId = r.UserRoleId";
            return await ExecuteReaderToListAsync(sql, MapReaderToUserMan);
        }

        /// <summary>
        /// Retrieves an entity by UserId
        /// </summary>
        public async Task<UserMan?> GetByIdAsync(int userId)
        {
            var sql = @"SELECT u.UserId, u.UserName, u.UserPass, u.UserRoleId, r.UserRole, u.UserEmail 
                        FROM UserMan u 
                        LEFT JOIN UserRole r ON u.UserRoleId = r.UserRoleId
                        WHERE u.UserId = @userId";
            var results = await ExecuteReaderToListAsync(sql, MapReaderToUserMan, new[] { CreateParameter("userId", userId) });
            return results.FirstOrDefault();
        }

        /// <summary>
        /// Retrieves an entity by UserName
        /// </summary>
        public async Task<UserMan?> GetByUserNameAsync(string userName)
        {
            var sql = @"SELECT u.UserId, u.UserName, u.UserPass, u.UserRoleId, r.UserRole, u.UserEmail 
                        FROM UserMan u 
                        LEFT JOIN UserRole r ON u.UserRoleId = r.UserRoleId
                        WHERE u.UserName = @UserName";
            var results = await ExecuteReaderToListAsync(sql, MapReaderToUserMan, new[] { CreateParameter("UserName", userName) });
            return results.FirstOrDefault();
        }

        /// <summary>
        /// Retrieves all entities matching the UserRoleId
        /// </summary>
        public async Task<IEnumerable<UserMan>> GetByUserRoleIdAsync(int userRoleId)
        {
            var sql = @"SELECT u.UserId, u.UserName, u.UserPass, u.UserRoleId, r.UserRole, u.UserEmail 
                        FROM UserMan u 
                        LEFT JOIN UserRole r ON u.UserRoleId = r.UserRoleId
                        WHERE u.UserRoleId = @UserRoleId";
            return await ExecuteReaderToListAsync(sql, MapReaderToUserMan, new[] { CreateParameter("UserRoleId", userRoleId) });
        }

        /// <summary>
        /// Retrieves an entity by UserEmail
        /// </summary>
        public async Task<UserMan?> GetByEmailAsync(string email)
        {
            var sql = @"SELECT u.UserId, u.UserName, u.UserPass, u.UserRoleId, r.UserRole, u.UserEmail 
                        FROM UserMan u 
                        LEFT JOIN UserRole r ON u.UserRoleId = r.UserRoleId
                        WHERE u.UserEmail = @UserEmail";
            var results = await ExecuteReaderToListAsync(sql, MapReaderToUserMan, new[] { CreateParameter("UserEmail", email) });
            return results.FirstOrDefault();
        }

        /// <summary>
        /// Adds a new entity to the database
        /// </summary>
        public async Task AddAsync(UserMan entity)
        {
            var sql = "INSERT INTO UserMan (UserName, UserPass, UserRoleId, UserEmail) VALUES (@UserName, @UserPass, @UserRoleId, @UserEmail)";
            var dbParameters = new List<DbParameter>();
            dbParameters.Add(CreateParameter("UserName", entity.UserName));
            dbParameters.Add(CreateParameter("UserPass", entity.UserPass));
            dbParameters.Add(CreateParameter("UserRoleId", entity.UserRoleId));
            dbParameters.Add(CreateParameter("UserEmail", entity.UserEmail));
            await ExecuteNonQueryAsync(sql, dbParameters.ToArray());
        }

        /// <summary>
        /// Updates an existing entity in the database
        /// </summary>
        public async Task UpdateAsync(UserMan entity)
        {
            var sql = "UPDATE UserMan SET UserName = @UserName, UserPass = @UserPass, UserRoleId = @UserRoleId, UserEmail = @UserEmail WHERE UserId = @UserId";
            var dbParameters = new List<DbParameter>();
            dbParameters.Add(CreateParameter("UserId", entity.UserId));
            dbParameters.Add(CreateParameter("UserName", entity.UserName));
            dbParameters.Add(CreateParameter("UserPass", entity.UserPass));
            dbParameters.Add(CreateParameter("UserRoleId", entity.UserRoleId));
            dbParameters.Add(CreateParameter("UserEmail", entity.UserEmail));
            await ExecuteNonQueryAsync(sql, dbParameters.ToArray());
        }

        /// <summary>
        /// Deletes an entity from the database by its UserId
        /// </summary>
        public async Task DeleteAsync(int userId)
        {
            await ExecuteNonQueryAsync("DELETE FROM UserMan WHERE UserId = @UserId", new[] { CreateParameter("UserId", userId) });
        }
    }
}