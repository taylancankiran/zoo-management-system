using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ZooManagement.Data;
using ZooManagement.Models;

namespace ZooManagement.Controllers
{
    public class AdminController : Controller
    {
        private readonly SqlConnectionFactory _dbFactory;
        public AdminController(SqlConnectionFactory dbFactory) { _dbFactory = dbFactory; }

        private bool IsAdmin() => HttpContext.Session.GetString("IsAdmin") == "True";
        private IActionResult AdminLoginRedirect() => RedirectToAction("Login");

        // admin giriş çıkış
        public IActionResult Login()
        {
            if (IsAdmin()) return RedirectToAction("Index");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var hashed = AccountController.HashPassword(model.Password);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand(@"
                SELECT UserID, Username FROM AppUsers 
                WHERE Username = @Username AND PasswordHash = @Hash AND IsAdmin = 1", con);
            cmd.Parameters.AddWithValue("@Username", model.Username);
            cmd.Parameters.AddWithValue("@Hash", hashed);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                HttpContext.Session.SetString("Username", reader.GetString(1));
                HttpContext.Session.SetString("UserID", reader.GetInt32(0).ToString());
                HttpContext.Session.SetString("IsAdmin", "True");
                return RedirectToAction("Index");
            }

            ModelState.AddModelError("", "Invalid username or password, or you are not an administrator.");
            return View(model);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Landing", "Home");
        }

        // dashboard
        public async Task<IActionResult> Index()
        {
            if (!IsAdmin()) return AdminLoginRedirect();

            using var con = await _dbFactory.CreateConnectionAsync();
            
            ViewBag.TeamCount      = await GetCountAsync("Teams", con);
            ViewBag.StaffCount     = await GetCountAsync("Staff", con);
            ViewBag.AnimalCount    = await GetCountAsync("Animals", con);
            ViewBag.EnclosureCount = await GetCountAsync("Enclosures", con);
            ViewBag.VisitorCount   = await GetCountAsync("Visitors", con);
            ViewBag.VisitCount     = await GetCountAsync("Visits", con);
            ViewBag.UserCount      = await GetCountAsync("AppUsers", con);

            // grafik için türler
            var speciesData = new List<dynamic>();
            using (var cmd = new SqlCommand("SELECT Species, COUNT(*) FROM Animals GROUP BY Species", con))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync()) speciesData.Add(new { Species = r.GetString(0), Count = r.GetInt32(1) });
            ViewBag.SpeciesData = speciesData;

            // en çok bakılan tür
            using (var cmd = new SqlCommand(@"
                SELECT TOP 1 a.Species, COUNT(*) 
                FROM MedicalRecords m 
                JOIN Animals a ON m.AnimalID = a.AnimalID 
                GROUP BY a.Species ORDER BY COUNT(*) DESC", con))
            using (var r = await cmd.ExecuteReaderAsync())
                if (await r.ReadAsync()) ViewBag.MostCaredSpecies = new { Species = r.GetString(0), Count = r.GetInt32(1) };

            // günlük ziyaretler
            var lastWeek = DateTime.Now.Date.AddDays(-7);
            var dailyVisits = new List<dynamic>();
            using (var cmd = new SqlCommand("SELECT VisitDate, COUNT(*) FROM Visits WHERE VisitDate >= @Date GROUP BY VisitDate ORDER BY VisitDate", con))
            {
                cmd.Parameters.AddWithValue("@Date", lastWeek);
                using (var r = await cmd.ExecuteReaderAsync())
                    while (await r.ReadAsync()) dailyVisits.Add(new { Date = DateOnly.FromDateTime(r.GetDateTime(0)), Count = r.GetInt32(1) });
            }
            ViewBag.DailyVisits = dailyVisits;

            // son girişler
            var recentEntries = new List<GateEntry>();
            using (var cmd = new SqlCommand(@"
                SELECT TOP 5 g.GateEntryID, g.EntryTime, g.CheckedInBy, g.Notes, 
                       a.AppointmentID, u.Username, e.SpeciesType
                FROM GateEntries g
                LEFT JOIN Appointments a ON g.AppointmentID = a.AppointmentID
                LEFT JOIN AppUsers u ON a.UserID = u.UserID
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode
                ORDER BY g.EntryTime DESC", con))
            using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                    recentEntries.Add(new GateEntry {
                        GateEntryID = r.GetInt32(0), EntryTime = r.GetDateTime(1), CheckedInBy = r.GetString(2), Notes = r.IsDBNull(3)?null:r.GetString(3),
                        Appointment = new Appointment { AppointmentID = r.GetInt32(4), User = new AppUser { Username = r.GetString(5) }, Enclosure = new Enclosure { SpeciesType = r.IsDBNull(6)?null:r.GetString(6) } }
                    });
            ViewBag.RecentGateEntries = recentEntries;

            return View();
        }

        private async Task<int> GetCountAsync(string table, SqlConnection con)
        {
            using var cmd = new SqlCommand($"SELECT COUNT(*) FROM {table}", con);
            return (int)await cmd.ExecuteScalarAsync();
        }

        // kullanıcılar
        public async Task<IActionResult> Users()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            var users = new List<AppUser>();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT UserID, Username, FirstName, LastName, Email, IsAdmin, RegisteredAt FROM AppUsers ORDER BY RegisteredAt DESC", con);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                users.Add(new AppUser { UserID = r.GetInt32(0), Username = r.GetString(1), FirstName = r.GetString(2), LastName = r.GetString(3), Email = r.GetString(4), IsAdmin = r.GetBoolean(5), RegisteredAt = r.GetDateTime(6) });
            return View(users);
        }

        // ekipler
        public async Task<IActionResult> Teams()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            var teams = new List<Team>();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand(@"
                SELECT t.TeamID, t.ResponsibleSpecies,
                       (SELECT COUNT(*) FROM Staff s WHERE s.TeamID = t.TeamID) AS StaffCount,
                       (SELECT COUNT(*) FROM Animals a WHERE a.TeamID = t.TeamID) AS AnimalCount
                FROM Teams t", con);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                teams.Add(new Team { 
                    TeamID = r.GetInt32(0), 
                    ResponsibleSpecies = r.GetString(1),
                    StaffCount = r.GetInt32(2),
                    AnimalCount = r.GetInt32(3)
                });
            return View(teams);
        }

        public IActionResult TeamCreate() => IsAdmin() ? View() : AdminLoginRedirect();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> TeamCreate(Team team)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(team);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO Teams (ResponsibleSpecies) VALUES (@Spec)", con);
            cmd.Parameters.AddWithValue("@Spec", team.ResponsibleSpecies);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Team created.";
            return RedirectToAction("Teams");
        }

