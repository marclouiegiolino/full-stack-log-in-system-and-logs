using System.Text.Json.Serialization;

namespace GunsApi.AssignedGunModule
{
    public sealed class AssignedGun
    {
        public AssignedGun() { }

        [JsonPropertyName("assignment_id")]
        [JsonPropertyOrder(1)]
        public int AssignmentId { get; set; }

        [JsonPropertyName("gun_id")]
        [JsonPropertyOrder(2)]
        public int GunId { get; set; }

        [JsonPropertyName("UserId")]
        [JsonPropertyOrder(3)]
        public int UserId { get; set; }

        [JsonPropertyName("assigned_by")]
        [JsonPropertyOrder(4)]
        public int AssignedBy { get; set; }

        [JsonPropertyName("dateAssigned")]
        [JsonPropertyOrder(5)]
        public DateTime DateAssigned { get; set; } = DateTime.Now;

        // ── Joined read-only fields ──────────────────────────────────────────
        [JsonPropertyName("gun_name")]
        [JsonPropertyOrder(6)]
        public string GunName { get; set; } = string.Empty;

        [JsonPropertyName("guntype_name")]
        [JsonPropertyOrder(7)]
        public string GunTypeName { get; set; } = string.Empty;

        [JsonPropertyName("caliber_name")]
        [JsonPropertyOrder(8)]
        public string CaliberName { get; set; } = string.Empty;

        [JsonPropertyName("UserName")]
        [JsonPropertyOrder(9)]
        public string UserName { get; set; } = string.Empty;

        [JsonPropertyName("assigned_by_username")]
        [JsonPropertyOrder(10)]
        public string AssignedByUsername { get; set; } = string.Empty;
    }
}
