using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;

namespace GunsApi.Security
{
    public interface ISessionService
    {
        bool IsUserLoggedIn(int userId);
        void MarkUserLoggedIn(int userId, string token);
        void MarkUserLoggedOut(int userId);
        string? GetUserToken(int userId);
        bool IsTokenValid(int userId, string token);

        bool IsDeviceLoggedIn(string deviceId);
        void MarkDeviceLoggedIn(string deviceId, int userId);
        void MarkDeviceLoggedOut(string deviceId);
    }

    public class InMemorySessionService : ISessionService
    {
        private record SessionEntry(string Token, DateTime ExpiresAt);

        private readonly ConcurrentDictionary<int, SessionEntry> _activeSessions = new();
        private readonly ConcurrentDictionary<string, int> _deviceSessions = new();

        public bool IsUserLoggedIn(int userId)
        {
            if (!_activeSessions.TryGetValue(userId, out var entry))
                return false;

            // Treat expired tokens as logged out
            if (entry.ExpiresAt <= DateTime.UtcNow)
            {
                _activeSessions.TryRemove(userId, out _);
                return false;
            }

            return true;
        }

        public void MarkUserLoggedIn(int userId, string token)
        {
            var expiry = ExtractExpiry(token);
            _activeSessions[userId] = new SessionEntry(token, expiry);
        }

        public void MarkUserLoggedOut(int userId)
        {
            _activeSessions.TryRemove(userId, out _);
        }

        public string? GetUserToken(int userId)
        {
            return _activeSessions.TryGetValue(userId, out var entry) ? entry.Token : null;
        }

        public bool IsTokenValid(int userId, string token)
        {
            if (!_activeSessions.TryGetValue(userId, out var entry))
                return false;

            if (entry.Token != token || entry.ExpiresAt <= DateTime.UtcNow)
            {
                _activeSessions.TryRemove(userId, out _);
                return false;
            }

            return true;
        }

        public bool IsDeviceLoggedIn(string deviceId)
        {
            return _deviceSessions.ContainsKey(deviceId);
        }

        public void MarkDeviceLoggedIn(string deviceId, int userId)
        {
            _deviceSessions[deviceId] = userId;
        }

        public void MarkDeviceLoggedOut(string deviceId)
        {
            _deviceSessions.TryRemove(deviceId, out _);
        }

        /// <summary>
        /// Called by the background cleanup service. Returns the number of sessions removed.
        /// </summary>
        public int PurgeExpiredSessions()
        {
            var now = DateTime.UtcNow;
            var expiredUsers = _activeSessions
                .Where(kv => kv.Value.ExpiresAt <= now)
                .Select(kv => kv.Key)
                .ToList();

            foreach (var userId in expiredUsers)
                _activeSessions.TryRemove(userId, out _);

            // Also clean up orphaned device sessions whose user no longer has an active session
            var activeUserIds = _activeSessions.Keys.ToHashSet();
            var orphanedDevices = _deviceSessions
                .Where(kv => !activeUserIds.Contains(kv.Value))
                .Select(kv => kv.Key)
                .ToList();

            foreach (var deviceId in orphanedDevices)
                _deviceSessions.TryRemove(deviceId, out _);

            return expiredUsers.Count;
        }

        // ----------------------------------------------------------------
        // Helpers
        // ----------------------------------------------------------------
        private static DateTime ExtractExpiry(string token)
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();
                var jwt = handler.ReadJwtToken(token);
                return jwt.ValidTo; // already in UTC
            }
            catch
            {
                // Fallback: treat as expired immediately so it doesn't linger
                return DateTime.UtcNow;
            }
        }
    }
}