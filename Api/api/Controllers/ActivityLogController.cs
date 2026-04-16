using GunsApi.ActivityLogModules;
using GunsApi.SignalRHubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace GunsApi.Controllers
{
    [Authorize] // Require at least a valid user
    [Route("api/[controller]")]
    [ApiController]
    public class ActivityLogController : ControllerBase
    {
        private readonly IActivityLogRepository _repository;
        private readonly IHubContext<DashboardHub> _hubContext;

        public ActivityLogController(IActivityLogRepository repository, IHubContext<DashboardHub> hubContext)
        {
            _repository = repository;
            _hubContext = hubContext;
        }

        [HttpGet]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<ActionResult<IEnumerable<ActivityLog>>> GetAll()
        {
            var logs = await _repository.GetAllAsync();
            return Ok(logs);
        }

        [HttpGet("recent")]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<ActionResult<IEnumerable<ActivityLog>>> GetRecent([FromQuery] int count = 50)
        {
            var logs = await _repository.GetRecentAsync(count);
            return Ok(logs);
        }

        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<ActivityLog>>> GetMyLogs()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized("User ID not found in token.");

            var logs = await _repository.GetByUserIdAsync(int.Parse(userIdClaim));
            return Ok(logs);
        }

        [HttpGet("{id}")]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<ActionResult<ActivityLog>> GetById(int id)
        {
            var log = await _repository.GetByIdAsync(id);
            if (log == null) return NotFound();
            return Ok(log);
        }

        [HttpPost]
        public async Task<ActionResult<ActivityLog>> Create([FromBody] ActivityLog log)
        {
            if (log == null) return BadRequest("Log data is required");

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var roleClaim = User.FindFirst("user_role_id")?.Value;

            if (!string.IsNullOrEmpty(userIdClaim))
                log.UserId = int.Parse(userIdClaim);

            if (!string.IsNullOrEmpty(roleClaim))
            {
                log.UserRole = roleClaim switch
                {
                    "1" => "Admin",
                    "2" => "Staff",
                    "3" => "User",
                    _ => "Unknown"
                };
            }

            await _repository.AddAsync(log);

            // Broadcast to SignalR clients based on visibility
            if (log.VisibilityLevel == "admin")
            {
                await _hubContext.Clients.Group("AdminContent").SendAsync("ReceiveActivityLog", log);
            }
            else if (log.VisibilityLevel == "staff" || string.IsNullOrEmpty(log.VisibilityLevel))
            {
                await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);
            }
            else if (log.VisibilityLevel == "all")
            {
                await _hubContext.Clients.All.SendAsync("ReceiveActivityLog", log);
            }
            else if (log.VisibilityLevel == "private" && log.TargetUserId.HasValue)
            {
                await _hubContext.Clients.Group($"User_{log.TargetUserId.Value}").SendAsync("ReceiveActivityLog", log);
            }

            return CreatedAtAction(nameof(GetById), new { id = log.ActivityId }, log);
        }
    }
}
