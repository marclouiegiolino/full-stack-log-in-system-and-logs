using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;
using System.Security.Claims;
using System;
using System.Collections.Concurrent;

namespace GunsApi.SignalRHubs
{
    public class DashboardHub : Hub
    {
        // Thread-safe dictionary to maintain connection mappings if needed
        private static readonly ConcurrentDictionary<string, string> ConnectedUsers = new();

        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var roleId = Context.User?.FindFirst("user_role_id")?.Value;

            if (!string.IsNullOrEmpty(userId))
            {
                ConnectedUsers.TryAdd(Context.ConnectionId, userId);
                
                // Add user to their specific user group
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
            }

            if (!string.IsNullOrEmpty(roleId))
            {
                // Add user to role-based groups
                if (roleId == "1")
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "AdminContent");
                    await Groups.AddToGroupAsync(Context.ConnectionId, "StaffContent");
                }
                else if (roleId == "2")
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "StaffContent");
                }
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            ConnectedUsers.TryRemove(Context.ConnectionId, out _);
            
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var roleId = Context.User?.FindFirst("user_role_id")?.Value;

            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
            }

            if (!string.IsNullOrEmpty(roleId))
            {
                if (roleId == "1")
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "AdminContent");
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "StaffContent");
                }
                else if (roleId == "2")
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "StaffContent");
                }
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
