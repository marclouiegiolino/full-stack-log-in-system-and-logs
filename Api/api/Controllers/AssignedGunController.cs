using GunsApi.AssignedGunModule;
using GunsApi.ActivityLogModules;
using GunsApi.SignalRHubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Security.Claims;



namespace GunsApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AssignedGunController : ControllerBase
    {
        private readonly IAssignedGunRepository _repository;
        private readonly IActivityLogRepository _activityLogRepository;
        private readonly IHubContext<DashboardHub> _hubContext;

        public AssignedGunController(
            IAssignedGunRepository repository, 
            IActivityLogRepository activityLogRepository,
            IHubContext<DashboardHub> hubContext)
        {
            _repository = repository;
            _activityLogRepository = activityLogRepository;
            _hubContext = hubContext;
        }

        [HttpGet]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var assignedGuns = await _repository.GetAllAsync();
                return Ok(assignedGuns);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyAssignments()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();

                var assignments = await _repository.GetByUserIdAsync(int.Parse(userIdClaim));
                return Ok(assignments);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<AssignedGun>> GetById(int id)
        {
            var assignment = await _repository.GetByIdAsync(id);
            if (assignment == null) return NotFound();
            
            // Check authorization: only staff/admin or the assigned user can view
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var roleClaim = User.FindFirst("user_role_id")?.Value;
            
            if (roleClaim == "3" && assignment.UserId.ToString() != userIdClaim)
            {
                return Forbid();
            }

            return Ok(assignment);
        }

        [HttpPost]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<ActionResult<AssignedGun>> Create([FromBody] AssignedGun assignment)
        {
            if (assignment == null) return BadRequest();

            var assignedByClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(assignedByClaim))
            {
                assignment.AssignedBy = int.Parse(assignedByClaim);
            }

            await _repository.AddAsync(assignment);
            
            // Fetch the populated instance (with names)
            var createdAssignment = await _repository.GetByIdAsync(assignment.AssignmentId);
            
            // Notify target user
            await _hubContext.Clients.Group($"User_{assignment.UserId}").SendAsync("ReceiveAssignmentUpdate", createdAssignment);
            
            // Notify staff/admin dashboard
            await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveAssignmentUpdate", createdAssignment);

            // Log activity
            var log = new ActivityLog
            {
                UserId = assignment.AssignedBy,
                UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
                Activity = "ASSIGNED_GUN",
                Modules = "AssignedGuns",
                Description = createdAssignment != null 
                    ? $"Assigned {createdAssignment.GunName} to {createdAssignment.UserName}"
                    : $"Assigned Gun ID {assignment.GunId} to User ID {assignment.UserId}",
                TargetUserId = assignment.UserId,
                TargetGunId = assignment.GunId,
                VisibilityLevel = "staff",
                UserAgent = Request.Headers["User-Agent"].ToString()
            };
            await _activityLogRepository.AddAsync(log);
            await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

            return CreatedAtAction(nameof(GetById), new { id = assignment.AssignmentId }, createdAssignment);
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "StaffAndAbove")]
        public async Task<IActionResult> Delete(int id)
        {
            var assignment = await _repository.GetByIdAsync(id);
            if (assignment == null) return NotFound();

            await _repository.DeleteAsync(id);

            // Notify clients of removal
            await _hubContext.Clients.Group($"User_{assignment.UserId}").SendAsync("ReceiveAssignmentRemoval", id);
            await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveAssignmentRemoval", id);

            // Log activity
            var log = new ActivityLog
            {
                UserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0"),
                UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
                Activity = "UNASSIGNED_GUN",
                Modules = "AssignedGuns",
                Description = $"Unassigned {assignment.GunName} from {assignment.UserName}",
                TargetUserId = assignment.UserId,
                TargetGunId = assignment.GunId,
                VisibilityLevel = "staff",
                UserAgent = Request.Headers["User-Agent"].ToString()
            };
            await _activityLogRepository.AddAsync(log);
            await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

            return NoContent();
        }
    }
}
