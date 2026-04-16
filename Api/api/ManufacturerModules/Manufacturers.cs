using System;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace GunsApi.ManufacturerModules
{
    public sealed class Manufacturer : IEquatable<Manufacturer>
    {
        private long? _manufacturerId;
        private string? _manufacturerName = string.Empty;

        public Manufacturer() { }

        public Manufacturer(long manufacturerId, string manufacturerName)
        {
            ManufacturerId = manufacturerId;
            ManufacturerName = manufacturerName;
        }

        [JsonPropertyName("manufacturer_id")]
        public long ManufacturerId
        {
            get => _manufacturerId ?? 0L;
            set => _manufacturerId = value;
        }

        [JsonPropertyName("manufacturer_name")]
        public string ManufacturerName
        {
            get => _manufacturerName ?? string.Empty;
            set => _manufacturerName = NormalizeSpaces(value);
        }

        private static string NormalizeSpaces(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            return Regex.Replace(input.Trim(), @"\s+", " ");
        }

        public bool Equals(Manufacturer? other)
        {
            if (other is null)
                return false;

            return ManufacturerId == other.ManufacturerId &&
                   string.Equals(ManufacturerName, other.ManufacturerName, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as Manufacturer);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(
                ManufacturerId,
                StringComparer.OrdinalIgnoreCase.GetHashCode(ManufacturerName)
            );
        }
    }
}