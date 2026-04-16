using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using System.Security.Claims;
using GunsApi.UserManModule;
using GunsApi.Security;
using GunsApi.DTOs;

namespace GunsApi.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [EnableCors("AllowAll")]
    public class AuthController : ControllerBase
    {
        private readonly IUserManRepository _userRepository;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly ISessionService _sessionService;
        private readonly IRefreshTokenStore _refreshTokenStore;

        public AuthController(
            IUserManRepository userRepository,
            IJwtTokenService jwtTokenService,
            ISessionService sessionService,
            IRefreshTokenStore refreshTokenStore)
        {
            _userRepository    = userRepository;
            _jwtTokenService   = jwtTokenService;
            _sessionService    = sessionService;
            _refreshTokenStore = refreshTokenStore;
        }

        // ----------------------------------------------------------------
        // Helpers
        // ----------------------------------------------------------------
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : 0;
        }

        private int GetCurrentUserRoleId()
        {
            var roleClaim = User.FindFirst("user_role_id")?.Value;
            return int.TryParse(roleClaim, out int roleId) ? roleId : 0;
        }

        /// <summary>
        /// Sets the HttpOnly access_token cookie with the token's own expiry embedded.
        /// </summary>
        private void SetAuthCookie(string token)
        {
            var options = new CookieOptions
            {
                HttpOnly = true,
                Secure   = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path     = "/",
                Expires  = DateTimeOffset.UtcNow.Add(_jwtTokenService.AccessTokenLifetime)
            };
            Response.Cookies.Append("access_token", token, options);
        }

        /// <summary>
        /// Sets the long-lived HttpOnly refresh_token cookie.
        /// </summary>
        private void SetRefreshCookie(string refreshToken)
        {
            var options = new CookieOptions
            {
                HttpOnly = true,
                Secure   = Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path     = "/api/auth/refresh",   // scoped so it's only sent to the refresh endpoint
                Expires  = DateTimeOffset.UtcNow.Add(_jwtTokenService.RefreshTokenLifetime)
            };
            Response.Cookies.Append("refresh_token", refreshToken, options);
        }

        private void ClearAuthCookies()
        {
            var expired = new CookieOptions
            {
                HttpOnly = true,
                Secure   = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path     = "/",
                Expires  = DateTimeOffset.UtcNow.AddDays(-1)
            };
            Response.Cookies.Append("access_token", string.Empty, expired);

            var expiredRefresh = new CookieOptions
            {
                HttpOnly = true,
                Secure   = Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path     = "/api/auth/refresh",
                Expires  = DateTimeOffset.UtcNow.AddDays(-1)
            };
            Response.Cookies.Append("refresh_token", string.Empty, expiredRefresh);
        }

        // =====================================================
        // REGISTER
        // =====================================================
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) ||
                string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Username and password are required.");

            var existingUser = await _userRepository.GetByUserNameAsync(dto.Username);
            if (existingUser != null)
                return Conflict("Username already exists.");

            var user = new UserMan
            {
                UserName   = dto.Username,
                UserPass   = PasswordHasher.Hash(dto.Password),
                UserRoleId = 3,
                UserEmail  = dto.Email
            };

            await _userRepository.AddAsync(user);

            var createdUser = await _userRepository.GetByUserNameAsync(dto.Username);
            if (createdUser != null)
            {
                string token        = _jwtTokenService.GenerateToken(createdUser);
                string refreshToken = _refreshTokenStore.GenerateRefreshToken(createdUser.UserId, _jwtTokenService.RefreshTokenLifetime);

                _sessionService.MarkUserLoggedIn(createdUser.UserId, token);
                SetAuthCookie(token);
                SetRefreshCookie(refreshToken);

                return Ok(new
                {
                    message    = "User registered successfully.",
                    token      = token,
                    userId     = createdUser.UserId,
                    username   = createdUser.UserName,
                    userRoleId = createdUser.UserRoleId,
                    expiresIn  = (int)_jwtTokenService.AccessTokenLifetime.TotalSeconds
                });
            }

            return Ok(new { message = "User registered successfully." });
        }

        // =====================================================
        // REGISTER ADMIN
        // =====================================================
        [HttpPost("register-admin")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> RegisterAdmin([FromBody] RegisterAdminRequest dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) ||
                string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Username and password are required.");

            if (dto.UserRoleId < 1 || dto.UserRoleId > 3)
                return BadRequest("Invalid role. Allowed roles: Admin (1), Staff (2), User (3).");

            var existingUser = await _userRepository.GetByUserNameAsync(dto.Username);
            if (existingUser != null)
                return Conflict("Username already exists.");

            var user = new UserMan
            {
                UserName   = dto.Username,
                UserPass   = PasswordHasher.Hash(dto.Password),
                UserRoleId = dto.UserRoleId,
                UserEmail  = dto.Email
            };

            await _userRepository.AddAsync(user);

            var createdUser = await _userRepository.GetByUserNameAsync(dto.Username);
            if (createdUser != null)
            {
                return Ok(new
                {
                    message    = "User registered successfully.",
                    userId     = createdUser.UserId,
                    username   = createdUser.UserName,
                    userRoleId = createdUser.UserRoleId
                });
            }

            return Ok(new { message = "User registered successfully." });
        }

        // =====================================================
        // LOGIN
        // =====================================================
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) ||
                string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Username and password are required.");

            var user = await _userRepository.GetByUserNameAsync(dto.Username);
            if (user == null)
                return Unauthorized("Invalid username or password.");

            bool isValid;
            if (PasswordHasher.IsHashed(user.UserPass))
            {
                isValid = PasswordHasher.Verify(user.UserPass, dto.Password);
            }
            else
            {
                isValid = string.Equals(user.UserPass, dto.Password, StringComparison.Ordinal);
                if (isValid)
                {
                    user.UserPass = PasswordHasher.Hash(dto.Password);
                    await _userRepository.UpdateAsync(user);
                }
            }

            if (!isValid)
                return Unauthorized("Invalid username or password.");

            // Device check policy
            string? deviceId = Request.Cookies["device_id"];
            if (!string.IsNullOrEmpty(deviceId))
            {
                if (_sessionService.IsDeviceLoggedIn(deviceId))
                    return Conflict(new { message = "Another device session is active. Please log out first." });
            }
            else
            {
                deviceId = Guid.NewGuid().ToString();
            }

            // Check if user is already logged in
            if (_sessionService.IsUserLoggedIn(user.UserId))
                return Conflict(new { message = "User is already logged in on another device." });

            // Issue tokens
            string token        = _jwtTokenService.GenerateToken(user);
            string refreshToken = _refreshTokenStore.GenerateRefreshToken(user.UserId, _jwtTokenService.RefreshTokenLifetime);

            _sessionService.MarkUserLoggedIn(user.UserId, token);
            _sessionService.MarkDeviceLoggedIn(deviceId, user.UserId);

            // Cookies
            var deviceOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure   = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path     = "/",
                Expires  = DateTimeOffset.UtcNow.AddDays(30)
            };
            Response.Cookies.Append("device_id", deviceId, deviceOptions);
            SetAuthCookie(token);
            SetRefreshCookie(refreshToken);

            return Ok(new
            {
                message    = "Login successful.",
                token      = token,
                userId     = user.UserId,
                username   = user.UserName,
                userRoleId = user.UserRoleId,
                expiresIn  = (int)_jwtTokenService.AccessTokenLifetime.TotalSeconds
            });
        }

        // =====================================================
        // REFRESH TOKEN  —  POST /api/auth/refresh
        // =====================================================
        /// <summary>
        /// Issues a new access token (and rotates the refresh token) when the caller
        /// presents a valid, non-expired refresh token.
        ///
        /// The client may send the expired access token in the Authorization header
        /// OR in the access_token cookie; we use it only to identify the user without
        /// enforcing its lifetime.  The refresh_token cookie (HttpOnly, path-scoped)
        /// carries the actual authority.
        /// </summary>
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            // 1. Grab the expired/current access token to identify the user
            string? accessToken =
                Request.Headers["Authorization"].ToString().Replace("Bearer ", "").Trim();
            if (string.IsNullOrEmpty(accessToken))
                accessToken = Request.Cookies["access_token"];

            if (string.IsNullOrEmpty(accessToken))
                return Unauthorized(new { code = "MISSING_TOKEN", message = "Access token is required." });

            int? userId = _jwtTokenService.GetUserIdFromExpiredToken(accessToken);
            if (userId == null)
                return Unauthorized(new { code = "INVALID_TOKEN", message = "Cannot parse access token." });

            // 2. Validate the refresh token (comes from HttpOnly cookie)
            string? refreshToken = Request.Cookies["refresh_token"];
            if (string.IsNullOrEmpty(refreshToken))
                return Unauthorized(new { code = "MISSING_REFRESH_TOKEN", message = "Refresh token cookie is missing." });

            bool isValid = _refreshTokenStore.ValidateRefreshToken(userId.Value, refreshToken, out _);
            if (!isValid)
                return Unauthorized(new { code = "INVALID_REFRESH_TOKEN", message = "Refresh token is invalid or expired. Please log in again." });

            // 3. Load user from DB to embed fresh claims
            var user = await _userRepository.GetByIdAsync(userId.Value);
            if (user == null)
                return Unauthorized(new { code = "USER_NOT_FOUND", message = "User no longer exists." });

            // 4. Issue a brand-new access token + rotated refresh token
            string newAccessToken  = _jwtTokenService.GenerateToken(user);
            string newRefreshToken = _refreshTokenStore.GenerateRefreshToken(user.UserId, _jwtTokenService.RefreshTokenLifetime);

            // Update session store with new access token
            _sessionService.MarkUserLoggedIn(user.UserId, newAccessToken);

            SetAuthCookie(newAccessToken);
            SetRefreshCookie(newRefreshToken);

            return Ok(new
            {
                message    = "Token refreshed successfully.",
                token      = newAccessToken,
                userId     = user.UserId,
                username   = user.UserName,
                userRoleId = user.UserRoleId,
                expiresIn  = (int)_jwtTokenService.AccessTokenLifetime.TotalSeconds
            });
        }

        // =====================================================
        // TOKEN STATUS  —  GET /api/auth/token-status
        // =====================================================
        /// <summary>
        /// Returns whether the current access token is valid and how many seconds remain.
        /// Useful for the frontend to decide when to proactively refresh.
        /// </summary>
        [HttpGet("token-status")]
        [Authorize]
        public IActionResult TokenStatus()
        {
            var expClaim = User.FindFirst("exp")?.Value;
            if (expClaim == null || !long.TryParse(expClaim, out long expUnix))
                return Ok(new { valid = false, secondsRemaining = 0 });

            var expiresAt      = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
            var secondsLeft    = (int)(expiresAt - DateTime.UtcNow).TotalSeconds;
            bool hasRefresh    = !string.IsNullOrEmpty(Request.Cookies["refresh_token"]);

            return Ok(new
            {
                valid            = secondsLeft > 0,
                secondsRemaining = Math.Max(secondsLeft, 0),
                expiresAt        = expiresAt,
                canRefresh       = hasRefresh
            });
        }

        // =====================================================
        // RESET PASSWORD
        // =====================================================
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.NewPassword))
                return BadRequest("Email and new password are required.");

            var user = await _userRepository.GetByEmailAsync(dto.Email);
            if (user == null)
                return BadRequest("No account found with that email address.");

            user.UserPass = PasswordHasher.Hash(dto.NewPassword);
            await _userRepository.UpdateAsync(user);

            // Force re-login after password reset
            _refreshTokenStore.RevokeRefreshToken(user.UserId);
            _sessionService.MarkUserLoggedOut(user.UserId);

            return Ok(new { message = "Password has been reset successfully. Please log in again." });
        }

        // =====================================================
        // CHANGE PASSWORD (Authenticated user)
        // =====================================================
        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest dto)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
                return Unauthorized("User not authenticated.");

            if (string.IsNullOrWhiteSpace(dto.CurrentPassword) ||
                string.IsNullOrWhiteSpace(dto.NewPassword))
                return BadRequest("Current password and new password are required.");

            var user = await _userRepository.GetByIdAsync(currentUserId);
            if (user == null)
                return NotFound("User not found.");

            bool isValid = PasswordHasher.IsHashed(user.UserPass)
                ? PasswordHasher.Verify(user.UserPass, dto.CurrentPassword)
                : string.Equals(user.UserPass, dto.CurrentPassword, StringComparison.Ordinal);

            if (!isValid)
                return BadRequest("Current password is incorrect.");

            user.UserPass = PasswordHasher.Hash(dto.NewPassword);
            await _userRepository.UpdateAsync(user);

            // Invalidate all tokens so user must re-login (security best practice)
            _refreshTokenStore.RevokeRefreshToken(currentUserId);
            _sessionService.MarkUserLoggedOut(currentUserId);
            ClearAuthCookies();

            return Ok(new { message = "Password changed successfully. Please log in again." });
        }

        // =====================================================
        // CHANGE EMAIL (Authenticated user)
        // =====================================================
        [HttpPost("change-email")]
        [Authorize]
        public async Task<IActionResult> ChangeEmail([FromBody] ChangeEmailRequest dto)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
                return Unauthorized("User not authenticated.");

            if (string.IsNullOrWhiteSpace(dto.NewEmail))
                return BadRequest("New email is required.");

            var user = await _userRepository.GetByIdAsync(currentUserId);
            if (user == null)
                return NotFound("User not found.");

            var existingUserWithEmail = await _userRepository.GetByEmailAsync(dto.NewEmail);
            if (existingUserWithEmail != null && existingUserWithEmail.UserId != currentUserId)
                return Conflict("Email is already in use by another account.");

            user.UserEmail = dto.NewEmail;
            await _userRepository.UpdateAsync(user);

            return Ok(new { message = "Email updated successfully.", newEmail = dto.NewEmail });
        }

        // =====================================================
        // GET CURRENT USER INFO
        // =====================================================
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser()
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
                return Unauthorized("User not authenticated.");

            var user = await _userRepository.GetByIdAsync(currentUserId);
            if (user == null)
                return NotFound("User not found.");

            return Ok(new
            {
                userId     = user.UserId,
                username   = user.UserName,
                userEmail  = user.UserEmail,
                userRoleId = user.UserRoleId
            });
        }

        // =====================================================
        // LOGOUT
        // =====================================================
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                _sessionService.MarkUserLoggedOut(userId);
                _refreshTokenStore.RevokeRefreshToken(userId);
            }

            string? deviceId = Request.Cookies["device_id"];
            if (!string.IsNullOrEmpty(deviceId))
                _sessionService.MarkDeviceLoggedOut(deviceId);

            ClearAuthCookies();

            return Ok(new { message = "Logged out successfully." });
        }
    }
}