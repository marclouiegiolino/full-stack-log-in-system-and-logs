using System;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace GunsApi.GuntypeModules
{
    public sealed class GunType : IEquatable<GunType>
    {
        private string _gunTypeName = string.Empty;

        public GunType() { }

        public GunType(long gunTypeId, string gunTypeName)
        {
            GunTypeId = gunTypeId;
            GunTypeName = gunTypeName;
        }

        [JsonPropertyName("gunType_id")]
        public long GunTypeId { get; set; }

        [JsonPropertyName("guntype_name")]
        public string GunTypeName
        {
            get => _gunTypeName;
            set => _gunTypeName = NormalizeSpaces(value);
        }

        private static string NormalizeSpaces(string input)
        {
            return string.IsNullOrWhiteSpace(input)
                ? string.Empty
                : Regex.Replace(input.Trim(), @"\s+", " ");
        }

        public bool Equals(GunType? other)
        {
            if (other is null)
                return false;

            return GunTypeId == other.GunTypeId &&
                   string.Equals(GunTypeName, other.GunTypeName, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as GunType);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(
                GunTypeId,
                StringComparer.OrdinalIgnoreCase.GetHashCode(GunTypeName)
            );
        }
    }
}