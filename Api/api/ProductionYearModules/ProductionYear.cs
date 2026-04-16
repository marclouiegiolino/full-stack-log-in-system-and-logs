using System;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace GunsApi.ProductionYearModules
{
    public sealed class ProductionYear : IEquatable<ProductionYear>
    {
        private string _productionYearDate = string.Empty;

        public ProductionYear() { }

        public ProductionYear(long productionYearId, string productionYearDate)
        {
            ProductionYearId = productionYearId;
            ProductionYearDate = productionYearDate;
        }
        

        [JsonPropertyName("productionYear_id")]
        public long ProductionYearId { get; set; }

        [JsonPropertyName("productionYear_date")]
        public string ProductionYearDate
        {
            get => _productionYearDate;
            set => _productionYearDate = NormalizeSpaces(value);
        }

        private static string NormalizeSpaces(string input)
        {
            return string.IsNullOrWhiteSpace(input)
                ? string.Empty
                : Regex.Replace(input.Trim(), @"\s+", " ");
        }

        public bool Equals(ProductionYear? other)
        {
            if (other is null)
                return false;

            return ProductionYearId == other.ProductionYearId &&
                   string.Equals(ProductionYearDate, other.ProductionYearDate, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as ProductionYear);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(
                ProductionYearId,
                StringComparer.OrdinalIgnoreCase.GetHashCode(ProductionYearDate)
            );
        }
    }
}