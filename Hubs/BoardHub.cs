using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace RealtimeKanban.Hubs
{
    public class BoardHub : Hub
    {
        // track online users per board connection
        private static readonly ConcurrentDictionary<string, UserConnectionInfo> Connections = new ConcurrentDictionary<string, UserConnectionInfo>();

        public async Task JoinBoard(string boardId, string userName)
        {
            string groupName = "board-" + boardId;
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            Connections[Context.ConnectionId] = new UserConnectionInfo
            {
                BoardId = boardId,
                UserName = userName,
                ConnectionId = Context.ConnectionId
            };

            await SendPresence(boardId);
        }

        public async Task LeaveBoard(string boardId)
        {
            string groupName = "board-" + boardId;
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

            Connections.TryRemove(Context.ConnectionId, out _);
            await SendPresence(boardId);
        }

        public async Task StartEditing(string boardId, string cardId, string userName)
        {
            await Clients.OthersInGroup("board-" + boardId).SendAsync("UserEditing", cardId, userName);
        }

        public async Task StopEditing(string boardId, string cardId)
        {
            await Clients.OthersInGroup("board-" + boardId).SendAsync("UserStoppedEditing", cardId);
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (Connections.TryRemove(Context.ConnectionId, out var info))
            {
                await SendPresence(info.BoardId);
            }

            await base.OnDisconnectedAsync(exception);
        }

        private async Task SendPresence(string boardId)
        {
            var users = Connections.Values
                .Where(c => c.BoardId == boardId)
                .Select(c => c.UserName)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            await Clients.Group("board-" + boardId).SendAsync("PresenceUpdated", users);
        }
    }

    public class UserConnectionInfo
    {
        public string BoardId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string ConnectionId { get; set; } = string.Empty;
    }
}
