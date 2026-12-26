using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace NexusControl.Web.Hubs
{
    /// <summary>
    /// Server-to-dashboard push channel. Only signed-in admins may connect, and the hub exposes
    /// no client-invokable methods, so browsers can listen but cannot broadcast.
    /// Server code pushes updates through <see cref="IHubContext{DashboardHub}"/>, e.g.
    /// <c>hubContext.Clients.All.SendAsync(DashboardEvents.ReceiveAlert, message)</c>.
    /// </summary>
    [Authorize]
    public class DashboardHub : Hub
    {
    }

    public static class DashboardEvents
    {
        public const string ReceiveAlert = "ReceiveAlert";
        public const string UpdatePlayerCount = "UpdatePlayerCount";
    }
}
