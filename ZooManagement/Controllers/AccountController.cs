using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ZooManagement.Data;
using ZooManagement.Models;

namespace ZooManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly SqlConnectionFactory _db;
        public AccountController(SqlConnectionFactory db) { _db = db; }

        // ─── KAYIT ──────────────────────────────────────────────────────────
        public IActionResult Register()
        {
            if (HttpContext.Session.GetString("Username") != null)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            await using var con = await _db.CreateConnectionAsync();

            // Kullanıcı adı veya e-posta kullanımda mı?
            await using var checkCmd = new SqlCommand(
                "SELECT COUNT(1) FROM AppUsers WHERE Username = @Username OR Email = @Email", con);
            checkCmd.Parameters.AddWithValue("@Username", model.Username);
            checkCmd.Parameters.AddWithValue("@Email", model.Email);
            var exists = (int)(await checkCmd.ExecuteScalarAsync())! > 0;

            if (exists)
            {
                ModelState.AddModelError("", "This username or email is already in use.");
                return View(model);
            }

            await using var insertCmd = new SqlCommand(@"
                INSERT INTO AppUsers (Username, FirstName, LastName, Email, PasswordHash, IsAdmin, RegisteredAt)
                VALUES (@Username, @FirstName, @LastName, @Email, @PasswordHash, 0, @RegisteredAt)", con);
            insertCmd.Parameters.AddWithValue("@Username",     model.Username);
            insertCmd.Parameters.AddWithValue("@FirstName",    model.FirstName);
            insertCmd.Parameters.AddWithValue("@LastName",     model.LastName);
            insertCmd.Parameters.AddWithValue("@Email",        model.Email);
            insertCmd.Parameters.AddWithValue("@PasswordHash", HashPassword(model.Password));
            insertCmd.Parameters.AddWithValue("@RegisteredAt", DateTime.Now);
            await insertCmd.ExecuteNonQueryAsync();

            TempData["Success"] = "Registration successful! You can now log in.";
            return RedirectToAction("Login");
        }

        // ─── KULLANICI GİRİŞİ ────────────────────────────────────────────────
        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("Username") != null)
            {
                bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "True";
                return isAdmin
                    ? RedirectToAction("Index", "Admin")
                    : RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var hashed = HashPassword(model.Password);

            await using var con = await _db.CreateConnectionAsync();
            await using var cmd = new SqlCommand(@"
                SELECT UserID, Username, IsAdmin
                FROM AppUsers
                WHERE Username = @Username AND PasswordHash = @Hash AND IsAdmin = 0", con);
            cmd.Parameters.AddWithValue("@Username", model.Username);
            cmd.Parameters.AddWithValue("@Hash",     hashed);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                ModelState.AddModelError("", "Invalid username or password.");
                return View(model);
            }

            var userId   = reader.GetInt32(0);
            var username = reader.GetString(1);
            var isAdmin  = reader.GetBoolean(2);
            reader.Close();

            if (isAdmin)
            {
                ModelState.AddModelError("", "For administrator accounts, please use the Admin Login page.");
                return View(model);
            }

            HttpContext.Session.SetString("Username", username);
            HttpContext.Session.SetString("UserID",   userId.ToString());
            HttpContext.Session.SetString("IsAdmin",  "False");

            return RedirectToAction("Index", "Home");
        }

        // ─── ÇIKIŞ ───────────────────────────────────────────────────────────
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Landing", "Home");
        }

        // ─── YARDIMCI ─────────────────────────────────────────────────────────
        internal static string HashPassword(string password)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var hash  = sha.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }
    }
}
