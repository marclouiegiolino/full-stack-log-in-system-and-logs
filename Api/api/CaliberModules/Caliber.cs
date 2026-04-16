using System;
using System.Text.Json.Serialization;

namespace GunsApi.CaliberModules
{
    public sealed class Caliber
    {
        private long? _caliberId;
        private string? _caliberName = string.Empty;

        public Caliber() { }

        public Caliber(long caliberId, string caliberName)
        {
            CaliberId = caliberId;
            CaliberName = caliberName;
        }

        [JsonPropertyName("caliber_id")]
        [JsonPropertyOrder(1)]
        public long CaliberId
        {
            get => _caliberId ?? 0L;
            set => _caliberId = value;
        }

        [JsonPropertyName("caliber_name")]
        [JsonPropertyOrder(2)]
        public string CaliberName
        {
            get => _caliberName ?? string.Empty;
            set => _caliberName = NormalizeSpaces(value);
        }

        private static string NormalizeSpaces(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            return System.Text.RegularExpressions.Regex.Replace(input.Trim(), @"\s+", " ");
        }
    }
}