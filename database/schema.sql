-- Portfolio copy: run once against a new, empty local database.


IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ZooManagementPortfolioTest')
BEGIN
    CREATE DATABASE ZooManagementPortfolioTest;
END
GO
USE ZooManagementPortfolioTest;
GO




CREATE TABLE Teams (
    TeamID INT PRIMARY KEY IDENTITY(1,1),
    ResponsibleSpecies VARCHAR(100) NOT NULL
);


CREATE TABLE Staff (
    StaffID    INT PRIMARY KEY IDENTITY(1,1),
    FirstName  VARCHAR(50)  NOT NULL,
    LastName   VARCHAR(50)  NOT NULL,
    ContactInfo VARCHAR(255),
    Role       VARCHAR(50)  NOT NULL,
    TeamID     INT NULL,
    FOREIGN KEY (TeamID) REFERENCES Teams(TeamID)
        ON DELETE SET NULL   
);


CREATE TABLE Enclosures (
    EnclosureCode  VARCHAR(20)  PRIMARY KEY,
    Capacity       INT          NOT NULL,
    SpeciesType    VARCHAR(100) NOT NULL,
    VisitStartTime TIME         NOT NULL,
    VisitEndTime   TIME         NOT NULL,
    VisitDays      VARCHAR(200) DEFAULT 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday'
);


CREATE TABLE Animals (
    AnimalID     INT PRIMARY KEY IDENTITY(1,1),
    Name         VARCHAR(50)  NOT NULL,
    Category     VARCHAR(100) NOT NULL,
    Species      VARCHAR(100) NOT NULL,
    EnclosureCode VARCHAR(20) NOT NULL,
    TeamID       INT NULL,                        
    FOREIGN KEY (EnclosureCode) REFERENCES Enclosures(EnclosureCode)
        ON DELETE CASCADE,
    FOREIGN KEY (TeamID) REFERENCES Teams(TeamID)
        ON DELETE SET NULL                        
);


CREATE TABLE MedicalRecords (
    RecordID         INT PRIMARY KEY IDENTITY(1,1),
    AnimalID         INT NOT NULL,
    StaffID          INT NULL,                     
    InterventionDate DATETIME NOT NULL,
    Description      NVARCHAR(MAX),
    FOREIGN KEY (AnimalID) REFERENCES Animals(AnimalID)
        ON DELETE CASCADE,                         
    FOREIGN KEY (StaffID) REFERENCES Staff(StaffID)
        ON DELETE SET NULL                         
);


CREATE TABLE FeedingSchedules (
    ScheduleID  INT PRIMARY KEY IDENTITY(1,1),
    AnimalID    INT NOT NULL,
    FeedingTime TIME NOT NULL,
    FoodType    VARCHAR(100) NOT NULL,
    FOREIGN KEY (AnimalID) REFERENCES Animals(AnimalID)
        ON DELETE CASCADE                          
);


CREATE TABLE Visitors (
    VisitorID   INT PRIMARY KEY IDENTITY(1,1),
    FirstName   VARCHAR(50)  NOT NULL,
    LastName    VARCHAR(50)  NOT NULL,
    ContactInfo VARCHAR(255)
);

CREATE TABLE Visits (
    VisitID      INT PRIMARY KEY IDENTITY(1,1),
    VisitorID    INT NOT NULL,
    EnclosureCode VARCHAR(20) NOT NULL,
    VisitDate    DATE NOT NULL,
    GroupSize    INT NOT NULL DEFAULT 1,
    FOREIGN KEY (VisitorID)    REFERENCES Visitors(VisitorID)
        ON DELETE CASCADE,                         -- Added
    FOREIGN KEY (EnclosureCode) REFERENCES Enclosures(EnclosureCode)
        ON DELETE CASCADE                          -- Added
);


CREATE TABLE AppUsers (
    UserID       INT PRIMARY KEY IDENTITY(1,1),
    Username     VARCHAR(50)  UNIQUE NOT NULL,
    FirstName    VARCHAR(50)  NOT NULL DEFAULT '',
    LastName     VARCHAR(50)  NOT NULL DEFAULT '',
    Email        VARCHAR(100) UNIQUE NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    RegisteredAt DATETIME     DEFAULT GETDATE(),
    IsAdmin      BIT          DEFAULT 0
);

-- ============================================================
-- ARCHIVE TABLES (Deleted Records)


