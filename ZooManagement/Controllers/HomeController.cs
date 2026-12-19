using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ZooManagement.Data;
using ZooManagement.Models;

namespace ZooManagement.Controllers
{
    public class HomeController : Controller
    {
        private readonly SqlConnectionFactory _db;
        public HomeController(SqlConnectionFactory db) { _db = db; }

        private bool IsLoggedIn()  => HttpContext.Session.GetString("Username") != null;
        private bool IsAdminUser() => HttpContext.Session.GetString("IsAdmin") == "True";

        // giriş sayfası
        public async Task<IActionResult> Landing()
        {
            if (IsLoggedIn())
                return IsAdminUser() ? RedirectToAction("Index", "Admin") : RedirectToAction("Index");

            await using var con = await _db.CreateConnectionAsync();

            // istatistikler
            ViewBag.AnimalCount    = (int)(await new SqlCommand("SELECT COUNT(1) FROM Animals",  con).ExecuteScalarAsync())!;
            ViewBag.EnclosureCount = (int)(await new SqlCommand("SELECT COUNT(1) FROM Enclosures", con).ExecuteScalarAsync())!;
            ViewBag.VisitorCount   = (int)(await new SqlCommand("SELECT COUNT(1) FROM Visitors",  con).ExecuteScalarAsync())!;
            ViewBag.SpeciesCount   = (int)(await new SqlCommand("SELECT COUNT(DISTINCT Species) FROM Animals", con).ExecuteScalarAsync())!;

            // fiyatlar
            var pricings = new List<Pricing>();
            await using (var r = await new SqlCommand("SELECT PricingID,Name,Description,Price,Category,Features,IsActive,SortOrder FROM Pricings WHERE IsActive=1 ORDER BY SortOrder", con).ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                    pricings.Add(new Pricing { PricingID=r.GetInt32(0), Name=r.GetString(1), Description=r.IsDBNull(2)?null:r.GetString(2), Price=r.GetDecimal(3), Category=r.GetString(4), Features=r.IsDBNull(5)?null:r.GetString(5), IsActive=r.GetBoolean(6), SortOrder=r.GetInt32(7) });
            }
            ViewBag.Pricings = pricings;

            // servis saatleri
            var buses = new List<BusSchedule>();
            await using (var r = await new SqlCommand("SELECT BusScheduleID,RouteName,RouteDescription,Stops,DepartureTimes,ColorCode,IsActive FROM BusSchedules WHERE IsActive=1", con).ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                    buses.Add(new BusSchedule { BusScheduleID=r.GetInt32(0), RouteName=r.GetString(1), RouteDescription=r.IsDBNull(2)?null:r.GetString(2), Stops=r.IsDBNull(3)?null:r.GetString(3), DepartureTimes=r.IsDBNull(4)?null:r.GetString(4), ColorCode=r.IsDBNull(5)?null:r.GetString(5), IsActive=r.GetBoolean(6) });
            }
            ViewBag.BusSchedules = buses;

            // kafesler ve hayvanlar
            ViewBag.Enclosures = await GetEnclosuresWithAnimalsAsync(con);

            return View();
        }

        // kullanıcı paneli ana sayfa
        public async Task<IActionResult> Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");

            await using var con = await _db.CreateConnectionAsync();

            ViewBag.AnimalCount    = (int)(await new SqlCommand("SELECT COUNT(1) FROM Animals",   con).ExecuteScalarAsync())!;
            ViewBag.EnclosureCount = (int)(await new SqlCommand("SELECT COUNT(1) FROM Enclosures",con).ExecuteScalarAsync())!;
            ViewBag.SpeciesCount   = (int)(await new SqlCommand("SELECT COUNT(DISTINCT Species) FROM Animals", con).ExecuteScalarAsync())!;

