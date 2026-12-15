using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using RealtimeKanban.Data;
using RealtimeKanban.Models;

namespace RealtimeKanban.Controllers
{
    public class BoardController : Controller
    {
        private int? CurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        private async Task<List<Board>> GetBoardsForUserAsync(DbConnectionFactory connectionFactory, int userId)
        {
            var boards = new List<Board>();

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string query = @"SELECT b.board_id, b.title, b.owner_id, b.created_at, u.full_name AS owner_name
                             FROM boards b
                             INNER JOIN users u ON u.user_id = b.owner_id
                             INNER JOIN board_members bm ON bm.board_id = b.board_id
                             WHERE bm.user_id = @userId
                             ORDER BY b.created_at DESC";

            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@userId", userId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                boards.Add(new Board
                {
                    BoardId = reader.GetInt32(reader.GetOrdinal("board_id")),
                    Title = reader.GetString(reader.GetOrdinal("title")),
                    OwnerId = reader.GetInt32(reader.GetOrdinal("owner_id")),
                    OwnerName = reader.GetString(reader.GetOrdinal("owner_name")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
                });
            }

            return boards;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = new BoardViewModel
            {
                Boards = await GetBoardsForUserAsync(connectionFactory, userId.Value)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(Board board, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                var invalidModel = new BoardViewModel
                {
                    Board = board,
                    Boards = await GetBoardsForUserAsync(connectionFactory, userId.Value)
                };
                return View(invalidModel);
            }

            try
            {
                using var connection = connectionFactory.CreateConnection();
                await connection.OpenAsync();

                string insertBoard = @"INSERT INTO boards (title, owner_id) VALUES (@title, @ownerId);
                                       SELECT LAST_INSERT_ID();";
                int boardId = 0;
                using (var command = new MySqlCommand(insertBoard, connection))
                {
                    command.Parameters.AddWithValue("@title", board.Title.Trim());
                    command.Parameters.AddWithValue("@ownerId", userId.Value);
                    boardId = Convert.ToInt32(await command.ExecuteScalarAsync());
                }

                // add owner as board member
                string memberQuery = @"INSERT INTO board_members (board_id, user_id, role)
                                       VALUES (@boardId, @userId, 'Owner')";
                using (var memberCmd = new MySqlCommand(memberQuery, connection))
                {
                    memberCmd.Parameters.AddWithValue("@boardId", boardId);
                    memberCmd.Parameters.AddWithValue("@userId", userId.Value);
                    await memberCmd.ExecuteNonQueryAsync();
                }

                // create defualt columns
                string[] defaults = new[] { "To Do", "Doing", "Done" };
                for (int i = 0; i < defaults.Length; i++)
                {
                    string colQuery = "INSERT INTO columns (board_id, title, order_index) VALUES (@boardId, @title, @order)";
                    using var colCmd = new MySqlCommand(colQuery, connection);
                    colCmd.Parameters.AddWithValue("@boardId", boardId);
                    colCmd.Parameters.AddWithValue("@title", defaults[i]);
                    colCmd.Parameters.AddWithValue("@order", i + 1);
                    await colCmd.ExecuteNonQueryAsync();
                }

                TempData["SuccessMessage"] = "Board created succesfully!";
                return RedirectToAction("Index");
            }
            catch (MySqlException ex)
            {
                ModelState.AddModelError(string.Empty, "Database error: " + ex.Message);
                var errorModel = new BoardViewModel
                {
                    Board = board,
                    Boards = await GetBoardsForUserAsync(connectionFactory, userId.Value)
                };
                return View(errorModel);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            using var connection = connectionFactory.CreateConnection();
            await connection.OpenAsync();

            string query = "SELECT board_id, title, owner_id, created_at FROM boards WHERE board_id = @id";
            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return RedirectToAction("Index");
            }

            int ownerId = reader.GetInt32(reader.GetOrdinal("owner_id"));
            if (ownerId != userId.Value)
            {
                TempData["ErrorMessage"] = "Only the board owner can edit this board.";
                return RedirectToAction("Index");
            }

            var viewModel = new BoardViewModel
            {
                IsEdit = true,
                Board = new Board
                {
                    BoardId = reader.GetInt32(reader.GetOrdinal("board_id")),
                    Title = reader.GetString(reader.GetOrdinal("title")),
                    OwnerId = ownerId,
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
                },
                Boards = await GetBoardsForUserAsync(connectionFactory, userId.Value)
            };

            return View("Index", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Board board, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                var invalidModel = new BoardViewModel
                {
                    IsEdit = true,
                    Board = board,
                    Boards = await GetBoardsForUserAsync(connectionFactory, userId.Value)
                };
                return View("Index", invalidModel);
            }

            try
            {
                using var connection = connectionFactory.CreateConnection();
                await connection.OpenAsync();

                string query = "UPDATE boards SET title = @title WHERE board_id = @id AND owner_id = @ownerId";
                using var command = new MySqlCommand(query, connection);
                command.Parameters.AddWithValue("@title", board.Title.Trim());
                command.Parameters.AddWithValue("@id", board.BoardId);
                command.Parameters.AddWithValue("@ownerId", userId.Value);

                int rows = await command.ExecuteNonQueryAsync();
                if (rows == 0)
                {
                    TempData["ErrorMessage"] = "Board was not updated. Please check permissions.";
                    return RedirectToAction("Index");
                }

                TempData["SuccessMessage"] = "Board updated succesfully!";
                return RedirectToAction("Index");
            }
            catch (MySqlException ex)
            {
                ModelState.AddModelError(string.Empty, "Database error: " + ex.Message);
                var errorModel = new BoardViewModel
                {
                    IsEdit = true,
                    Board = board,
                    Boards = await GetBoardsForUserAsync(connectionFactory, userId.Value)
                };
                return View("Index", errorModel);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, [FromServices] DbConnectionFactory connectionFactory)
        {
            int? userId = CurrentUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                using var connection = connectionFactory.CreateConnection();
                await connection.OpenAsync();

                string query = "DELETE FROM boards WHERE board_id = @id AND owner_id = @ownerId";
                using var command = new MySqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@ownerId", userId.Value);
                await command.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Board deleted succesfully!";
            }
            catch (MySqlException ex)
            {
                TempData["ErrorMessage"] = "Could not delete board: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}