CREATE TABLE DeletedStaff (
    DeletedID      INT PRIMARY KEY IDENTITY(1,1),
    OriginalStaffID INT,
    FirstName      VARCHAR(50),
    LastName       VARCHAR(50),
    ContactInfo    VARCHAR(255),
    Role           VARCHAR(50),
    TeamID         INT,
    DeletedAt      DATETIME DEFAULT GETDATE()
);

CREATE TABLE DeletedAnimals (
    DeletedID        INT PRIMARY KEY IDENTITY(1,1),
    OriginalAnimalID INT,
    Name             VARCHAR(50),
    Category         VARCHAR(100),
    Species          VARCHAR(100),
    EnclosureCode    VARCHAR(20),
    TeamID           INT,
    DeleteReason     NVARCHAR(500),       
    DeletedAt        DATETIME DEFAULT GETDATE()
);

CREATE TABLE DeletedEnclosures (
    DeletedID           INT PRIMARY KEY IDENTITY(1,1),
    OriginalEnclosureCode VARCHAR(20),
    Capacity            INT,
    SpeciesType         VARCHAR(100),
    VisitStartTime      TIME,
    VisitEndTime        TIME,
    VisitDays           VARCHAR(200),
    DeletedAt           DATETIME DEFAULT GETDATE()
);

CREATE TABLE DeletedVisitors (
    DeletedID          INT PRIMARY KEY IDENTITY(1,1),
    OriginalVisitorID  INT,
    FirstName          VARCHAR(50),
    LastName           VARCHAR(50),
    ContactInfo        VARCHAR(255),
    DeletedAt          DATETIME DEFAULT GETDATE()
);

CREATE TABLE DeletedVisits (
    DeletedID           INT PRIMARY KEY IDENTITY(1,1),
    OriginalVisitID     INT,
    VisitorID           INT,
    EnclosureCode       VARCHAR(20),
    VisitDate           DATE,
    GroupSize           INT,
    DeletedAt           DATETIME DEFAULT GETDATE()
);


CREATE TABLE BusSchedules (
    BusScheduleID    INT PRIMARY KEY IDENTITY(1,1),
    RouteName        VARCHAR(100) NOT NULL,
    RouteDescription VARCHAR(500),
    Stops            VARCHAR(500),
    DepartureTimes   VARCHAR(500) NOT NULL,
    ColorCode        VARCHAR(20),
    IsActive         BIT DEFAULT 1
);


CREATE TABLE Pricings (
    PricingID    INT PRIMARY KEY IDENTITY(1,1),
    Name         VARCHAR(100) NOT NULL,
    Description  VARCHAR(500),
    Price        DECIMAL(10,2) NOT NULL,
    Category     VARCHAR(50) NOT NULL,
    IsActive     BIT DEFAULT 1,
    Features     NVARCHAR(1000),
    SortOrder    INT DEFAULT 0
);


CREATE TABLE Appointments (
    AppointmentID   INT PRIMARY KEY IDENTITY(1,1),
    UserID          INT NOT NULL,
    EnclosureCode   VARCHAR(20) NOT NULL,
    AppointmentDate DATE NOT NULL,
    AppointmentTime TIME NOT NULL,
    GroupSize       INT NOT NULL DEFAULT 1,
    Status          NVARCHAR(20) NOT NULL DEFAULT 'Waiting',
    CreatedAt       DATETIME NOT NULL DEFAULT GETDATE(),
    IsPaid          BIT NOT NULL DEFAULT 0,
    PaymentDate     DATETIME NULL,
    PaymentRef      VARCHAR(100) NULL,
    Notes           NVARCHAR(500) NULL,
    FOREIGN KEY (UserID)       REFERENCES AppUsers(UserID)   ON DELETE CASCADE,
    FOREIGN KEY (EnclosureCode) REFERENCES Enclosures(EnclosureCode) ON DELETE CASCADE
);


CREATE TABLE GateEntries (
    GateEntryID    INT PRIMARY KEY IDENTITY(1,1),
    AppointmentID  INT NOT NULL,
    EntryTime      DATETIME DEFAULT GETDATE(),
    CheckedInBy    VARCHAR(100),
    Notes          NVARCHAR(500),
    FOREIGN KEY (AppointmentID) REFERENCES Appointments(AppointmentID) ON DELETE CASCADE
);
