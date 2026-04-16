using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GunsApi.UserManModule
{
    public sealed class UserMan : IEquatable<UserMan>
    {
        public const int UserNameMaxLen = 100;
        public const int UserPassMaxLen = 150;

        private int? _userId;
        private string? _userName = string.Empty;
        private string? _userPass = string.Empty;
        private int? _userRoleId;
        private string? _userRole;
        private string? _userEmail = string.Empty;  

        public UserMan() { }

        public UserMan(int userId, string userName, string userPass, int userRoleId, string userRole, string userEmail)
        {
            this.UserId = userId;
            this.UserName = userName;
            this.UserPass = userPass;
            this.UserRoleId = userRoleId;
            this.UserRole = userRole;
            this.UserEmail = userEmail; 
        }

        /// <summary>
        /// Gets or sets the UserId.
        /// </summary>
        public int UserId
        {
            get => _userId ?? 0;
            set
            {
                _userId = value;
            }
        }

        /// <summary>
        /// Gets or sets the UserName.
        /// Maximum length: 100 characters.
        /// </summary>
        [StringLength(UserNameMaxLen)]
        public string UserName
        {
            get => _userName ?? string.Empty;
            set
            {
                var __s = NormalizeSpaces(value);
                if (__s.Length > UserNameMaxLen)
                    throw new ArgumentException($"UserName exceeds {UserNameMaxLen} characters (got {__s.Length}).");
                _userName = __s;
            }
        }

        /// <summary>
        /// Gets or sets the UserPass (hashed password).
        /// Maximum length: 150 characters.
        /// </summary>
        [StringLength(UserPassMaxLen)]
        public string UserPass
        {
            get => _userPass ?? string.Empty;
            set
            {
                if (value != null && value.Length > UserPassMaxLen)
                    throw new ArgumentException($"UserPass exceeds {UserPassMaxLen} characters (got {value.Length}).");
                _userPass = value ?? string.Empty;
            }
        }

        /// <summary>
        /// Gets or sets the UserRoleId.
        /// </summary>
        public int UserRoleId
        {
            get => _userRoleId ?? 0;
            set
            {
                _userRoleId = value;
            }
        }

        public string UserRole
        {
            get => _userRole ?? string.Empty;

            set
            {
                _userRole = value;
            }
        }

        public string UserEmail
        {
            get => _userEmail ?? string.Empty;
            set
            {
                _userEmail = value;
            }
        }      


        /// <summary>
        /// Validate using DataAnnotations and semantic rules; returns errors (empty list means valid).
        /// </summary>
        public IReadOnlyList<ValidationResult> Validate()
        {
            var ctx = new ValidationContext(this);
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(this, ctx, results, validateAllProperties: true);
            return results;
        }

        public override string ToString() => $"UserMan[UserId={UserId}, UserName=\"{UserName}\", UserRoleId={UserRoleId}]";

        public bool Equals(UserMan? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            if (UserId > 0 || other.UserId > 0) return UserId == other.UserId;
            return string.Equals(UserName, other.UserName, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object? obj) => Equals(obj as UserMan);
        
        public override int GetHashCode()
        {
            if (UserId > 0) return UserId.GetHashCode();
            return HashCode.Combine(UserName.ToUpperInvariant());
        }

        private static string NormalizeSpaces(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var trimmed = input.Trim();
            var parts = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(' ', parts);
        }
    }
}