using System.Text.Json.Serialization;

namespace GunsApi.ActivityLogModules
{
    public sealed class ActivityLog
    {
        public ActivityLog() { }

        [JsonPropertyName("activity_id")]
        [JsonPropertyOrder(1)]
        public int ActivityId { get; set; }

        [JsonPropertyName("UserId")]
        [JsonPropertyOrder(2)]
        public int? UserId { get; set; }

        [JsonPropertyName("UserRole")]
        [JsonPropertyOrder(3)]
        public string UserRole { get; set; } = string.Empty;

        [JsonPropertyName("activity")]
        [JsonPropertyOrder(4)]
        public string Activity { get; set; } = string.Empty;

        [JsonPropertyName("modules")]
        [JsonPropertyOrder(5)]
        public string Modules { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        [JsonPropertyOrder(6)]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("targetUser_id")]
        [JsonPropertyOrder(7)]
        public int? TargetUserId { get; set; }

        [JsonPropertyName("targetGun_id")]
        [JsonPropertyOrder(8)]
        public int? TargetGunId { get; set; }

        [JsonPropertyName("UserAgent")]
        [JsonPropertyOrder(9)]
        public string UserAgent { get; set; } = string.Empty;

        /// <summary>
        /// Controls which SignalR group receives this log:
        /// "admin"   = admin-only group (role 1)
        /// "staff"   = admin + staff    (role 1, 2)
        /// "all"     = every authenticated user
        /// "private" = only the targetUser_id personal group
        /// </summary>
        [JsonPropertyName("visibility_level")]
        [JsonPropertyOrder(10)]
        public string VisibilityLevel { get; set; } = "staff";

        [JsonPropertyName("activityDate")]
        [JsonPropertyOrder(11)]
        public DateTime ActivityDate { get; set; } = DateTime.Now;
    }
}
