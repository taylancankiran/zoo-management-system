# Zoo Management System

A web-based university group project for managing zoo operations and visitor services. The application uses ASP.NET Core MVC and direct SQL queries through ADO.NET, without an ORM.

## Features

- Visitor registration and sign-in, with session-based access control
- Administrator dashboard and management of animal, enclosure, staff and team records
- Medical records and feeding schedules
- Visitor management, appointments, visits and gate entry tracking
- Ticket pricing and bus schedules
- Simulated payment and appointment approval workflow (no real payment processor)
- Archive views for deleted records

## Technologies

- C#, .NET 10, ASP.NET Core MVC and Razor views
- SQL Server, Microsoft.Data.SqlClient and ADO.NET
- Relational database design, foreign keys, joins and parameterized SQL queries
- HTML, CSS, JavaScript, Bootstrap and jQuery

## Project Structure

```text
ZooManagement/
├── Controllers/
├── Data/
├── Models/
├── Views/
├── wwwroot/
├── Program.cs
├── appsettings.json
└── ZooManagement.csproj
database/
├── schema.sql
├── seed_data.sql
└── ZooManagement.erdplus
```

## Local Setup (Windows)

Prerequisites: .NET 10 SDK, SQL Server Express LocalDB, and a SQL query tool such as SQL Server Management Studio (SSMS) or sqlcmd.

1. Connect to `(localdb)\MSSQLLocalDB` using Windows authentication. Use a fresh local database named `ZooManagementPortfolioTest`, distinct from the original coursework database. Confirm it does not already exist before proceeding.
2. Execute `database/schema.sql` once. It creates the database and its tables. Optionally execute `database/seed_data.sql` once to populate demonstration records. Staff and visitor names and email addresses in the demo data are fictional placeholders. The original database files are intentionally excluded.
3. Open a terminal at the repository root and run:

```powershell
cd ZooManagement
dotnet restore
dotnet build
dotnet run
```

4. Open the local address shown in the terminal. Create a test user via the registration page. Connection configuration can be overridden using the `ConnectionStrings__DefaultConnection` environment variable; never commit database credentials.

5. To test administrator features, register a disposable local test account and promote only that account through your local SQL instance. For example, if you registered the username `portfolio_demo_admin`, execute the following against the test database:

```sql
USE ZooManagementPortfolioTest;
UPDATE dbo.AppUsers SET IsAdmin = 1 WHERE Username = 'portfolio_demo_admin';
```

Then sign in through the administrator login page using the password you chose. No default administrator password is stored in this repository. Never use real payment card data.

## Limitations

This is an educational project, not a production service. Passwords use an unsalted SHA-256 hash; upgrade to a standard salted password hasher before any real deployment. The original session-based authentication and SQL queries are retained and require security review before deployment. Demo records are optional and not a full reproduction of the original database. The cleaned package has not been compiled or run against Windows LocalDB yet.

## Credits

Developed collaboratively as a university group assignment. Taylan Can Kıran participated in the project. Retain credits for other contributors and 
confirm teammate permission and rights to included assets before public distribution. Third-party library license notices remain in `wwwroot/lib/`.

## Contributions

This project was developed as part of a university group assignment.

I contributed to the majority of the application, including its 
implementation and database integration.

**Developer:** Taylan Can Kıran