        public async Task<IActionResult> TeamEdit(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT TeamID, ResponsibleSpecies FROM Teams WHERE TeamID = @Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return NotFound();
            return View(new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> TeamEdit(Team team)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(team);
            using var con = await _dbFactory.CreateConnectionAsync();
            try
            {
                using var cmd = new SqlCommand("UPDATE Teams SET ResponsibleSpecies = @Spec WHERE TeamID = @Id", con);
                cmd.Parameters.AddWithValue("@Spec", team.ResponsibleSpecies);
                cmd.Parameters.AddWithValue("@Id", team.TeamID);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Database error: " + ex.Message);
                return View(team);
            }
            TempData["Success"] = "Team updated.";
            return RedirectToAction("Teams");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> TeamDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("DELETE FROM Teams WHERE TeamID = @Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Team deleted.";
            return RedirectToAction("Teams");
        }

        // personel
        public async Task<IActionResult> Staff()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var sql = @"
                SELECT s.StaffID, s.FirstName, s.LastName, s.Role, s.ContactInfo, s.TeamID, t.ResponsibleSpecies
                FROM Staff s LEFT JOIN Teams t ON s.TeamID = t.TeamID";
            var staff = await GetListAsync(sql, con, r => new Staff {
                StaffID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2), Role = r.GetString(3),
                ContactInfo = r.IsDBNull(4)?null:r.GetString(4), TeamID = r.IsDBNull(5)?null:r.GetInt32(5),
                Team = r.IsDBNull(6)?null:new Team { ResponsibleSpecies = r.GetString(6) }
            });
            return View(staff);
        }

