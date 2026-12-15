using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MySqlConnector;
using RealtimeKanban.Data;
using RealtimeKanban.Hubs;
using RealtimeKanban.Models;

namespace RealtimeKanban.Controllers
{
    public class KanbanController : Controller
    {
        private readonly IHubContext<BoardHub> _hubContext;

        public KanbanController(IHubContext<BoardHub> hubContext)
        {
            _hubContext = hubContext;
        }

        private int? CurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        private async Task<string?> GetUserRoleAsync(MySqlConnection connection, int boardId, int userId)
        {
            string query = "SELECT role FROM board_members WHERE board_id = @boardId AND user_id = @userId LIMIT 1";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@boardId", boardId);
            cmd.Parameters.AddWithValue("@userId", userId);
            object? result = await cmd.ExecuteScalarAsync();
            return result == null ? null : result.ToString();
        }

        private async Task LogActivityAsync(MySqlConnection connection, int boardId, int? cardId, int userId, string action, string details)
        {
            string query = @"INSERT INTO activity_logs (board_id, card_id, user_id, action, details)
                             VALUES (@boardId, @cardId, @userId, @action, @details)";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@boardId", boardId);
            cmd.Parameters.AddWithValue("@cardId", (object?)cardId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@action", action);
            cmd.Parameters.AddWithValue("@details", details ?? "");
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task<Board?> GetBoardAsync(MySqlConnection connection, int boardId)
        {
            string query = @"SELECT b.board_id, b.title, b.owner_id, b.created_at, u.full_name AS owner_name
                             FROM boards b INNER JOIN users u ON u.user_id = b.owner_id
                             WHERE b.board_id = @id";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@id", boardId);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new Board
                {
                    BoardId = reader.GetInt32(reader.GetOrdinal("board_id")),
                    Title = reader.GetString(reader.GetOrdinal("title")),
                    OwnerId = reader.GetInt32(reader.GetOrdinal("owner_id")),
                    OwnerName = reader.GetString(reader.GetOrdinal("owner_name")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
                };
            }
            return null;
        }

        private async Task<List<BoardColumn>> GetColumnsAsync(MySqlConnection connection, int boardId)
        {
            var columns = new List<BoardColumn>();
            string query = "SELECT column_id, board_id, title, order_index FROM columns WHERE board_id = @boardId ORDER BY order_index";
            using (var cmd = new MySqlCommand(query, connection))
            {
                cmd.Parameters.AddWithValue("@boardId", boardId);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    columns.Add(new BoardColumn
                    {
                        ColumnId = reader.GetInt32(reader.GetOrdinal("column_id")),
                        BoardId = reader.GetInt32(reader.GetOrdinal("board_id")),
                        Title = reader.GetString(reader.GetOrdinal("title")),
                        OrderIndex = reader.GetInt32(reader.GetOrdinal("order_index"))
                    });
                }
            }

            foreach (var col in columns)
            {
                col.Cards = await GetCardsForColumnAsync(connection, col.ColumnId);
            }

            return columns;
        }

        private async Task<List<Card>> GetCardsForColumnAsync(MySqlConnection connection, int columnId)
        {
            var cards = new List<Card>();
            string query = @"SELECT c.card_id, c.column_id, c.title, c.description, c.position, c.assignee_id, c.version,
                                    c.created_by, c.created_at, c.updated_at,
                                    u.full_name AS assignee_name, cu.full_name AS creator_name
                             FROM cards c
                             LEFT JOIN users u ON u.user_id = c.assignee_id
                             INNER JOIN users cu ON cu.user_id = c.created_by
                             WHERE c.column_id = @columnId
                             ORDER BY c.position, c.card_id";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@columnId", columnId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                cards.Add(new Card
                {
                    CardId = reader.GetInt32(reader.GetOrdinal("card_id")),
                    ColumnId = reader.GetInt32(reader.GetOrdinal("column_id")),
                    Title = reader.GetString(reader.GetOrdinal("title")),
                    Description = reader.IsDBNull(reader.GetOrdinal("description")) ? "" : reader.GetString(reader.GetOrdinal("description")),
                    Position = reader.GetInt32(reader.GetOrdinal("position")),
                    AssigneeId = reader.IsDBNull(reader.GetOrdinal("assignee_id")) ? null : reader.GetInt32(reader.GetOrdinal("assignee_id")),
                    AssigneeName = reader.IsDBNull(reader.GetOrdinal("assignee_name")) ? "Unassigned" : reader.GetString(reader.GetOrdinal("assignee_name")),
                    Version = reader.GetInt32(reader.GetOrdinal("version")),
                    CreatedBy = reader.GetInt32(reader.GetOrdinal("created_by")),
                    CreatedByName = reader.GetString(reader.GetOrdinal("creator_name")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                    UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at"))
                });
            }
            return cards;
        }

