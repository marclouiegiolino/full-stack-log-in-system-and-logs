using System.Text.Json.Serialization;

namespace GunsApi.NotificationModule
{
    public sealed class Notification
    {
        public Notification() { }

        [JsonPropertyName("notification_id")]
        [JsonPropertyOrder(1)]
        public int NotificationId { get; set; }

        [JsonPropertyName("title")]
        [JsonPropertyOrder(2)]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        [JsonPropertyOrder(3)]
        public string Message { get; set; } = string.Empty;

        /// <summary>NULL = target by role or broadcast to all</summary>
        [JsonPropertyName("target_user_id")]
        [JsonPropertyOrder(4)]
        public int? TargetUserId { get; set; }

        /// <summary>NULL = all roles; 1 = Admin; 2 = Staff; 3 = User</summary>
        [JsonPropertyName("target_role_id")]
        [JsonPropertyOrder(5)]
        public int? TargetRoleId { get; set; }

        [JsonPropertyName("is_read")]
        [JsonPropertyOrder(6)]
        public bool IsRead { get; set; } = false;

        [JsonPropertyName("created_by_user_id")]
        [JsonPropertyOrder(7)]
        public int CreatedByUserId { get; set; }

        [JsonPropertyName("created_at")]
        [JsonPropertyOrder(8)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
