-- Optional demo data. Run once after schema.sql on a new database.
USE ZooManagementPortfolioTest;
GO

INSERT INTO Teams (ResponsibleSpecies) VALUES
    ('Lions'), ('Elephants'), ('Monkeys'), ('Penguins'), ('Reptiles'), ('Marine'), ('Bats');

INSERT INTO Staff (FirstName, LastName, ContactInfo, Role, TeamID) VALUES
    ('Staff 1',  'Demo',     'staff1@example.invalid',   'Caretaker',   1),
    ('Staff 2',  'Demo',   'staff2@example.invalid',   'Veterinarian', 1),
    ('Staff 3',  'Demo', 'staff3@example.invalid',   'Caretaker',   2),
    ('Staff 4', 'Demo',   'staff4@example.invalid',  'Caretaker',   3),
    ('Staff 5', 'Demo',  'staff5@example.invalid',  'Veterinarian', 4),
    ('Staff 6',   'Demo',   'staff6@example.invalid',    'Caretaker',   5),
    ('Staff 7',  'Demo',   'staff7@example.invalid',   'Veterinarian', 6);

INSERT INTO Enclosures (EnclosureCode, Capacity, SpeciesType, VisitStartTime, VisitEndTime, VisitDays) VALUES
    ('ENC-001', 5,  'Lions',    '09:00', '18:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday'),
    ('ENC-002', 3,  'Elephants','09:00', '17:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday'),
    ('ENC-003', 20, 'Monkeys',  '10:00', '18:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday'),
    ('ENC-004', 15, 'Penguins', '09:00', '16:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday'),
    ('ENC-005', 10, 'Reptiles', '10:00', '19:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday'),
    ('ENC-006', 50, 'Bats',     '10:00', '18:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday'),
    ('ENC-007', 30, 'Marine',   '09:00', '19:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday');

INSERT INTO Animals (Name, Category, Species, EnclosureCode, TeamID) VALUES
    ('Simba',    'Mammals',      'Lion',        'ENC-001', 1),
    ('Nala',     'Mammals',      'Lion',        'ENC-001', 1),
    ('Dumbo',    'Mammals',      'Elephant',    'ENC-002', 2),
    ('George',   'Mammals',      'Monkey',      'ENC-003', 3),
    ('Pingu',    'Birds',        'Penguin',     'ENC-004', 4),
    ('Batman',   'Mammals',      'Bat',         'ENC-006', 7),
    ('Rex',      'Reptiles',     'Crocodile',   'ENC-005', 5),
    ('Lizzy',    'Reptiles',     'Lizard',      'ENC-005', 5),
    ('Flipper',  'Marine Life',  'Dolphin',     'ENC-007', 6),
    ('Nemo',     'Marine Life',  'Fish',        'ENC-007', 6);

INSERT INTO MedicalRecords (AnimalID, StaffID, InterventionDate, Description) VALUES
    (1, 2, '2026-01-10 10:30:00', 'Routine checkup'),
    (3, 2, '2026-02-15 14:00:00', 'Vaccination'),
    (4, 5, '2026-03-20 09:15:00', 'Treated for minor cut'),
    (5, 5, '2026-04-05 11:45:00', 'Beak examination'),
    (2, 2, '2026-04-20 16:20:00', 'Pregnancy ultrasound');

INSERT INTO FeedingSchedules (AnimalID, FeedingTime, FoodType) VALUES
    (1, '08:00', 'Raw Meat'),
    (2, '08:00', 'Raw Meat'),
    (3, '09:30', 'Hay and Fruits'),
    (4, '12:00', 'Bananas'),
    (5, '10:00', 'Fish');

INSERT INTO Visitors (FirstName, LastName, ContactInfo) VALUES
    ('Visitor 1',   'Demo', 'visitors1@example.invalid'),
    ('Visitor 2',     'Demo', 'visitors2@example.invalid'),
    ('Visitor 3', 'Demo', 'visitors3@example.invalid'),
    ('Visitor 4',   'Demo', 'visitors4@example.invalid'),
    ('Visitor 5',     'Demo',  'visitors5@example.invalid');

INSERT INTO Visits (VisitorID, EnclosureCode, VisitDate, GroupSize) VALUES
    (1, 'ENC-001', '2026-04-24', 2),
    (2, 'ENC-002', '2026-04-24', 4),
    (3, 'ENC-003', '2026-04-23', 1),
    (4, 'ENC-004', '2026-04-23', 3),
    (5, 'ENC-005', '2026-04-22', 2);
