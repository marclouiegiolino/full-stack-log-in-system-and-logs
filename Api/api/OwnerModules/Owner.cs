using System;
using System.Text.Json.Serialization;

namespace GunsApi.OwnerModules
{
    public sealed class Owner
    {
        private long? _ownerId;
        private string? _firstName = string.Empty;
        private string? _lastName = string.Empty;
        private string? _department = string.Empty;
        private long? _gunId;
        private string? _gunName = string.Empty;
        private string? _gunTypeName = string.Empty;
        private string? _caliberName = string.Empty;
        private long? _userId;
        private string? _userName = string.Empty;
        private long? _userRoleId;
        private string? _userRole = string.Empty;
       
        public Owner() { }
    
        public Owner(long ownerId, string firstName, string lastName, string department, long? gunId = null, long? userId = null, string? userName = null, long? userRoleId = null, string? userRole = null)
        {
            OwnerId = ownerId;
            FirstName = firstName;
            LastName = lastName;
            Department = department;
            GunId = gunId;
            UserId = userId;
            UserName = userName ?? string.Empty;
            UserRoleId = userRoleId;
            UserRole = userRole ?? string.Empty;
        }

        [JsonPropertyName("owner_id")]
        [JsonPropertyOrder(1)]
        public long OwnerId
        {
            get => _ownerId ?? 0L;
            set => _ownerId = value;
        }

        [JsonPropertyName("first_name")]
        [JsonPropertyOrder(2)]
        public string FirstName
        {
            get => _firstName ?? string.Empty;
            set => _firstName = NormalizeSpaces(value);
        }

        [JsonPropertyName("last_name")]
        [JsonPropertyOrder(3)]
        public string LastName
        {
            get => _lastName ?? string.Empty;
            set => _lastName = NormalizeSpaces(value);
        }

        [JsonPropertyName("department")]
        [JsonPropertyOrder(4)]
        public string Department
        {
            get => _department ?? string.Empty;
            set => _department = NormalizeSpaces(value);
        }

        [JsonPropertyName("gun_id")]
        [JsonPropertyOrder(5)]
        public long? GunId
        {
            get => _gunId;
            set => _gunId = value;
        }

        [JsonPropertyName("gun_name")]
        [JsonPropertyOrder(6)]
        public string GunName
        {
            get => _gunName ?? string.Empty;
            set => _gunName = value ?? string.Empty;
        }

        [JsonPropertyName("guntype_name")]
        [JsonPropertyOrder(7)]
        public string GunTypeName
        {
            get => _gunTypeName ?? string.Empty;
            set => _gunTypeName = value ?? string.Empty;
        }

        [JsonPropertyName("caliber_name")]
        [JsonPropertyOrder(8)]
        public string CaliberName
        {
            get => _caliberName ?? string.Empty;
            set => _caliberName = value ?? string.Empty;
        }

        [JsonPropertyName("UserId")]
        [JsonPropertyOrder(9)]
        public long? UserId
        {
            get => _userId;
            set => _userId = value;
        }

        [JsonPropertyName("UserName")]
        [JsonPropertyOrder(10)]
        public string UserName
        {
            get => _userName ?? string.Empty;
            set => _userName = value ?? string.Empty;
        }

        [JsonPropertyName("UserRoleId")]
        [JsonPropertyOrder(11)]
        public long? UserRoleId
        {
            get => _userRoleId;
            set => _userRoleId = value;
        }

        [JsonPropertyName("UserRole")]
        [JsonPropertyOrder(12)]
        public string UserRole
        {
            get => _userRole ?? string.Empty;
            set => _userRole = value ?? string.Empty;
        }


        private static string NormalizeSpaces(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            return System.Text.RegularExpressions.Regex.Replace(input.Trim(), @"\s+", " ");
        }
    }
}