            // fiyatlar
            var pricings = new List<Pricing>();
            await using (var r = await new SqlCommand("SELECT PricingID,Name,Description,Price,Category,Features,IsActive,SortOrder FROM Pricings WHERE IsActive=1 ORDER BY SortOrder", con).ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                    pricings.Add(new Pricing { PricingID=r.GetInt32(0), Name=r.GetString(1), Description=r.IsDBNull(2)?null:r.GetString(2), Price=r.GetDecimal(3), Category=r.GetString(4), Features=r.IsDBNull(5)?null:r.GetString(5), IsActive=r.GetBoolean(6), SortOrder=r.GetInt32(7) });
            }
            ViewBag.Pricings = pricings;

            // servis saatleri
            var buses = new List<BusSchedule>();
            await using (var r = await new SqlCommand("SELECT BusScheduleID,RouteName,RouteDescription,Stops,DepartureTimes,ColorCode,IsActive FROM BusSchedules WHERE IsActive=1", con).ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                    buses.Add(new BusSchedule { BusScheduleID=r.GetInt32(0), RouteName=r.GetString(1), RouteDescription=r.IsDBNull(2)?null:r.GetString(2), Stops=r.IsDBNull(3)?null:r.GetString(3), DepartureTimes=r.IsDBNull(4)?null:r.GetString(4), ColorCode=r.IsDBNull(5)?null:r.GetString(5), IsActive=r.GetBoolean(6) });
            }
            ViewBag.BusSchedules = buses;

            // türe göre hayvanlar
            var bySpecies = new List<dynamic>();
            await using (var r = await new SqlCommand("SELECT Species, COUNT(1) AS Cnt FROM Animals GROUP BY Species", con).ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                    bySpecies.Add(new { Species = r.GetString(0), Count = r.GetInt32(1) });
            }
            ViewBag.AnimalsBySpecies = bySpecies;

            var enclosures = await GetEnclosuresWithAnimalsAsync(con);
            return View(enclosures);
        }