        public async Task<IActionResult> StaffCreate()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            ViewBag.Teams = await GetListAsync("SELECT TeamID, ResponsibleSpecies FROM Teams", con, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffCreate(Staff s)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) {
                using var con2 = await _dbFactory.CreateConnectionAsync();
                ViewBag.Teams = await GetListAsync("SELECT TeamID, ResponsibleSpecies FROM Teams", con2, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
                return View(s);
            }
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO Staff (FirstName, LastName, Role, ContactInfo, TeamID) VALUES (@F, @L, @R, @C, @T)", con);
            cmd.Parameters.AddWithValue("@F", s.FirstName);
            cmd.Parameters.AddWithValue("@L", s.LastName);
            cmd.Parameters.AddWithValue("@R", s.Role);
            cmd.Parameters.AddWithValue("@C", (object)s.ContactInfo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@T", (object)s.TeamID ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Staff member added.";
            return RedirectToAction("Staff");
        }

        public async Task<IActionResult> StaffEdit(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT StaffID, FirstName, LastName, Role, ContactInfo, TeamID FROM Staff WHERE StaffID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return NotFound();
            var s = new Staff { StaffID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2), Role = r.GetString(3), ContactInfo = r.IsDBNull(4)?null:r.GetString(4), TeamID = r.IsDBNull(5)?null:r.GetInt32(5) };
            r.Close();
            ViewBag.Teams = await GetListAsync("SELECT TeamID, ResponsibleSpecies FROM Teams", con, rd => new Team { TeamID = rd.GetInt32(0), ResponsibleSpecies = rd.GetString(1) });
            return View(s);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffEdit(Staff s)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) {
                using var con2 = await _dbFactory.CreateConnectionAsync();
                ViewBag.Teams = await GetListAsync("SELECT TeamID, ResponsibleSpecies FROM Teams", con2, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
                return View(s);
            }
            using var con = await _dbFactory.CreateConnectionAsync();
            try
            {
                using var cmd = new SqlCommand("UPDATE Staff SET FirstName=@F, LastName=@L, Role=@R, ContactInfo=@C, TeamID=@T WHERE StaffID=@Id", con);
                cmd.Parameters.AddWithValue("@F", s.FirstName);
                cmd.Parameters.AddWithValue("@L", s.LastName);
                cmd.Parameters.AddWithValue("@R", s.Role);
                cmd.Parameters.AddWithValue("@C", (object)s.ContactInfo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@T", (object)s.TeamID ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Id", s.StaffID);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Database error: " + ex.Message);
                ViewBag.Teams = await GetListAsync("SELECT TeamID, ResponsibleSpecies FROM Teams", con, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
                return View(s);
            }
            TempData["Success"] = "Staff updated.";
            return RedirectToAction("Staff");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using (var cmd = new SqlCommand("SELECT * FROM Staff WHERE StaffID=@Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    var f = r.GetString(1); var l = r.GetString(2); var ci = r.IsDBNull(3)?null:r.GetString(3); var role = r.GetString(4); var t = r.IsDBNull(5)?null:(int?)r.GetInt32(5);
                    r.Close();
                    using var arch = new SqlCommand("INSERT INTO DeletedStaff (OriginalStaffID, FirstName, LastName, ContactInfo, Role, TeamID, DeletedAt) VALUES (@O, @F, @L, @C, @R, @T, @At)", con);
                    arch.Parameters.AddWithValue("@O", id); arch.Parameters.AddWithValue("@F", f); arch.Parameters.AddWithValue("@L", l); arch.Parameters.AddWithValue("@C", (object)ci??DBNull.Value); arch.Parameters.AddWithValue("@R", role); arch.Parameters.AddWithValue("@T", (object)t??DBNull.Value); arch.Parameters.AddWithValue("@At", DateTime.Now);
                    await arch.ExecuteNonQueryAsync();

                    using var del = new SqlCommand("DELETE FROM Staff WHERE StaffID=@Id", con);
                    del.Parameters.AddWithValue("@Id", id);
                    await del.ExecuteNonQueryAsync();
                    TempData["Success"] = "Staff member deleted and archived.";
                }
            }
            return RedirectToAction("Staff");
        }

        // hayvanlar
        public async Task<IActionResult> Animals()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            var animals = new List<Animal>();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand(@"
                SELECT a.AnimalID, a.Name, a.Species, a.EnclosureCode, a.TeamID, a.Category,
                       e.SpeciesType, t.ResponsibleSpecies
                FROM Animals a
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode
                LEFT JOIN Teams t ON a.TeamID = t.TeamID", con);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                animals.Add(new Animal {
                    AnimalID = r.GetInt32(0), Name = r.GetString(1), Species = r.GetString(2),
                    EnclosureCode = r.IsDBNull(3)?null:r.GetString(3), TeamID = r.IsDBNull(4)?null:r.GetInt32(4), Category = r.IsDBNull(5)?null:r.GetString(5),
                    Enclosure = r.IsDBNull(6)?null:new Enclosure { SpeciesType = r.GetString(6) },
                    Team = r.IsDBNull(7)?null:new Team { ResponsibleSpecies = r.GetString(7) }
                });
            return View(animals);
        }

        public async Task<IActionResult> AnimalCreate()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            ViewBag.Enclosures = await GetListAsync<Enclosure>(@"
                SELECT e.EnclosureCode, e.SpeciesType, e.Capacity, 
                       (SELECT COUNT(*) FROM Animals a WHERE a.EnclosureCode = e.EnclosureCode) 
                FROM Enclosures e", con, r => new Enclosure { 
                    EnclosureCode = r.GetString(0), 
                    SpeciesType = r.IsDBNull(1)?null:r.GetString(1),
                    Capacity = r.GetInt32(2),
                    CurrentAnimalCount = r.GetInt32(3)
                });
            ViewBag.Teams = await GetListAsync<Team>("SELECT TeamID, ResponsibleSpecies FROM Teams", con, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AnimalCreate(Animal animal)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            
            // kapasite kontrolü
            if (string.IsNullOrEmpty(animal.EnclosureCode))
            {
                ModelState.AddModelError("EnclosureCode", "Enclosure is required.");
            }
            else
            {
                using (var cmd = new SqlCommand("SELECT SpeciesType, Capacity, (SELECT COUNT(*) FROM Animals WHERE EnclosureCode = @Code) FROM Enclosures WHERE EnclosureCode = @Code", con))
                {
                    cmd.Parameters.AddWithValue("@Code", animal.EnclosureCode);
                    using (var r = await cmd.ExecuteReaderAsync())
                        if (await r.ReadAsync()) {
                            // Tür kontrolünü esnek hale getirmek için yorum satırı yaptım. 
                            // Eğer tekrar aktif etmek isterseniz alttaki satırın başındaki // işaretlerini kaldırabilirsiniz.
                            // if (r.GetString(0) != animal.Species) ModelState.AddModelError("Species", $"Reserved for {r.GetString(0)}");
                            if (r.GetInt32(2) >= r.GetInt32(1)) ModelState.AddModelError("EnclosureCode", "Full capacity");
                        }
                }
            }

            if (!ModelState.IsValid) {
                ViewBag.Enclosures = await GetListAsync<Enclosure>(@"
                    SELECT e.EnclosureCode, e.SpeciesType, e.Capacity, 
                           (SELECT COUNT(*) FROM Animals a WHERE a.EnclosureCode = e.EnclosureCode) 
                    FROM Enclosures e", con, r => new Enclosure { 
                        EnclosureCode = r.GetString(0), 
                        SpeciesType = r.IsDBNull(1)?null:r.GetString(1),
                        Capacity = r.GetInt32(2),
                        CurrentAnimalCount = r.GetInt32(3)
                    });
                ViewBag.Teams = await GetListAsync<Team>("SELECT TeamID, ResponsibleSpecies FROM Teams", con, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
                return View(animal);
            }

            try
            {
                using (var cmd = new SqlCommand("INSERT INTO Animals (Name, Species, EnclosureCode, TeamID, Category) VALUES (@Name, @Species, @Enc, @Team, @Cat)", con))
                {
                    cmd.Parameters.AddWithValue("@Name", animal.Name);
                    cmd.Parameters.AddWithValue("@Species", animal.Species);
                    cmd.Parameters.AddWithValue("@Enc", animal.EnclosureCode);
                    cmd.Parameters.AddWithValue("@Team", (object)animal.TeamID ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Cat", (object)animal.Category ?? DBNull.Value);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Database error: " + ex.Message);
                ViewBag.Enclosures = await GetListAsync<Enclosure>(@"
                    SELECT e.EnclosureCode, e.SpeciesType, e.Capacity, 
                           (SELECT COUNT(*) FROM Animals a WHERE a.EnclosureCode = e.EnclosureCode) 
                    FROM Enclosures e", con, r => new Enclosure { 
                        EnclosureCode = r.GetString(0), 
                        SpeciesType = r.IsDBNull(1)?null:r.GetString(1),
                        Capacity = r.GetInt32(2),
                        CurrentAnimalCount = r.GetInt32(3)
                    });
                ViewBag.Teams = await GetListAsync<Team>("SELECT TeamID, ResponsibleSpecies FROM Teams", con, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
                return View(animal);
            }
            TempData["Success"] = "Animal added.";
            return RedirectToAction("Animals");
        }

        public async Task<IActionResult> AnimalEdit(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            Animal animal = null;
            using (var cmd = new SqlCommand("SELECT AnimalID, Name, Species, EnclosureCode, TeamID, Category FROM Animals WHERE AnimalID = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    if (await r.ReadAsync()) {
                        animal = new Animal { AnimalID = r.GetInt32(0), Name = r.GetString(1), Species = r.GetString(2), EnclosureCode = r.IsDBNull(3)?null:r.GetString(3), TeamID = r.IsDBNull(4)?null:r.GetInt32(4), Category = r.IsDBNull(5)?null:r.GetString(5) };
                    }
                }
            }
            
            if (animal != null) {
                ViewBag.Enclosures = await GetListAsync<Enclosure>(@"
                    SELECT e.EnclosureCode, e.SpeciesType, e.Capacity, 
                           (SELECT COUNT(*) FROM Animals a WHERE a.EnclosureCode = e.EnclosureCode) 
                    FROM Enclosures e", con, rd => new Enclosure { 
                        EnclosureCode = rd.GetString(0), 
                        SpeciesType = rd.IsDBNull(1)?null:rd.GetString(1),
                        Capacity = rd.GetInt32(2),
                        CurrentAnimalCount = rd.GetInt32(3)
                    });
                ViewBag.Teams = await GetListAsync<Team>("SELECT TeamID, ResponsibleSpecies FROM Teams", con, rd => new Team { TeamID = rd.GetInt32(0), ResponsibleSpecies = rd.GetString(1) });
                return View(animal);
            }
            return NotFound();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AnimalEdit(Animal animal)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            if (!ModelState.IsValid) {
                ViewBag.Enclosures = await GetListAsync<Enclosure>(@"
                    SELECT e.EnclosureCode, e.SpeciesType, e.Capacity, 
                           (SELECT COUNT(*) FROM Animals a WHERE a.EnclosureCode = e.EnclosureCode) 
                    FROM Enclosures e", con, r => new Enclosure { 
                        EnclosureCode = r.GetString(0), 
                        SpeciesType = r.IsDBNull(1)?null:r.GetString(1),
                        Capacity = r.GetInt32(2),
                        CurrentAnimalCount = r.GetInt32(3)
                    });
                ViewBag.Teams = await GetListAsync<Team>("SELECT TeamID, ResponsibleSpecies FROM Teams", con, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
                return View(animal);
            }
            try
            {
                using var cmd = new SqlCommand("UPDATE Animals SET Name=@Name, Species=@Species, EnclosureCode=@Enc, TeamID=@Team, Category=@Cat WHERE AnimalID=@Id", con);
                cmd.Parameters.AddWithValue("@Name", animal.Name);
                cmd.Parameters.AddWithValue("@Species", animal.Species);
                cmd.Parameters.AddWithValue("@Enc", (object)animal.EnclosureCode ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Team", (object)animal.TeamID ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Cat", (object)animal.Category ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Id", animal.AnimalID);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Database error: " + ex.Message);
                ViewBag.Enclosures = await GetListAsync<Enclosure>("SELECT EnclosureCode, SpeciesType FROM Enclosures", con, r => new Enclosure { EnclosureCode = r.GetString(0), SpeciesType = r.IsDBNull(1)?null:r.GetString(1) });
                ViewBag.Teams = await GetListAsync<Team>("SELECT TeamID, ResponsibleSpecies FROM Teams", con, r => new Team { TeamID = r.GetInt32(0), ResponsibleSpecies = r.GetString(1) });
                return View(animal);
            }
            TempData["Success"] = "Animal updated.";
            return RedirectToAction("Animals");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AnimalDelete(int id, string? deleteReason)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT AnimalID, Name, Species, EnclosureCode, TeamID FROM Animals WHERE AnimalID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            using var r = await cmd.ExecuteReaderAsync();
            if (await r.ReadAsync())
                {
                    var animalId = r.GetInt32(0);
                    var name = r.GetString(1);
                    var species = r.GetString(2);
                    var enc = r.IsDBNull(3)?null:r.GetString(3);
                    var team = r.IsDBNull(4)?null:(int?)r.GetInt32(4);
                    r.Close();

                    using (var arch = new SqlCommand(@"
                        INSERT INTO DeletedAnimals (OriginalAnimalID, Name, Species, EnclosureCode, TeamID, DeleteReason, DeletedAt)
                        VALUES (@OId, @Name, @Spec, @Enc, @Team, @Reason, @At)", con))
                    {
                        arch.Parameters.AddWithValue("@OId", animalId);
                        arch.Parameters.AddWithValue("@Name", name);
                        arch.Parameters.AddWithValue("@Spec", species);
                        arch.Parameters.AddWithValue("@Enc", (object)enc ?? DBNull.Value);
                        arch.Parameters.AddWithValue("@Team", (object)team ?? DBNull.Value);
                        arch.Parameters.AddWithValue("@Reason", string.IsNullOrWhiteSpace(deleteReason)?"Not specified":deleteReason);
                        arch.Parameters.AddWithValue("@At", DateTime.Now);
                        await arch.ExecuteNonQueryAsync();
                    }
                    using (var del = new SqlCommand("DELETE FROM Animals WHERE AnimalID=@Id", con)) { del.Parameters.AddWithValue("@Id", animalId); await del.ExecuteNonQueryAsync(); }
                    TempData["Success"] = "Animal archived and deleted.";
                }
            return RedirectToAction("Animals");
        }

        // kafesler
        public async Task<IActionResult> Enclosures()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var enclosures = await GetListAsync(@"
                SELECT e.EnclosureCode, e.Capacity, e.SpeciesType, e.VisitStartTime, e.VisitEndTime, e.VisitDays,
                       (SELECT COUNT(*) FROM Animals a WHERE a.EnclosureCode = e.EnclosureCode) AS CurrentAnimalCount
                FROM Enclosures e", con, r => new Enclosure {
                EnclosureCode = r.GetString(0), Capacity = r.GetInt32(1), SpeciesType = r.GetString(2),
                VisitStartTime = r.GetTimeSpan(3), VisitEndTime = r.GetTimeSpan(4), VisitDays = r.IsDBNull(5)?null:r.GetString(5),
                CurrentAnimalCount = r.GetInt32(6)
            });
            return View(enclosures);
        }

        public IActionResult EnclosureCreate() => IsAdmin() ? View() : AdminLoginRedirect();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EnclosureCreate(Enclosure e)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(e);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO Enclosures (EnclosureCode, Capacity, SpeciesType, VisitStartTime, VisitEndTime, VisitDays) VALUES (@Code, @Cap, @Spec, @Start, @End, @Days)", con);
            cmd.Parameters.AddWithValue("@Code", e.EnclosureCode);
            cmd.Parameters.AddWithValue("@Cap", e.Capacity);
            cmd.Parameters.AddWithValue("@Spec", e.SpeciesType);
            cmd.Parameters.AddWithValue("@Start", e.VisitStartTime);
            cmd.Parameters.AddWithValue("@End", e.VisitEndTime);
            cmd.Parameters.AddWithValue("@Days", (object)e.VisitDays ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Enclosure created.";
            return RedirectToAction("Enclosures");
        }

        public async Task<IActionResult> EnclosureEdit(string id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT * FROM Enclosures WHERE EnclosureCode=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return NotFound();
            return View(new Enclosure { EnclosureCode = r.GetString(0), Capacity = r.GetInt32(1), SpeciesType = r.GetString(2), VisitStartTime = r.GetTimeSpan(3), VisitEndTime = r.GetTimeSpan(4), VisitDays = r.IsDBNull(5)?null:r.GetString(5) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EnclosureEdit(Enclosure e)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(e);
            using var con = await _dbFactory.CreateConnectionAsync();
            try
            {
                using var cmd = new SqlCommand("UPDATE Enclosures SET Capacity=@Cap, SpeciesType=@Spec, VisitStartTime=@Start, VisitEndTime=@End, VisitDays=@Days WHERE EnclosureCode=@Code", con);
                cmd.Parameters.AddWithValue("@Cap", e.Capacity);
                cmd.Parameters.AddWithValue("@Spec", e.SpeciesType);
                cmd.Parameters.AddWithValue("@Start", e.VisitStartTime);
                cmd.Parameters.AddWithValue("@End", e.VisitEndTime);
                cmd.Parameters.AddWithValue("@Days", (object)e.VisitDays ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Code", e.EnclosureCode);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Database error: " + ex.Message);
                return View(e);
            }
            TempData["Success"] = "Enclosure updated.";
            return RedirectToAction("Enclosures");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EnclosureDelete(string id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using (var cmd = new SqlCommand("SELECT * FROM Enclosures WHERE EnclosureCode=@Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    var code = r.GetString(0); var cap = r.GetInt32(1); var spec = r.GetString(2); var start = r.GetTimeSpan(3); var end = r.GetTimeSpan(4); var days = r.IsDBNull(5)?null:r.GetString(5);
                    r.Close();
                    using var arch = new SqlCommand("INSERT INTO DeletedEnclosures (OriginalEnclosureCode, Capacity, SpeciesType, VisitStartTime, VisitEndTime, VisitDays, DeletedAt) VALUES (@O, @C, @S, @St, @E, @D, @At)", con);
                    arch.Parameters.AddWithValue("@O", code); arch.Parameters.AddWithValue("@C", cap); arch.Parameters.AddWithValue("@S", spec); arch.Parameters.AddWithValue("@St", start); arch.Parameters.AddWithValue("@E", end); arch.Parameters.AddWithValue("@D", (object)days??DBNull.Value); arch.Parameters.AddWithValue("@At", DateTime.Now);
                    await arch.ExecuteNonQueryAsync();

                    using var del = new SqlCommand("DELETE FROM Enclosures WHERE EnclosureCode=@Id", con);
                    del.Parameters.AddWithValue("@Id", id);
                    await del.ExecuteNonQueryAsync();
                    TempData["Success"] = "Enclosure deleted and archived.";
                }
            }
            return RedirectToAction("Enclosures");
        }

        // sağlık kayıtları
        public async Task<IActionResult> Medical()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var sql = @"
                SELECT m.RecordID, m.AnimalID, m.StaffID, m.InterventionDate, m.Description, a.Name, a.Species, s.FirstName, s.LastName
                FROM MedicalRecords m
                JOIN Animals a ON m.AnimalID = a.AnimalID
                LEFT JOIN Staff s ON m.StaffID = s.StaffID
                ORDER BY m.InterventionDate DESC";
            var records = await GetListAsync(sql, con, r => new MedicalRecord {
                RecordID = r.GetInt32(0), AnimalID = r.GetInt32(1), StaffID = r.IsDBNull(2)?null:r.GetInt32(2),
                InterventionDate = r.GetDateTime(3), Description = r.IsDBNull(4)?null:r.GetString(4),
                Animal = new Animal { Name = r.GetString(5), Species = r.GetString(6) },
                Staff = r.IsDBNull(7)?null:new Staff { FirstName = r.GetString(7), LastName = r.GetString(8) }
            });
            return View(records);
        }

        public async Task<IActionResult> MedicalCreate()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            ViewBag.Animals = await GetListAsync("SELECT AnimalID, Name FROM Animals", con, r => new Animal { AnimalID = r.GetInt32(0), Name = r.GetString(1) });
            ViewBag.Staff = await GetListAsync("SELECT StaffID, FirstName, LastName FROM Staff", con, r => new Staff { StaffID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2) });
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MedicalCreate(MedicalRecord m)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) {
                using var con2 = await _dbFactory.CreateConnectionAsync();
                ViewBag.Animals = await GetListAsync("SELECT AnimalID, Name FROM Animals", con2, r => new Animal { AnimalID = r.GetInt32(0), Name = r.GetString(1) });
                ViewBag.Staff = await GetListAsync("SELECT StaffID, FirstName, LastName FROM Staff", con2, r => new Staff { StaffID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2) });
                return View(m);
            }
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO MedicalRecords (AnimalID, StaffID, InterventionDate, Description) VALUES (@A, @S, @D, @Desc)", con);
            cmd.Parameters.AddWithValue("@A", m.AnimalID);
            cmd.Parameters.AddWithValue("@S", (object)m.StaffID ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@D", m.InterventionDate);
            cmd.Parameters.AddWithValue("@Desc", (object)m.Description ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Medical record added.";
            return RedirectToAction("Medical");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MedicalDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("DELETE FROM MedicalRecords WHERE RecordID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Medical record deleted.";
            return RedirectToAction("Medical");
        }

        // besleme programı
        public async Task<IActionResult> Feeding()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var sql = @"
                SELECT f.ScheduleID, f.AnimalID, f.FeedingTime, f.FoodType, a.Name, a.Species
                FROM FeedingSchedules f
                JOIN Animals a ON f.AnimalID = a.AnimalID";
            var schedules = await GetListAsync(sql, con, r => new FeedingSchedule {
                FeedingID = r.GetInt32(0), AnimalID = r.GetInt32(1), FeedingTime = r.GetTimeSpan(2), FoodType = r.GetString(3),
                Animal = new Animal { Name = r.GetString(4), Species = r.GetString(5) }
            });
            return View(schedules);
        }

        public async Task<IActionResult> FeedingCreate()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            ViewBag.Animals = await GetListAsync("SELECT AnimalID, Name FROM Animals", con, r => new Animal { AnimalID = r.GetInt32(0), Name = r.GetString(1) });
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> FeedingCreate(FeedingSchedule f)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) {
                using var con2 = await _dbFactory.CreateConnectionAsync();
                ViewBag.Animals = await GetListAsync("SELECT AnimalID, Name FROM Animals", con2, r => new Animal { AnimalID = r.GetInt32(0), Name = r.GetString(1) });
                return View(f);
            }
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO FeedingSchedules (AnimalID, FeedingTime, FoodType) VALUES (@A, @T, @F)", con);
            cmd.Parameters.AddWithValue("@A", f.AnimalID);
            cmd.Parameters.AddWithValue("@T", f.FeedingTime);
            cmd.Parameters.AddWithValue("@F", f.FoodType);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Feeding schedule added.";
            return RedirectToAction("Feeding");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> FeedingDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("DELETE FROM FeedingSchedules WHERE ScheduleID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Feeding schedule deleted.";
            return RedirectToAction("Feeding");
        }

        // fiyatlar
        public async Task<IActionResult> Pricing()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var pricing = await GetListAsync("SELECT PricingID, Name, Description, Price, Category, Features, IsActive, SortOrder FROM Pricings ORDER BY SortOrder", con, r => new Pricing {
                PricingID = r.GetInt32(0), Name = r.GetString(1), Description = r.IsDBNull(2)?null:r.GetString(2), Price = r.GetDecimal(3),
                Category = r.GetString(4), Features = r.IsDBNull(5)?null:r.GetString(5), IsActive = r.GetBoolean(6), SortOrder = r.GetInt32(7)
            });
            return View(pricing);
        }

        public IActionResult PricingCreate() => IsAdmin() ? View() : AdminLoginRedirect();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PricingCreate(Pricing p)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(p);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO Pricings (Name, Description, Price, Category, Features, IsActive, SortOrder) VALUES (@N, @D, @P, @C, @F, @A, @S)", con);
            cmd.Parameters.AddWithValue("@N", p.Name);
            cmd.Parameters.AddWithValue("@D", (object)p.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@P", p.Price);
            cmd.Parameters.AddWithValue("@C", p.Category);
            cmd.Parameters.AddWithValue("@F", (object)p.Features ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@A", p.IsActive);
            cmd.Parameters.AddWithValue("@S", p.SortOrder);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Pricing package created.";
            return RedirectToAction("Pricing");
        }

        public async Task<IActionResult> PricingEdit(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT PricingID, Name, Description, Price, Category, Features, IsActive, SortOrder FROM Pricings WHERE PricingID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return NotFound();
            return View(new Pricing { PricingID = r.GetInt32(0), Name = r.GetString(1), Description = r.IsDBNull(2)?null:r.GetString(2), Price = r.GetDecimal(3), Category = r.GetString(4), Features = r.IsDBNull(5)?null:r.GetString(5), IsActive = r.GetBoolean(6), SortOrder = r.GetInt32(7) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PricingEdit(Pricing p)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(p);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("UPDATE Pricings SET Name=@N, Description=@D, Price=@P, Category=@C, Features=@F, IsActive=@A, SortOrder=@S WHERE PricingID=@Id", con);
            cmd.Parameters.AddWithValue("@N", p.Name);
            cmd.Parameters.AddWithValue("@D", (object)p.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@P", p.Price);
            cmd.Parameters.AddWithValue("@C", p.Category);
            cmd.Parameters.AddWithValue("@F", (object)p.Features ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@A", p.IsActive);
            cmd.Parameters.AddWithValue("@S", p.SortOrder);
            cmd.Parameters.AddWithValue("@Id", p.PricingID);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Pricing package updated.";
            return RedirectToAction("Pricing");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PricingDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("DELETE FROM Pricings WHERE PricingID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Pricing package deleted.";
            return RedirectToAction("Pricing");
        }

        // servis saatleri
        public async Task<IActionResult> BusSchedule()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var buses = await GetListAsync("SELECT BusScheduleID, RouteName, RouteDescription, Stops, DepartureTimes, ColorCode, IsActive FROM BusSchedules", con, r => new BusSchedule {
                BusScheduleID = r.GetInt32(0), RouteName = r.GetString(1), RouteDescription = r.IsDBNull(2)?null:r.GetString(2), Stops = r.IsDBNull(3)?null:r.GetString(3),
                DepartureTimes = r.GetString(4), ColorCode = r.IsDBNull(5)?null:r.GetString(5), IsActive = r.GetBoolean(6)
            });
            return View(buses);
        }

        public IActionResult BusScheduleCreate() => IsAdmin() ? View() : AdminLoginRedirect();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> BusScheduleCreate(BusSchedule b)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(b);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO BusSchedules (RouteName, RouteDescription, Stops, DepartureTimes, ColorCode, IsActive) VALUES (@N, @D, @S, @T, @C, @A)", con);
            cmd.Parameters.AddWithValue("@N", b.RouteName);
            cmd.Parameters.AddWithValue("@D", (object)b.RouteDescription ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@S", (object)b.Stops ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@T", b.DepartureTimes);
            cmd.Parameters.AddWithValue("@C", (object)b.ColorCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@A", b.IsActive);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Bus schedule created.";
            return RedirectToAction("BusSchedule");
        }

        public async Task<IActionResult> BusScheduleEdit(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT BusScheduleID, RouteName, RouteDescription, Stops, DepartureTimes, ColorCode, IsActive FROM BusSchedules WHERE BusScheduleID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return NotFound();
            return View(new BusSchedule { BusScheduleID = r.GetInt32(0), RouteName = r.GetString(1), RouteDescription = r.IsDBNull(2)?null:r.GetString(2), Stops = r.IsDBNull(3)?null:r.GetString(3), DepartureTimes = r.GetString(4), ColorCode = r.IsDBNull(5)?null:r.GetString(5), IsActive = r.GetBoolean(6) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> BusScheduleEdit(BusSchedule b)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(b);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("UPDATE BusSchedules SET RouteName=@N, RouteDescription=@D, Stops=@S, DepartureTimes=@T, ColorCode=@C, IsActive=@A WHERE BusScheduleID=@Id", con);
            cmd.Parameters.AddWithValue("@N", b.RouteName);
            cmd.Parameters.AddWithValue("@D", (object)b.RouteDescription ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@S", (object)b.Stops ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@T", b.DepartureTimes);
            cmd.Parameters.AddWithValue("@C", (object)b.ColorCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@A", b.IsActive);
            cmd.Parameters.AddWithValue("@Id", b.BusScheduleID);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Bus schedule updated.";
            return RedirectToAction("BusSchedule");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> BusScheduleDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("DELETE FROM BusSchedules WHERE BusScheduleID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Bus schedule deleted.";
            return RedirectToAction("BusSchedule");
        }

        // ziyaretçiler
        public async Task<IActionResult> Visitors()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var visitors = await GetListAsync("SELECT * FROM Visitors", con, r => new Visitor { VisitorID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2), ContactInfo = r.IsDBNull(3)?null:r.GetString(3) });
            return View(visitors);
        }

        public IActionResult VisitorCreate() => IsAdmin() ? View() : AdminLoginRedirect();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> VisitorCreate(Visitor v)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(v);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO Visitors (FirstName, LastName, ContactInfo) VALUES (@F, @L, @C)", con);
            cmd.Parameters.AddWithValue("@F", v.FirstName);
            cmd.Parameters.AddWithValue("@L", v.LastName);
            cmd.Parameters.AddWithValue("@C", (object)v.ContactInfo ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Visitor added.";
            return RedirectToAction("Visitors");
        }

        public async Task<IActionResult> VisitorEdit(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("SELECT * FROM Visitors WHERE VisitorID=@Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return NotFound();
            return View(new Visitor { VisitorID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2), ContactInfo = r.IsDBNull(3)?null:r.GetString(3) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> VisitorEdit(Visitor v)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) return View(v);
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("UPDATE Visitors SET FirstName=@F, LastName=@L, ContactInfo=@C WHERE VisitorID=@Id", con);
            cmd.Parameters.AddWithValue("@F", v.FirstName);
            cmd.Parameters.AddWithValue("@L", v.LastName);
            cmd.Parameters.AddWithValue("@C", (object)v.ContactInfo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Id", v.VisitorID);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Visitor updated.";
            return RedirectToAction("Visitors");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> VisitorDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using (var cmd = new SqlCommand("SELECT * FROM Visitors WHERE VisitorID=@Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    var f = r.GetString(1); var l = r.GetString(2); var ci = r.IsDBNull(3)?null:r.GetString(3);
                    r.Close();
                    using var arch = new SqlCommand("INSERT INTO DeletedVisitors (OriginalVisitorID, FirstName, LastName, ContactInfo, DeletedAt) VALUES (@O, @F, @L, @C, @At)", con);
                    arch.Parameters.AddWithValue("@O", id); arch.Parameters.AddWithValue("@F", f); arch.Parameters.AddWithValue("@L", l); arch.Parameters.AddWithValue("@C", (object)ci??DBNull.Value); arch.Parameters.AddWithValue("@At", DateTime.Now);
                    await arch.ExecuteNonQueryAsync();

                    using var del = new SqlCommand("DELETE FROM Visitors WHERE VisitorID=@Id", con);
                    del.Parameters.AddWithValue("@Id", id);
                    await del.ExecuteNonQueryAsync();
                    TempData["Success"] = "Visitor deleted and archived.";
                }
            }
            return RedirectToAction("Visitors");
        }

        // ziyaretler
        public async Task<IActionResult> Visits()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            var sql = @"
                SELECT v.VisitID, v.VisitorID, v.EnclosureCode, v.VisitDate, v.GroupSize, vr.FirstName, vr.LastName
                FROM Visits v
                JOIN Visitors vr ON v.VisitorID = vr.VisitorID
                ORDER BY v.VisitDate DESC";
            var visits = await GetListAsync(sql, con, r => new Visit {
                VisitID = r.GetInt32(0), VisitorID = r.GetInt32(1), EnclosureCode = r.GetString(2), VisitDate = DateOnly.FromDateTime(r.GetDateTime(3)), GroupSize = r.GetInt32(4),
                Visitor = new Visitor { FirstName = r.GetString(5), LastName = r.GetString(6) }
            });
            return View(visits);
        }

        public async Task<IActionResult> VisitCreate()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            ViewBag.Visitors = await GetListAsync("SELECT VisitorID, FirstName, LastName FROM Visitors", con, r => new Visitor { VisitorID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2) });
            ViewBag.Enclosures = await GetListAsync("SELECT EnclosureCode, SpeciesType FROM Enclosures", con, r => new Enclosure { EnclosureCode = r.GetString(0), SpeciesType = r.GetString(1) });
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> VisitCreate(Visit v)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            if (!ModelState.IsValid) {
                using var con2 = await _dbFactory.CreateConnectionAsync();
                ViewBag.Visitors = await GetListAsync("SELECT VisitorID, FirstName, LastName FROM Visitors", con2, r => new Visitor { VisitorID = r.GetInt32(0), FirstName = r.GetString(1), LastName = r.GetString(2) });
                ViewBag.Enclosures = await GetListAsync("SELECT EnclosureCode, SpeciesType FROM Enclosures", con2, r => new Enclosure { EnclosureCode = r.GetString(0), SpeciesType = r.GetString(1) });
                return View(v);
            }
            using var con = await _dbFactory.CreateConnectionAsync();
            using var cmd = new SqlCommand("INSERT INTO Visits (VisitorID, EnclosureCode, VisitDate, GroupSize) VALUES (@V, @E, @D, @S)", con);
            cmd.Parameters.AddWithValue("@V", v.VisitorID);
            cmd.Parameters.AddWithValue("@E", v.EnclosureCode);
            cmd.Parameters.AddWithValue("@D", v.VisitDate.ToDateTime(TimeOnly.MinValue));
            cmd.Parameters.AddWithValue("@S", v.GroupSize);
            await cmd.ExecuteNonQueryAsync();
            TempData["Success"] = "Visit record added.";
            return RedirectToAction("Visits");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> VisitDelete(int id)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            using (var cmd = new SqlCommand("SELECT * FROM Visits WHERE VisitID=@Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    var vid = r.GetInt32(1); var enc = r.GetString(2); var date = r.GetDateTime(3); var size = r.GetInt32(4);
                    r.Close();
                    using var arch = new SqlCommand("INSERT INTO DeletedVisits (OriginalVisitID, VisitorID, EnclosureCode, VisitDate, GroupSize, DeletedAt) VALUES (@O, @V, @E, @D, @S, @At)", con);
                    arch.Parameters.AddWithValue("@O", id); arch.Parameters.AddWithValue("@V", vid); arch.Parameters.AddWithValue("@E", enc); arch.Parameters.AddWithValue("@D", date); arch.Parameters.AddWithValue("@S", size); arch.Parameters.AddWithValue("@At", DateTime.Now);
                    await arch.ExecuteNonQueryAsync();

                    using var del = new SqlCommand("DELETE FROM Visits WHERE VisitID=@Id", con);
                    del.Parameters.AddWithValue("@Id", id);
                    await del.ExecuteNonQueryAsync();
                    TempData["Success"] = "Visit deleted and archived.";
                }
            }
            return RedirectToAction("Visits");
        }

        // kapı kontrolü
        public async Task<IActionResult> GateControl()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            return View(new GateControlViewModel { RecentEntries = await GetRecentGateEntriesAsync(con) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> GateControl(int appointmentId, string? notes)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            
            Appointment? appt = null;
            using (var cmd = new SqlCommand(@"
                SELECT a.AppointmentID, a.IsPaid, a.Status, a.UserID, u.FirstName, u.LastName, u.Email, u.Username, a.EnclosureCode, a.AppointmentDate, a.GroupSize, e.SpeciesType
                FROM Appointments a 
                JOIN AppUsers u ON a.UserID = u.UserID 
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode
                WHERE a.AppointmentID = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", appointmentId);
                using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync()) appt = new Appointment {
                    AppointmentID = r.GetInt32(0), IsPaid = r.GetBoolean(1), Status = r.GetString(2), UserID = r.GetInt32(3),
                    User = new AppUser { FirstName = r.GetString(4), LastName = r.GetString(5), Email = r.GetString(6), Username = r.GetString(7) },
                    EnclosureCode = r.IsDBNull(8)?null:r.GetString(8), AppointmentDate = DateOnly.FromDateTime(r.GetDateTime(9)), GroupSize = r.GetInt32(10),
                    Enclosure = new Enclosure { SpeciesType = r.IsDBNull(11)?null:r.GetString(11) }
                };
            }

            var model = new GateControlViewModel { RecentEntries = await GetRecentGateEntriesAsync(con) };
            if (appt == null) { model.IsSuccess = false; model.Message = "Not found"; return View(model); }
            if (!appt.IsPaid) { model.IsSuccess = false; model.FoundAppointment = appt; model.Message = "Not paid"; return View(model); }
            if (appt.Status == "Cancelled" || appt.Status == "Completed") { model.IsSuccess = false; model.FoundAppointment = appt; model.Message = appt.Status; return View(model); }
            if (appt.AppointmentDate < DateOnly.FromDateTime(DateTime.Today)) { model.IsSuccess = false; model.FoundAppointment = appt; model.Message = "Past dated appointment"; return View(model); }

            // girişi kaydet
            using (var cmd = new SqlCommand("INSERT INTO GateEntries (AppointmentID, EntryTime, CheckedInBy, Notes) VALUES (@AId, @At, @By, @Notes)", con)) {
                cmd.Parameters.AddWithValue("@AId", appt.AppointmentID);
                cmd.Parameters.AddWithValue("@At", DateTime.Now);
                cmd.Parameters.AddWithValue("@By", HttpContext.Session.GetString("Username") ?? "admin");
                cmd.Parameters.AddWithValue("@Notes", (object)notes ?? "Normal entry");
                await cmd.ExecuteNonQueryAsync();
            }

            // ziyaretçi takibi
            int visitorId;
            using (var cmd = new SqlCommand("SELECT VisitorID FROM Visitors WHERE FirstName=@F AND LastName=@L", con)) {
                cmd.Parameters.AddWithValue("@F", appt.User!.FirstName); cmd.Parameters.AddWithValue("@L", appt.User!.LastName);
                var result = await cmd.ExecuteScalarAsync();
                if (result != null) visitorId = (int)result;
                else {
                    using (var ins = new SqlCommand("INSERT INTO Visitors (FirstName, LastName, ContactInfo) OUTPUT INSERTED.VisitorID VALUES (@F, @L, @C)", con)) {
                        ins.Parameters.AddWithValue("@F", appt.User.FirstName); ins.Parameters.AddWithValue("@L", appt.User.LastName); ins.Parameters.AddWithValue("@C", appt.User.Email);
                        visitorId = (int)await ins.ExecuteScalarAsync();
                    }
                }
            }
            using (var cmd = new SqlCommand("INSERT INTO Visits (VisitorID, EnclosureCode, VisitDate, GroupSize) VALUES (@VId, @Enc, @Date, @Size)", con)) {
                cmd.Parameters.AddWithValue("@VId", visitorId); cmd.Parameters.AddWithValue("@Enc", (object)appt.EnclosureCode ?? "General");
                cmd.Parameters.AddWithValue("@Date", appt.AppointmentDate.ToDateTime(TimeOnly.MinValue)); cmd.Parameters.AddWithValue("@Size", appt.GroupSize);
                await cmd.ExecuteNonQueryAsync();
            }

            using (var cmd = new SqlCommand("UPDATE Appointments SET Status='Completed' WHERE AppointmentID=@Id", con)) { cmd.Parameters.AddWithValue("@Id", appt.AppointmentID); await cmd.ExecuteNonQueryAsync(); }

            model.IsSuccess = true; model.FoundAppointment = appt; model.Message = "Entry confirmed";
            model.RecentEntries = await GetRecentGateEntriesAsync(con);
            return View(model);
        }

        // randevular
        public async Task<IActionResult> Appointments(string? status)
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            var appointments = new List<Appointment>();
            using var con = await _dbFactory.CreateConnectionAsync();
            var sql = @"
                SELECT a.AppointmentID, a.UserID, u.Username, a.EnclosureCode, e.SpeciesType, a.AppointmentDate, a.AppointmentTime, a.GroupSize, a.Status, a.IsPaid
                FROM Appointments a
                JOIN AppUsers u ON a.UserID = u.UserID
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode";
            if (!string.IsNullOrEmpty(status)) sql += " WHERE a.Status = @Status";
            sql += " ORDER BY a.AppointmentDate DESC, a.AppointmentTime";

            using (var cmd = new SqlCommand(sql, con)) {
                if (!string.IsNullOrEmpty(status)) cmd.Parameters.AddWithValue("@Status", status);
                using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    appointments.Add(new Appointment {
                        AppointmentID = r.GetInt32(0), UserID = r.GetInt32(1), User = new AppUser { Username = r.GetString(2) },
                        EnclosureCode = r.IsDBNull(3)?null:r.GetString(3), Enclosure = new Enclosure { SpeciesType = r.IsDBNull(4)?null:r.GetString(4) },
                        AppointmentDate = DateOnly.FromDateTime(r.GetDateTime(5)), AppointmentTime = r.GetTimeSpan(6), GroupSize = r.GetInt32(7), Status = r.GetString(8), IsPaid = r.GetBoolean(9)
                    });
            }

            ViewBag.TotalCount = await GetCountAsync("Appointments", con);
            ViewBag.WaitingCount = await GetStatusCountAsync("Waiting", con);
            ViewBag.ApprovedCount = await GetStatusCountAsync("Approved", con);
            ViewBag.CompletedCount = await GetStatusCountAsync("Completed", con);
            ViewBag.CancelledCount = await GetStatusCountAsync("Cancelled", con);
            ViewBag.CurrentStatus = status;

            return View(appointments);
        }

        private async Task<int> GetStatusCountAsync(string status, SqlConnection con)
        {
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE Status=@S", con);
            cmd.Parameters.AddWithValue("@S", status);
            return (int)await cmd.ExecuteScalarAsync();
        }

        // arşiv
        public async Task<IActionResult> Archive()
        {
            if (!IsAdmin()) return AdminLoginRedirect();
            using var con = await _dbFactory.CreateConnectionAsync();
            
            ViewBag.DeletedStaff = await GetListAsync("SELECT * FROM DeletedStaff ORDER BY DeletedAt DESC", con, r => new DeletedStaff {
                DeletedID = r.GetInt32(0), OriginalStaffID = r.IsDBNull(1)?null:r.GetInt32(1), FirstName = r.IsDBNull(2)?null:r.GetString(2),
                LastName = r.IsDBNull(3)?null:r.GetString(3), ContactInfo = r.IsDBNull(4)?null:r.GetString(4), Role = r.IsDBNull(5)?null:r.GetString(5),
                TeamID = r.IsDBNull(6)?null:r.GetInt32(6), DeletedAt = r.GetDateTime(7)
            });

            ViewBag.DeletedAnimals = await GetListAsync("SELECT * FROM DeletedAnimals ORDER BY DeletedAt DESC", con, r => new DeletedAnimal {
                DeletedID = r.GetInt32(0), OriginalAnimalID = r.IsDBNull(1)?null:r.GetInt32(1), Name = r.IsDBNull(2)?null:r.GetString(2),
                Category = r.IsDBNull(3)?null:r.GetString(3), Species = r.IsDBNull(4)?null:r.GetString(4), EnclosureCode = r.IsDBNull(5)?null:r.GetString(5),
                TeamID = r.IsDBNull(6)?null:r.GetInt32(6), DeleteReason = r.IsDBNull(7)?null:r.GetString(7), DeletedAt = r.GetDateTime(8)
            });

            ViewBag.DeletedEnclosures = await GetListAsync("SELECT * FROM DeletedEnclosures ORDER BY DeletedAt DESC", con, r => new DeletedEnclosure {
                DeletedID = r.GetInt32(0), OriginalEnclosureCode = r.IsDBNull(1)?null:r.GetString(1), Capacity = r.IsDBNull(2)?null:r.GetInt32(2),
                SpeciesType = r.IsDBNull(3)?null:r.GetString(3), VisitStartTime = r.IsDBNull(4)?null:r.GetTimeSpan(4), VisitEndTime = r.IsDBNull(5)?null:r.GetTimeSpan(5),
                DeletedAt = r.GetDateTime(7) // VisitDays is at 6
            });

            ViewBag.DeletedVisitors = await GetListAsync("SELECT * FROM DeletedVisitors ORDER BY DeletedAt DESC", con, r => new DeletedVisitor {
                DeletedID = r.GetInt32(0), OriginalVisitorID = r.IsDBNull(1)?null:r.GetInt32(1), FirstName = r.IsDBNull(2)?null:r.GetString(2),
                LastName = r.IsDBNull(3)?null:r.GetString(3), ContactInfo = r.IsDBNull(4)?null:r.GetString(4), DeletedAt = r.GetDateTime(5)
            });

            ViewBag.DeletedVisits = await GetListAsync("SELECT * FROM DeletedVisits ORDER BY DeletedAt DESC", con, r => new DeletedVisit {
                DeletedID = r.GetInt32(0), OriginalVisitID = r.IsDBNull(1)?null:r.GetInt32(1), VisitorID = r.IsDBNull(2)?null:r.GetInt32(2),
                EnclosureCode = r.IsDBNull(3)?null:r.GetString(3), VisitDate = r.IsDBNull(4)?null:DateOnly.FromDateTime(r.GetDateTime(4)),
                GroupSize = r.IsDBNull(5)?null:r.GetInt32(5), DeletedAt = r.GetDateTime(6)
            });

            return View();
        }


        // yardımcılar
        private async Task<List<T>> GetListAsync<T>(string sql, SqlConnection con, Func<SqlDataReader, T> mapper)
        {
            var list = new List<T>();
            using var cmd = new SqlCommand(sql, con);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) list.Add(mapper(r));
            return list;
        }

        private async Task<List<GateEntry>> GetRecentGateEntriesAsync(SqlConnection con)
        {
            var list = new List<GateEntry>();
            using var cmd = new SqlCommand(@"
                SELECT TOP 20 g.GateEntryID, g.EntryTime, g.CheckedInBy, g.Notes, a.AppointmentID, u.Username, e.SpeciesType
                FROM GateEntries g
                JOIN Appointments a ON g.AppointmentID = a.AppointmentID
                JOIN AppUsers u ON a.UserID = u.UserID
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode
                ORDER BY g.EntryTime DESC", con);
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) list.Add(new GateEntry {
                GateEntryID = r.GetInt32(0), EntryTime = r.GetDateTime(1), CheckedInBy = r.GetString(2), Notes = r.IsDBNull(3)?null:r.GetString(3),
                AppointmentID = r.GetInt32(4),
                Appointment = new Appointment { AppointmentID = r.GetInt32(4), User = new AppUser { Username = r.GetString(5) }, Enclosure = new Enclosure { SpeciesType = r.IsDBNull(6)?null:r.GetString(6) } }
            });
            return list;
        }
    }
}