        private async Task<List<BoardMember>> GetMembersAsync(MySqlConnection connection, int boardId)
        {
            var members = new List<BoardMember>();
            string query = @"SELECT bm.member_id, bm.board_id, bm.user_id, bm.role, u.full_name, u.email
                             FROM board_members bm
                             INNER JOIN users u ON u.user_id = bm.user_id
                             WHERE bm.board_id = @boardId
                             ORDER BY bm.role, u.full_name";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@boardId", boardId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                members.Add(new BoardMember
                {
                    MemberId = reader.GetInt32(reader.GetOrdinal("member_id")),
                    BoardId = reader.GetInt32(reader.GetOrdinal("board_id")),
                    UserId = reader.GetInt32(reader.GetOrdinal("user_id")),
                    Role = reader.GetString(reader.GetOrdinal("role")),
                    UserName = reader.GetString(reader.GetOrdinal("full_name")),
                    Email = reader.GetString(reader.GetOrdinal("email"))
                });
            }
            return members;
        }

        private async Task<List<ActivityLog>> GetActivitiesAsync(MySqlConnection connection, int boardId)
        {
            var logs = new List<ActivityLog>();
            string query = @"SELECT a.log_id, a.board_id, a.card_id, a.user_id, a.action, a.details, a.created_at, u.full_name
                             FROM activity_logs a
                             INNER JOIN users u ON u.user_id = a.user_id
                             WHERE a.board_id = @boardId
                             ORDER BY a.created_at DESC
                             LIMIT 20";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@boardId", boardId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                logs.Add(new ActivityLog
                {
                    LogId = reader.GetInt32(reader.GetOrdinal("log_id")),
                    BoardId = reader.GetInt32(reader.GetOrdinal("board_id")),
                    CardId = reader.IsDBNull(reader.GetOrdinal("card_id")) ? null : reader.GetInt32(reader.GetOrdinal("card_id")),
                    UserId = reader.GetInt32(reader.GetOrdinal("user_id")),
                    UserName = reader.GetString(reader.GetOrdinal("full_name")),
                    Action = reader.GetString(reader.GetOrdinal("action")),
                    Details = reader.GetString(reader.GetOrdinal("details")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
                });
            }
            return logs;
        }

        [HttpGet]
        public async Task<IActionResult> Board(int id, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string? role = await GetUserRoleAsync(connection, id, userId.Value);
            if (role == null)
            {
                TempData["ErrorMessage"] = "You do not have access to this board.";
                return RedirectToAction("Index", "Board");
            }

            var board = await GetBoardAsync(connection, id);
            if (board == null)
            {
                return RedirectToAction("Index", "Board");
            }

            var viewModel = new KanbanBoardViewModel
            {
                Board = board,
                Columns = await GetColumnsAsync(connection, id),
                Members = await GetMembersAsync(connection, id),
                Activities = await GetActivitiesAsync(connection, id),
                CurrentUserRole = role,
                CurrentUserId = userId.Value
            };

            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddColumn(int boardId, string title, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["ErrorMessage"] = "Column title is required.";
                return RedirectToAction("Board", new { id = boardId });
            }

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string? role = await GetUserRoleAsync(connection, boardId, userId.Value);
            if (role == null || role == "Viewer")
            {
                TempData["ErrorMessage"] = "You do not have permission to add columns.";
                return RedirectToAction("Board", new { id = boardId });
            }

            string maxQuery = "SELECT COALESCE(MAX(order_index), 0) FROM columns WHERE board_id = @boardId";
            int nextOrder = 1;
            using (var maxCmd = new MySqlCommand(maxQuery, connection))
            {
                maxCmd.Parameters.AddWithValue("@boardId", boardId);
                nextOrder = Convert.ToInt32(await maxCmd.ExecuteScalarAsync()) + 1;
            }

            string insert = "INSERT INTO columns (board_id, title, order_index) VALUES (@boardId, @title, @order)";
            using (var cmd = new MySqlCommand(insert, connection))
            {
                cmd.Parameters.AddWithValue("@boardId", boardId);
                cmd.Parameters.AddWithValue("@title", title.Trim());
                cmd.Parameters.AddWithValue("@order", nextOrder);
                await cmd.ExecuteNonQueryAsync();
            }

            await LogActivityAsync(connection, boardId, null, userId.Value, "Column Created", "Column '" + title.Trim() + "' was added.");

            await _hubContext.Clients.Group("board-" + boardId).SendAsync("BoardUpdated", "column-added");

            TempData["SuccessMessage"] = "Column added.";
            return RedirectToAction("Board", new { id = boardId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCard(int boardId, int columnId, string title, string description, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["ErrorMessage"] = "Card title is required.";
                return RedirectToAction("Board", new { id = boardId });
            }

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string? role = await GetUserRoleAsync(connection, boardId, userId.Value);
            if (role == null || role == "Viewer")
            {
                TempData["ErrorMessage"] = "You do not have permission to add cards.";
                return RedirectToAction("Board", new { id = boardId });
            }

            string maxQuery = "SELECT COALESCE(MAX(position), 0) FROM cards WHERE column_id = @columnId";
            int nextPos = 1;
            using (var maxCmd = new MySqlCommand(maxQuery, connection))
            {
                maxCmd.Parameters.AddWithValue("@columnId", columnId);
                nextPos = Convert.ToInt32(await maxCmd.ExecuteScalarAsync()) + 1;
            }

            string insert = @"INSERT INTO cards (column_id, title, description, position, assignee_id, version, created_by)
                              VALUES (@columnId, @title, @description, @position, @assigneeId, 1, @createdBy);
                              SELECT LAST_INSERT_ID();";
            int newCardId = 0;
            using (var cmd = new MySqlCommand(insert, connection))
            {
                cmd.Parameters.AddWithValue("@columnId", columnId);
                cmd.Parameters.AddWithValue("@title", title.Trim());
                cmd.Parameters.AddWithValue("@description", (description ?? "").Trim());
                cmd.Parameters.AddWithValue("@position", nextPos);
                cmd.Parameters.AddWithValue("@assigneeId", userId.Value);
                cmd.Parameters.AddWithValue("@createdBy", userId.Value);
                newCardId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await LogActivityAsync(connection, boardId, newCardId, userId.Value, "Created", "Card '" + title.Trim() + "' was created.");

            await _hubContext.Clients.Group("board-" + boardId).SendAsync("BoardUpdated", "card-added");

            TempData["SuccessMessage"] = "Card added.";
            return RedirectToAction("Board", new { id = boardId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveCard(int boardId, int cardId, int targetColumnId, int version, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null) return Unauthorized();

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string? role = await GetUserRoleAsync(connection, boardId, userId.Value);
            if (role == null || role == "Viewer")
            {
                return Forbid();
            }

            // concurrency check using version column
            string update = @"UPDATE cards SET column_id = @columnId, version = version + 1, updated_at = NOW()
                              WHERE card_id = @cardId AND version = @version";
            int rows = 0;
            using (var cmd = new MySqlCommand(update, connection))
            {
                cmd.Parameters.AddWithValue("@columnId", targetColumnId);
                cmd.Parameters.AddWithValue("@cardId", cardId);
                cmd.Parameters.AddWithValue("@version", version);
                rows = await cmd.ExecuteNonQueryAsync();
            }

            if (rows == 0)
            {
                return Conflict(new { message = "This card was updated by someone else. Please refresh the board." });
            }

            await LogActivityAsync(connection, boardId, cardId, userId.Value, "Moved", "Card was moved to another column.");

            await _hubContext.Clients.Group("board-" + boardId).SendAsync("BoardUpdated", "card-moved");

            return Ok(new { success = true });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCard(int boardId, int cardId, int columnId, string title, string description, int version, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["ErrorMessage"] = "Card title is required.";
                return RedirectToAction("Board", new { id = boardId });
            }

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string? role = await GetUserRoleAsync(connection, boardId, userId.Value);
            if (role == null || role == "Viewer")
            {
                TempData["ErrorMessage"] = "You do not have permission to edit cards.";
                return RedirectToAction("Board", new { id = boardId });
            }

            string update = @"UPDATE cards
                              SET title = @title, description = @description, version = version + 1, updated_at = NOW()
                              WHERE card_id = @cardId AND version = @version";
            int rows = 0;
            using (var cmd = new MySqlCommand(update, connection))
            {
                cmd.Parameters.AddWithValue("@title", title.Trim());
                cmd.Parameters.AddWithValue("@description", (description ?? "").Trim());
                cmd.Parameters.AddWithValue("@cardId", cardId);
                cmd.Parameters.AddWithValue("@version", version);
                rows = await cmd.ExecuteNonQueryAsync();
            }

            if (rows == 0)
            {
                TempData["ErrorMessage"] = "Conflict: this card was changed by another user. Please refresh and try again.";
                return RedirectToAction("Board", new { id = boardId });
            }

            await LogActivityAsync(connection, boardId, cardId, userId.Value, "Updated", "Card '" + title.Trim() + "' was updated.");

            await _hubContext.Clients.Group("board-" + boardId).SendAsync("BoardUpdated", "card-edited");

            TempData["SuccessMessage"] = "Card updated.";
            return RedirectToAction("Board", new { id = boardId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCard(int boardId, int cardId, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string? role = await GetUserRoleAsync(connection, boardId, userId.Value);
            if (role == null || role == "Viewer")
            {
                TempData["ErrorMessage"] = "You do not have permission to delete cards.";
                return RedirectToAction("Board", new { id = boardId });
            }

            await LogActivityAsync(connection, boardId, cardId, userId.Value, "Deleted", "A card was deleted.");

            string delete = "DELETE FROM cards WHERE card_id = @cardId";
            using (var cmd = new MySqlCommand(delete, connection))
            {
                cmd.Parameters.AddWithValue("@cardId", cardId);
                await cmd.ExecuteNonQueryAsync();
            }

            await _hubContext.Clients.Group("board-" + boardId).SendAsync("BoardUpdated", "card-deleted");

            TempData["SuccessMessage"] = "Card deleted.";
            return RedirectToAction("Board", new { id = boardId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(int boardId, string email, string role, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string? myRole = await GetUserRoleAsync(connection, boardId, userId.Value);
            if (myRole != "Owner")
            {
                TempData["ErrorMessage"] = "Only the board owner can add members.";
                return RedirectToAction("Board", new { id = boardId });
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["ErrorMessage"] = "Member email is required.";
                return RedirectToAction("Board", new { id = boardId });
            }

            string[] allowedRoles = new[] { "Owner", "Editor", "Viewer" };
            if (!allowedRoles.Contains(role))
            {
                role = "Viewer";
            }

            // find user by email
            int memberUserId = 0;
            string findUser = "SELECT user_id FROM users WHERE email = @email LIMIT 1";
            using (var findCmd = new MySqlCommand(findUser, connection))
            {
                findCmd.Parameters.AddWithValue("@email", email.Trim().ToLower());
                object? result = await findCmd.ExecuteScalarAsync();
                if (result == null)
                {
                    TempData["ErrorMessage"] = "No user found with that email.";
                    return RedirectToAction("Board", new { id = boardId });
                }
                memberUserId = Convert.ToInt32(result);
            }

            try
            {
                string insert = @"INSERT INTO board_members (board_id, user_id, role)
                                  VALUES (@boardId, @userId, @role)
                                  ON DUPLICATE KEY UPDATE role = @role";
                using var cmd = new MySqlCommand(insert, connection);
                cmd.Parameters.AddWithValue("@boardId", boardId);
                cmd.Parameters.AddWithValue("@userId", memberUserId);
                cmd.Parameters.AddWithValue("@role", role);
                await cmd.ExecuteNonQueryAsync();

                await LogActivityAsync(connection, boardId, null, userId.Value, "Member Added", "User " + email.Trim().ToLower() + " was added as " + role + ".");

                TempData["SuccessMessage"] = "Member added/updated.";
            }
            catch (MySqlException ex)
            {
                TempData["ErrorMessage"] = "Could not add member: " + ex.Message;
            }

            return RedirectToAction("Board", new { id = boardId });
        }
    }
}
