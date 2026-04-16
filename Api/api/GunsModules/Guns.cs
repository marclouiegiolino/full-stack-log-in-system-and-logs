using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using GunsApi.ProductionYearModules;

namespace GunsApi.GunsModules
{
    public sealed class Gun : IEquatable<Gun>
    {
        private long? _gunId;
        private string? _gunName = string.Empty;
        private long? _gunTypeId;
        private string? _gunTypeName = string.Empty;
        private long? _manufacturerId;
        private string? _manufacturerName = string.Empty;
        private long? _caliberId;
        private string? _caliberName = string.Empty;

        private long? _productionYearId;
        private string? _productionYearDate = string.Empty;

        public Gun() { }

        public Gun(long gunId, string gunName, long gunTypeId, string gunTypeName,
                   long manufacturerId, string manufacturerName,
                   long caliberId, string caliberName, long productionYearId, string productionYearDate)
        {
            GunId = gunId;
            GunName = gunName;
            GunTypeId = gunTypeId;
            GunTypeName = gunTypeName;
            ManufacturerId = manufacturerId;
            ManufacturerName = manufacturerName;
            CaliberId = caliberId;
            CaliberName = caliberName;
            ProductionYearId = productionYearId;
            ProductionYearDate = productionYearDate; 
        }

        [JsonPropertyName("gun_id")]
        [JsonPropertyOrder(1)]
        public long GunId
        {
            get => _gunId ?? 0L;
            set => _gunId = value;
        }

        [JsonPropertyName("gun_name")]
        [JsonPropertyOrder(2)]
        public string GunName
        {
            get => _gunName ?? string.Empty;
            set => _gunName = NormalizeSpaces(value);
        }

        [JsonPropertyName("gunType_id")]
        [JsonPropertyOrder(3)]
        public long GunTypeId
        {
            get => _gunTypeId ?? 0L;
            set => _gunTypeId = value;
        }

        [JsonPropertyName("guntype_name")]
        [JsonPropertyOrder(4)]
        public string GunTypeName
        {
            get => _gunTypeName ?? string.Empty;
            set => _gunTypeName = NormalizeSpaces(value);
        }

        [JsonPropertyName("manufacturer_id")]
        [JsonPropertyOrder(5)]
        public long ManufacturerId
        {
            get => _manufacturerId ?? 0L;
            set => _manufacturerId = value;
        }

        [JsonPropertyName("manufacturer_name")]
        [JsonPropertyOrder(6)]
        public string ManufacturerName
        {
            get => _manufacturerName ?? string.Empty;
            set => _manufacturerName = NormalizeSpaces(value);
        }

        [JsonPropertyName("caliber_id")]
        [JsonPropertyOrder(7)]
        public long CaliberId
        {
            get => _caliberId ?? 0L;
            set => _caliberId = value;
        }

        [JsonPropertyName("caliber_name")]
        [JsonPropertyOrder(8)]
        public string CaliberName
        {
            get => _caliberName ?? string.Empty;
            set => _caliberName = NormalizeSpaces(value);
        }

        [JsonPropertyName("productionYear_id")]
        [JsonPropertyOrder(9)]
        public long ProductionYearId
        {
            get => _productionYearId ?? 0L;
            set => _productionYearId = value;
        }

        [JsonPropertyName("productionYear_date")]
        [JsonPropertyOrder(10)]
        public string ProductionYearDate
        {
            get => _productionYearDate ?? string.Empty;
            set => _productionYearDate = NormalizeSpaces(value);
        }


        private static string NormalizeSpaces(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var trimmed = input.Trim();
            var parts = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(' ', parts);
        }

        public bool Equals(Gun? other)
        {
            if (other is null) return false;
            return GunId == other.GunId;
        }

        public override bool Equals(object? obj) => Equals(obj as Gun);

        public override int GetHashCode() => GunId.GetHashCode();
    }
}