using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Cors;
using System.Linq;
using System.Security.Claims;
using GunsApi.UserManModule;
using GunsApi.Security;
using GunsApi.DTOs;
using GunsApi.ActivityLogModules;
using GunsApi.SignalRHubs;
using Microsoft.AspNetCore.SignalR;

namespace GunsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    [EnableCors("AllowAll")]
    [Authorize(Policy = "StaffAndAbove")]
    public class UserManController : ControllerBase
    {
        private readonly IUserManRepository _repository;
        private readonly IActivityLogRepository _activityLogRepository;
        private readonly IHubContext<DashboardHub> _hubContext;

        public UserManController(
            IUserManRepository repository,
            IActivityLogRepository activityLogRepository,
            IHubContext<DashboardHub> hubContext)
        {
            _repository = repository;
            _activityLogRepository = activityLogRepository;
            _hubContext = hubContext;
        }

        private int GetCurrentUserRoleId()
        {
            var roleClaim = User.FindFirst("user_role_id")?.Value;
            return int.TryParse(roleClaim, out int roleId) ? roleId : 0;
        }


        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserMan>>> GetAll()
        {
            try
            {
                var currentRoleId = GetCurrentUserRoleId();
                IEnumerable<UserMan> result;

                if (currentRoleId == 1)
                {
                    result = await _repository.GetAllAsync();
                }
                else if (currentRoleId == 2)
                {
                    result = await _repository.GetByUserRoleIdAsync(3);
                }
                else
                {
                    return Forbid();
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UserMan>> GetById(int id)
        {
            try
            {
                var currentRoleId = GetCurrentUserRoleId();
                var user = await _repository.GetByIdAsync(id);

                if (user == null)
                    return NotFound(new { message = "User not found" });

                if (currentRoleId == 2 && user.UserRoleId != 3)
                {
                    return NotFound(new { message = "User not found" });
                }

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }


        [HttpPut("{id}")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Username))
                    return BadRequest(new { message = "Username is required" });

                if (request.UserRoleId < 1 || request.UserRoleId > 3)
                    return BadRequest(new { message = "Invalid role ID" });

                var existingUser = await _repository.GetByIdAsync(id);
                if (existingUser == null)
                    return NotFound(new { message = "User not found" });

                existingUser.UserName = request.Username;
                existingUser.UserRoleId = request.UserRoleId;

                if (!string.IsNullOrWhiteSpace(request.Password))
                {
                    existingUser.UserPass = PasswordHasher.Hash(request.Password);
                }

                await _repository.UpdateAsync(existingUser);

                // Log activity
                var updaterIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var log = new ActivityLog
                {
                    UserId = updaterIdClaim != null ? int.Parse(updaterIdClaim) : 0,
                    UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
                    Activity = "UPDATED_USER",
                    Modules = "UserManagement",
                    Description = $"Updated account settings for user: {existingUser.UserName}",
                    VisibilityLevel = "admin",
                    UserAgent = Request.Headers["User-Agent"].ToString()
                };
                await _activityLogRepository.AddAsync(log);
                await _hubContext.Clients.Group("AdminContent").SendAsync("ReceiveActivityLog", log);

                return Ok(new { message = "User updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var existingUser = await _repository.GetByIdAsync(id);
                if (existingUser == null)
                    return NotFound(new { message = "User not found" });

                await _repository.DeleteAsync(id);

                // Log activity
                var deleterIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var log = new ActivityLog
                {
                    UserId = deleterIdClaim != null ? int.Parse(deleterIdClaim) : 0,
                    UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
                    Activity = "DELETED_USER",
                    Modules = "UserManagement",
                    Description = $"Terminated user account: {existingUser.UserName}",
                    VisibilityLevel = "admin",
                    UserAgent = Request.Headers["User-Agent"].ToString()
                };
                await _activityLogRepository.AddAsync(log);
                await _hubContext.Clients.Group("AdminContent").SendAsync("ReceiveActivityLog", log);

                return Ok(new { message = "User deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}