        // kafesler
        public async Task<IActionResult> Enclosures()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");
            await using var con = await _db.CreateConnectionAsync();
            return View(await GetEnclosuresWithAnimalsAsync(con));
        }

        // hayvanlar
        public async Task<IActionResult> Animals()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");

            await using var con = await _db.CreateConnectionAsync();
            var animals = new List<Animal>();
            await using var r = await new SqlCommand(@"
                SELECT a.AnimalID, a.Name, a.Species, a.EnclosureCode, a.TeamID, a.Category,
                       e.SpeciesType, t.ResponsibleSpecies
                FROM Animals a
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode
                LEFT JOIN Teams t ON a.TeamID = t.TeamID", con).ExecuteReaderAsync();
            while (await r.ReadAsync())
                animals.Add(new Animal
                {
                    AnimalID     = r.GetInt32(0),
                    Name         = r.GetString(1),
                    Species      = r.GetString(2),
                    EnclosureCode= r.IsDBNull(3) ? null : r.GetString(3),
                    TeamID       = r.IsDBNull(4) ? null : r.GetInt32(4),
                    Category     = r.IsDBNull(5) ? null : r.GetString(5),
                    Enclosure    = r.IsDBNull(6) ? null : new Enclosure { SpeciesType = r.GetString(6) },
                    Team         = r.IsDBNull(7) ? null : new Team { ResponsibleSpecies = r.GetString(8) }
                });
            return View(animals);
        }

        // ekipler
        public async Task<IActionResult> Teams()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");

            await using var con = await _db.CreateConnectionAsync();
            var teams = new List<Team>();
            await using var r = await new SqlCommand(@"
                SELECT t.TeamID, t.ResponsibleSpecies,
                       (SELECT COUNT(*) FROM Staff s WHERE s.TeamID = t.TeamID) AS StaffCount,
                       (SELECT COUNT(*) FROM Animals a WHERE a.TeamID = t.TeamID) AS AnimalCount
                FROM Teams t", con).ExecuteReaderAsync();
            while (await r.ReadAsync())
                teams.Add(new Team { 
                    TeamID = r.GetInt32(0), 
                    ResponsibleSpecies = r.GetString(1),
                    StaffCount = r.GetInt32(2),
                    AnimalCount = r.GetInt32(3)
                });
            return View(teams);
        }

        // personel
        public async Task<IActionResult> Staff()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");

            await using var con = await _db.CreateConnectionAsync();
            var staff = new List<Staff>();
            await using var r = await new SqlCommand(@"
                SELECT s.StaffID, s.FirstName, s.LastName, s.Role, s.ContactInfo, s.TeamID, t.ResponsibleSpecies
                FROM Staff s LEFT JOIN Teams t ON s.TeamID = t.TeamID", con).ExecuteReaderAsync();
            while (await r.ReadAsync())
                staff.Add(new Staff
                {
                    StaffID     = r.GetInt32(0),
                    FirstName   = r.GetString(1),
                    LastName    = r.GetString(2),
                    Role        = r.IsDBNull(3) ? null : r.GetString(3),
                    ContactInfo = r.IsDBNull(4) ? null : r.GetString(4),
                    TeamID      = r.IsDBNull(5) ? null : r.GetInt32(5),
                    Team        = r.IsDBNull(6) ? null : new Team { ResponsibleSpecies = r.GetString(6) }
                });
            return View(staff);
        }

        // besleme
        public async Task<IActionResult> Feeding()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");

            await using var con = await _db.CreateConnectionAsync();
            var schedules = new List<FeedingSchedule>();
            await using var r = await new SqlCommand(@"
                SELECT f.ScheduleID, f.AnimalID, f.FeedingTime, f.FoodType, a.Name, a.Species
                FROM FeedingSchedules f LEFT JOIN Animals a ON f.AnimalID = a.AnimalID", con).ExecuteReaderAsync();
            while (await r.ReadAsync())
                schedules.Add(new FeedingSchedule
                {
                    FeedingID = r.GetInt32(0),
                    AnimalID  = r.GetInt32(1),
                    FeedingTime = r.GetTimeSpan(2),
                    FoodType  = r.GetString(3),
                    Animal    = (r.IsDBNull(4) || r.IsDBNull(5)) ? null : new Animal { Name = r.GetString(4), Species = r.GetString(5) }
                });
            return View(schedules);
        }

        // sağlık
        public async Task<IActionResult> Medical()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");

            await using var con = await _db.CreateConnectionAsync();
            var records = new List<MedicalRecord>();
            await using var r = await new SqlCommand(@"
                SELECT m.RecordID, m.AnimalID, m.StaffID, m.InterventionDate, m.Description,
                       a.Name, s.FirstName, s.LastName
                FROM MedicalRecords m
                LEFT JOIN Animals a ON m.AnimalID = a.AnimalID
                LEFT JOIN Staff s ON m.StaffID = s.StaffID", con).ExecuteReaderAsync();
            while (await r.ReadAsync())
                records.Add(new MedicalRecord
                {
                    RecordID   = r.GetInt32(0),
                    AnimalID   = r.GetInt32(1),
                    StaffID    = r.IsDBNull(2) ? null : r.GetInt32(2),
                    InterventionDate = r.GetDateTime(3),
                    Description = r.IsDBNull(4) ? null : r.GetString(4),
                    Animal     = r.IsDBNull(5) ? null : new Animal { Name = r.GetString(5) },
                    Staff      = (r.IsDBNull(6) || r.IsDBNull(7)) ? null : new Staff { FirstName = r.GetString(6), LastName = r.GetString(7) }
                });
            return View(records);
        }

        // randevu alma
        public async Task<IActionResult> BookAppointment()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");
            await using var con = await _db.CreateConnectionAsync();
            ViewBag.Enclosures = await GetEnclosuresWithAnimalsAsync(con);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookAppointment(List<string> EnclosureCodes, DateOnly AppointmentDate, TimeSpan AppointmentTime, int GroupSize)
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");

            var userIdStr = HttpContext.Session.GetString("UserID");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Landing");

            if (EnclosureCodes == null || !EnclosureCodes.Any())
            {
                ModelState.AddModelError("", "Please select at least one enclosure.");
                await using var conErr = await _db.CreateConnectionAsync();
                ViewBag.Enclosures = await GetEnclosuresWithAnimalsAsync(conErr);
                return View();
            }

            var userId = int.Parse(userIdStr);

            // geçmiş tarih kontrolü
            var now = DateTime.Now;
            var appointmentDateTime = AppointmentDate.ToDateTime(TimeOnly.FromTimeSpan(AppointmentTime));
            if (appointmentDateTime < now)
            {
                ModelState.AddModelError("", "Geçmiş bir tarihe veya saate randevu alamazsınız. Lütfen geçerli bir tarih ve saat seçiniz.");
                await using var conErr = await _db.CreateConnectionAsync();
                ViewBag.Enclosures = await GetEnclosuresWithAnimalsAsync(conErr);
                return View();
            }

            var appointmentIds = new List<int>();

            await using var con = await _db.CreateConnectionAsync();

            foreach (var code in EnclosureCodes)
            {
                // kafes bilgisini çek
                Enclosure? enc = null;
                await using (var cmd = new SqlCommand("SELECT EnclosureCode, VisitDays, VisitStartTime, VisitEndTime FROM Enclosures WHERE EnclosureCode = @Code", con))
                {
                    cmd.Parameters.AddWithValue("@Code", code);
                    await using var r = await cmd.ExecuteReaderAsync();
                    if (await r.ReadAsync())
                        enc = new Enclosure
                        {
                            EnclosureCode  = r.GetString(0),
                            VisitDays      = r.IsDBNull(1) ? null : r.GetString(1),
                            VisitStartTime = r.IsDBNull(2) ? default : r.GetTimeSpan(2),
                            VisitEndTime   = r.IsDBNull(3) ? default : r.GetTimeSpan(3)
                        };
                }

                if (enc == null) continue;

                var appointmentDayOfWeek = AppointmentDate.DayOfWeek.ToString();
                if (enc.VisitDays != null && !enc.VisitDays.Contains(appointmentDayOfWeek, StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError("", $"{code} enclosure is closed for visits on the selected date.");
                    continue;
                }

                if (AppointmentTime < enc.VisitStartTime || AppointmentTime > enc.VisitEndTime)
                {
                    ModelState.AddModelError("", $"Visit hours for {code}: {enc.VisitStartTime:hh\\:mm} - {enc.VisitEndTime:hh\\:mm}");
                    continue;
                }

                await using var insertCmd = new SqlCommand(@"
                    INSERT INTO Appointments (UserID, EnclosureCode, AppointmentDate, AppointmentTime, GroupSize, Status, IsPaid, CreatedAt)
                    OUTPUT INSERTED.AppointmentID
                    VALUES (@UserID, @Code, @Date, @Time, @GroupSize, 'Waiting', 0, @Now)", con);
                insertCmd.Parameters.AddWithValue("@UserID",    userId);
                insertCmd.Parameters.AddWithValue("@Code",      code);
                insertCmd.Parameters.AddWithValue("@Date",      AppointmentDate.ToDateTime(TimeOnly.MinValue));
                insertCmd.Parameters.AddWithValue("@Time",      AppointmentTime);
                insertCmd.Parameters.AddWithValue("@GroupSize", GroupSize);
                insertCmd.Parameters.AddWithValue("@Now",       DateTime.Now);
                var newId = (int)(await insertCmd.ExecuteScalarAsync())!;
                appointmentIds.Add(newId);
            }

            if (!ModelState.IsValid || !appointmentIds.Any())
            {
                ViewBag.Enclosures = await GetEnclosuresWithAnimalsAsync(con);
                return View();
            }

            TempData["AppointmentIDs"] = string.Join(",", appointmentIds);
            return RedirectToAction("Payment");
        }

        // ödeme
        public async Task<IActionResult> Payment(int? id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");

            if (id.HasValue) TempData["AppointmentIDs"] = id.Value.ToString();

            var idsStr = TempData["AppointmentIDs"]?.ToString();
            if (string.IsNullOrEmpty(idsStr)) return RedirectToAction("MyAppointments");

            var idList = idsStr.Split(',').Select(int.Parse).ToList();
            var appointments = await GetAppointmentsWithEnclosureAsync(idList);
            if (!appointments.Any()) return RedirectToAction("MyAppointments");

            decimal totalAmount = appointments.Sum(a => a.GroupSize * 50);
            var model = new PaymentViewModel { AppointmentIDs = idList, Appointments = appointments, TotalAmount = totalAmount };
            TempData["AppointmentIDs"] = idsStr;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Payment(PaymentViewModel model)
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");

            var idsStr = TempData["AppointmentIDs"]?.ToString();
            if (!string.IsNullOrEmpty(idsStr))
            {
                model.AppointmentIDs = idsStr.Split(',').Select(int.Parse).ToList();
                TempData.Keep("AppointmentIDs");
            }

            model.Appointments = await GetAppointmentsWithEnclosureAsync(model.AppointmentIDs);
            model.TotalAmount  = model.Appointments.Sum(a => a.GroupSize * 50);

            if (!ModelState.IsValid) return View(model);

            var paymentRef = Guid.NewGuid().ToString()[..8].ToUpper();

            await using var con = await _db.CreateConnectionAsync();
            foreach (var apptId in model.AppointmentIDs)
            {
                await using var cmd = new SqlCommand(@"
                    UPDATE Appointments
                    SET IsPaid=1, PaymentDate=@Now, PaymentRef=@Ref, Status='Approved'
                    WHERE AppointmentID=@ID", con);
                cmd.Parameters.AddWithValue("@Now", DateTime.Now);
                cmd.Parameters.AddWithValue("@Ref", paymentRef);
                cmd.Parameters.AddWithValue("@ID",  apptId);
                await cmd.ExecuteNonQueryAsync();
            }

            TempData["Success"] = "Your payment has been received and your appointments are confirmed!";
            return RedirectToAction("MyAppointments");
        }

        // randevularım
        public async Task<IActionResult> MyAppointments()
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");
            if (IsAdminUser()) return RedirectToAction("Index", "Admin");

            var userIdStr = HttpContext.Session.GetString("UserID");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Landing");

            var userId = int.Parse(userIdStr);
            await using var con = await _db.CreateConnectionAsync();
            var appointments = new List<Appointment>();

            await using var cmd = new SqlCommand(@"
                SELECT a.AppointmentID, a.UserID, a.EnclosureCode, a.AppointmentDate, a.AppointmentTime,
                       a.GroupSize, a.Status, a.IsPaid, a.PaymentDate, a.PaymentRef, a.CreatedAt,
                       e.SpeciesType
                FROM Appointments a
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode
                WHERE a.UserID = @UserID
                ORDER BY a.AppointmentDate DESC, a.AppointmentTime", con);
            cmd.Parameters.AddWithValue("@UserID", userId);

            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                appointments.Add(new Appointment
                {
                    AppointmentID   = r.GetInt32(0),
                    UserID          = r.GetInt32(1),
                    EnclosureCode   = r.IsDBNull(2) ? null : r.GetString(2),
                    AppointmentDate = DateOnly.FromDateTime(r.GetDateTime(3)),
                    AppointmentTime = r.GetTimeSpan(4),
                    GroupSize       = r.GetInt32(5),
                    Status          = r.GetString(6),
                    IsPaid          = r.GetBoolean(7),
                    PaymentDate     = r.IsDBNull(8) ? null : r.GetDateTime(8),
                    PaymentRef      = r.IsDBNull(9) ? null : r.GetString(9),
                    CreatedAt       = r.GetDateTime(10),
                    Enclosure       = r.IsDBNull(11) ? null : new Enclosure { SpeciesType = r.GetString(11) }
                });

            return View(appointments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Landing");

            var userIdStr = HttpContext.Session.GetString("UserID");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Landing");

            var userId = int.Parse(userIdStr);
            await using var con = await _db.CreateConnectionAsync();
            await using var cmd = new SqlCommand(@"
                UPDATE Appointments SET Status='Cancelled'
                WHERE AppointmentID=@ID AND UserID=@UserID", con);
            cmd.Parameters.AddWithValue("@ID",     id);
            cmd.Parameters.AddWithValue("@UserID", userId);
            var affected = await cmd.ExecuteNonQueryAsync();
            if (affected > 0) TempData["Success"] = "Appointment cancelled.";

            return RedirectToAction("MyAppointments");
        }

        public IActionResult Error() => View();

        // yardımcılar
        private async Task<List<Enclosure>> GetEnclosuresWithAnimalsAsync(SqlConnection con)
        {
            var enclosures = new Dictionary<string, Enclosure>();
            await using var r = await new SqlCommand(@"
                SELECT e.EnclosureCode, e.Capacity, e.SpeciesType, e.VisitDays, e.VisitStartTime, e.VisitEndTime,
                       a.AnimalID, a.Name, a.Species, a.Category
                FROM Enclosures e
                LEFT JOIN Animals a ON a.EnclosureCode = e.EnclosureCode", con).ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var code = r.GetString(0);
                if (!enclosures.TryGetValue(code, out var enc))
                {
                    enc = new Enclosure
                    {
                        EnclosureCode  = code,
                        Capacity       = r.GetInt32(1),
                        SpeciesType    = r.IsDBNull(2) ? null : r.GetString(2),
                        VisitDays      = r.IsDBNull(3) ? null : r.GetString(3),
                        VisitStartTime = r.IsDBNull(4) ? default : r.GetTimeSpan(4),
                        VisitEndTime   = r.IsDBNull(5) ? default : r.GetTimeSpan(5),
                        Animals        = new List<Animal>()
                    };
                    enclosures[code] = enc;
                }
                if (!r.IsDBNull(6))
                    enc.Animals.Add(new Animal
                    {
                        AnimalID = r.GetInt32(6),
                        Name     = r.GetString(7),
                        Species  = r.GetString(8),
                        Category = r.IsDBNull(9) ? null : r.GetString(9)
                    });
            }
            foreach (var enc in enclosures.Values)
            {
                enc.CurrentAnimalCount = enc.Animals.Count;
            }
            return enclosures.Values.ToList();
        }

        private async Task<List<Appointment>> GetAppointmentsWithEnclosureAsync(List<int> ids)
        {
            if (!ids.Any()) return new List<Appointment>();
            await using var con = await _db.CreateConnectionAsync();
            var inClause = string.Join(",", ids);
            var appointments = new List<Appointment>();
            await using var r = await new SqlCommand($@"
                SELECT a.AppointmentID, a.UserID, a.EnclosureCode, a.AppointmentDate, a.AppointmentTime,
                       a.GroupSize, a.Status, a.IsPaid, a.PaymentDate, a.PaymentRef, a.CreatedAt,
                       e.SpeciesType
                FROM Appointments a
                LEFT JOIN Enclosures e ON a.EnclosureCode = e.EnclosureCode
                WHERE a.AppointmentID IN ({inClause})", con).ExecuteReaderAsync();
            while (await r.ReadAsync())
                appointments.Add(new Appointment
                {
                    AppointmentID   = r.GetInt32(0),
                    UserID          = r.GetInt32(1),
                    EnclosureCode   = r.IsDBNull(2) ? null : r.GetString(2),
                    AppointmentDate = DateOnly.FromDateTime(r.GetDateTime(3)),
                    AppointmentTime = r.GetTimeSpan(4),
                    GroupSize       = r.GetInt32(5),
                    Status          = r.GetString(6),
                    IsPaid          = r.GetBoolean(7),
                    PaymentDate     = r.IsDBNull(8) ? null : r.GetDateTime(8),
                    PaymentRef      = r.IsDBNull(9) ? null : r.GetString(9),
                    CreatedAt       = r.GetDateTime(10),
                    Enclosure       = r.IsDBNull(11) ? null : new Enclosure { SpeciesType = r.GetString(11) }
                });
            return appointments;
        }
    }
}
