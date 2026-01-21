namespace EventFlowPro.Api.Hubs
{
    public class StatsHub : Hub
    {
        public const string Group = "global";
        public override async Task OnConnectedAsync()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, Group);
            await base.OnConnectedAsync();
        }

        // Helper to push updated stats
        public static async Task BroadcastStatsAsync(IHubContext<StatsHub> hub, object payload)
        {
            await hub.Clients.Group(Group).SendAsync("statsUpdated", payload);
        }

        public static async Task BroadcastActivityAsync(IHubContext<StatsHub> hub, object payload)
        {
            await hub.Clients.Group(Group).SendAsync("activity", payload);
        }
    }
}