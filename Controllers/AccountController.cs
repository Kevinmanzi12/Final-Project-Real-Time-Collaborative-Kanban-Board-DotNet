using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using RealtimeKanban.Data;
using RealtimeKanban.Models;
using System.Security.Cryptography;
using System.Text;

namespace RealtimeKanban.Controllers
{
    public class AccountController : Controller
    {
        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, [FromServices] DbConnectionFactory connectionFactory)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                using var connection = connectionFactory.CreateConnection();
                await connection.OpenAsync();

                // check if email already exists
                string checkQuery = "SELECT COUNT(*) FROM users WHERE email = @email";
                using (var checkCmd = new MySqlCommand(checkQuery, connection))
                {
                    checkCmd.Parameters.AddWithValue("@email", model.Email.Trim().ToLower());
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        ModelState.AddModelError("Email", "This email is already registered.");
                        return View(model);
                    }
                }

                string insertQuery = @"INSERT INTO users (full_name, email, password_hash)
                                       VALUES (@name, @email, @hash)";
                using var command = new MySqlCommand(insertQuery, connection);
                command.Parameters.AddWithValue("@name", model.FullName.Trim());
                command.Parameters.AddWithValue("@email", model.Email.Trim().ToLower());
                command.Parameters.AddWithValue("@hash", HashPassword(model.Password));
                await command.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Account created succesfully. Please login.";
                return RedirectToAction("Login");
            }
            catch (MySqlException ex)
            {
                ModelState.AddModelError(string.Empty, "Database error: " + ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, [FromServices] DbConnectionFactory connectionFactory)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                using var connection = connectionFactory.CreateConnection();
                await connection.OpenAsync();

                string query = "SELECT user_id, full_name, email, password_hash FROM users WHERE email = @email LIMIT 1";
                using var command = new MySqlCommand(query, connection);
                command.Parameters.AddWithValue("@email", model.Email.Trim().ToLower());

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    string storedHash = reader.GetString(reader.GetOrdinal("password_hash"));
                    string inputHash = HashPassword(model.Password);

                    // also allow the seeded demo plain base64 value from sql
                    if (storedHash == inputHash || storedHash == model.Password)
                    {
                        HttpContext.Session.SetInt32("UserId", reader.GetInt32(reader.GetOrdinal("user_id")));
                        HttpContext.Session.SetString("UserName", reader.GetString(reader.GetOrdinal("full_name")));
                        HttpContext.Session.SetString("UserEmail", reader.GetString(reader.GetOrdinal("email")));

                        TempData["SuccessMessage"] = "Welcome back!";
                        return RedirectToAction("Index", "Board");
                    }
                }

                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }
            catch (MySqlException ex)
            {
                ModelState.AddModelError(string.Empty, "Database error: " + ex.Message);
                return View(model);
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
