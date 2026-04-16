using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using GunsApi.UserManModule;

namespace GunsApi.Security
{
    public interface IJwtTokenService
    {
        /// <summary>Generates a short-lived access token (configured via Jwt:ExpirationMinutes).</summary>
        string GenerateToken(UserMan user);

        /// <summary>Duration of an access token — used by the refresh endpoint.</summary>
        TimeSpan AccessTokenLifetime { get; }

        /// <summary>Duration after which a refresh token expires.</summary>
        TimeSpan RefreshTokenLifetime { get; }

        /// <summary>
        /// Extracts the user ID from an access token WITHOUT validating lifetime,
        /// so that an expired token can still be used to identify the caller during refresh.
        /// </summary>
        int? GetUserIdFromExpiredToken(string token);
    }

    public class JwtTokenService : IJwtTokenService
    {
        private readonly IConfiguration _configuration;
        private readonly string _secretKey;
        private readonly string _issuer;
        private readonly string _audience;

        public TimeSpan AccessTokenLifetime { get; }
        public TimeSpan RefreshTokenLifetime { get; }

        public JwtTokenService(IConfiguration configuration)
        {
            _configuration = configuration;
            _secretKey   = _configuration["Jwt:Key"]      ?? "p7XJ9qA4tZf2LwR8mC0uVbN6yHkT3sPdQ5rE";
            _issuer      = _configuration["Jwt:Issuer"]   ?? "ContactDB-API";
            _audience    = _configuration["Jwt:Audience"] ?? "ContactDB-Client";

            int expirationMinutes = int.TryParse(
                _configuration["Jwt:ExpirationMinutes"], out int exp) ? exp : 15;

            int refreshDays = int.TryParse(
                _configuration["Jwt:RefreshTokenDays"], out int rDays) ? rDays : 7;

            AccessTokenLifetime  = TimeSpan.FromMinutes(expirationMinutes);
            RefreshTokenLifetime = TimeSpan.FromDays(refreshDays);
        }

        public string GenerateToken(UserMan user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_secretKey);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim("user_role_id", user.UserRoleId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject            = new ClaimsIdentity(claims),
                Expires            = DateTime.UtcNow.Add(AccessTokenLifetime),
                Issuer             = _issuer,
                Audience           = _audience,
                SigningCredentials  = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public int? GetUserIdFromExpiredToken(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(_secretKey);

                // Validate everything EXCEPT lifetime
                var parameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey        = new SymmetricSecurityKey(key),
                    ValidateIssuer          = true,
                    ValidIssuer             = _issuer,
                    ValidateAudience        = true,
                    ValidAudience           = _audience,
                    ValidateLifetime        = false   // <-- allow expired tokens
                };

                var principal = tokenHandler.ValidateToken(token, parameters, out _);
                var idClaim   = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return int.TryParse(idClaim, out int userId) ? userId : null;
            }
            catch
            {
                return null;
            }
        }
    }
}