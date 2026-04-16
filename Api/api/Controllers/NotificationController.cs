using GunsApi.NotificationModule;
using GunsApi.SignalRHubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace GunsApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationRepository _repository;
        private readonly IHubContext<DashboardHub> _hubContext;

        public NotificationController(INotificationRepository repository, IHubContext<DashboardHub> hubContext)
        {
            _repository = repository;
            _hubContext = hubContext;
        }

        [HttpGet]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetAll()
        {
            try
            {
                var notifications = await _repository.GetAllAsync();
                return Ok(notifications);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetMyNotifications()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized("User ID not found in token.");

                var notifications = await _repository.GetByTargetUserIdAsync(int.Parse(userIdClaim));
                return Ok(notifications);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Notification>> GetById(int id)
        {
            var notification = await _repository.GetByIdAsync(id);
            if (notification == null) return NotFound();

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var roleClaim = User.FindFirst("user_role_id")?.Value;

            // Only StaffAndAbove or the specific target user can view
            if (roleClaim == "3" && notification.TargetUserId.HasValue && notification.TargetUserId.ToString() != userIdClaim)
            {
                return Forbid();
            }

            return Ok(notification);
        }

        [HttpPost]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<ActionResult<Notification>> Create([FromBody] Notification notification)
        {
            if (notification == null) return BadRequest("Notification data is required");

            var creatorIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(creatorIdClaim))
                notification.CreatedByUserId = int.Parse(creatorIdClaim);

            await _repository.AddAsync(notification);

            // Broadcast notification via SignalR
            if (notification.TargetUserId.HasValue)
            {
                // Send directly to the target user
                await _hubContext.Clients.Group($"User_{notification.TargetUserId.Value}").SendAsync("ReceiveNotification", notification);
            }
            else if (notification.TargetRoleId.HasValue)
            {
                // Target a specific role group
                if (notification.TargetRoleId == 1 || notification.TargetRoleId == 2)
                    await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveNotification", notification);
                // Users with role 3 don't have a specific group unless we create one, this would fallback/be custom handled
            }
            else
            {
                // Broadcast to all
                await _hubContext.Clients.All.SendAsync("ReceiveNotification", notification);
            }

            return CreatedAtAction(nameof(GetById), new { id = notification.NotificationId }, notification);
        }

        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notification = await _repository.GetByIdAsync(id);
            if (notification == null) return NotFound();

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (notification.TargetUserId.HasValue && notification.TargetUserId.ToString() != userIdClaim)
            {
                return Forbid();
            }

            await _repository.MarkAsReadAsync(id);
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<IActionResult> Delete(int id)
        {
            var notification = await _repository.GetByIdAsync(id);
            if (notification == null) return NotFound();

            await _repository.DeleteAsync(id);
            return NoContent();
        }
    }
}
