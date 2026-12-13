-- JobPls demo data. Run once on an empty, migrated local JobPlsDB.
-- All 31 accounts use JobPlsDemo@2026 (local testing only).
-- No actual payments, emails or resume files are created.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'JobPlsDB'
    THROW 50001, 'Select the local JobPlsDB database first.', 1;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 50002, 'Run Update-Database first.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory)
    THROW 50002, 'Run Update-Database first.', 1;

BEGIN TRY
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRANSACTION;
    IF EXISTS (SELECT 1 FROM dbo.[Users])
    OR EXISTS (SELECT 1 FROM dbo.[Industries])
    OR EXISTS (SELECT 1 FROM dbo.[Categories])
    OR EXISTS (SELECT 1 FROM dbo.[Tags])
    OR EXISTS (SELECT 1 FROM dbo.[Jobs])
    OR EXISTS (SELECT 1 FROM dbo.[Addresses])
    OR EXISTS (SELECT 1 FROM dbo.[BranchContacts])
    OR EXISTS (SELECT 1 FROM dbo.[Educations])
    OR EXISTS (SELECT 1 FROM dbo.[Employments])
    OR EXISTS (SELECT 1 FROM dbo.[SavedJobs])
    OR EXISTS (SELECT 1 FROM dbo.[Announcements])
    OR EXISTS (SELECT 1 FROM dbo.[AnnouncementRead])
    OR EXISTS (SELECT 1 FROM dbo.[SubscriptionPlans])
    OR EXISTS (SELECT 1 FROM dbo.[PaymentTransactions])
    OR EXISTS (SELECT 1 FROM dbo.[Subscriptions])
    OR EXISTS (SELECT 1 FROM dbo.[JobApplications])
    OR EXISTS (SELECT 1 FROM dbo.[ApplicationDocuments])
    OR EXISTS (SELECT 1 FROM dbo.[InterviewSlots])
    OR EXISTS (SELECT 1 FROM dbo.[Interviews])
    OR EXISTS (SELECT 1 FROM dbo.[JobTag])
    OR EXISTS (SELECT 1 FROM dbo.[JobSeekerTag])
        THROW 50003, 'Database is not empty. No demo data was inserted.', 1;

    DECLARE @now datetime2 = SYSDATETIME(), @utc datetime2 = SYSUTCDATETIME();
    DECLARE @hashes TABLE (Id nvarchar(20) PRIMARY KEY, PasswordHash nvarchar(200));
    -- PasswordHasher V3 hashes; each account has its own salt.
    INSERT @hashes (Id, PasswordHash) VALUES
    (N'A001', N'AQAAAAIAAYagAAAAEETdizD76DXvbGl1OE++eeL678p4+9+BqEe2pqmTnDEtI8s3Dl8m8LCL8MKuOB6xPg=='),
    (N'E001', N'AQAAAAIAAYagAAAAEJEFFsKE8LsCy5zrNxXE6crhfYqmVZi9+yTksiLYPovJrzJkF72uOpA9bqri+/0QeQ=='),
    (N'E002', N'AQAAAAIAAYagAAAAEPIkYfStZGO2HqVuORakVqfq6HAhBGX7BGKwxWzZh+OMp5kh5mfBpfTVNHETYlPAHg=='),
    (N'E003', N'AQAAAAIAAYagAAAAEF6gGhUOrai9eOLJck5k9hYiQC6noy5DDCgIcRDifkK9oYJneG/aePRwDHq1Flo86w=='),
    (N'E004', N'AQAAAAIAAYagAAAAEHd00KyUCyZWD6g6Jf7bvVR5zo9ExmUszzO+aIqS8WoMPpPtDz4g0wTL6f7Ae7dJvw=='),
    (N'E005', N'AQAAAAIAAYagAAAAEHIUSt+4/ZEQWIGZ1grIYsPAAm+bJe53TTpx0G4OKDO3+I5dsEBRQhXKd4lNr+B0tw=='),
    (N'E006', N'AQAAAAIAAYagAAAAEF5dipa/HkiSGBMRoQSpVqR7NXCj+Uf5z1ohC2o26H21CrwqgFCwxYkZXwD+nVWUNQ=='),
    (N'J001', N'AQAAAAIAAYagAAAAEHtM5KS33MDAmb+pFdeO38QFXH6FWNfpFSxu3kmWcrsl/S0UAWdc+1WpUnE9JM67aA=='),
    (N'J002', N'AQAAAAIAAYagAAAAEB2gdQcdm19CaMsHfs2WD0ceUSiIucxN+d2ta15HIzJMxJy482Zm24DGQzMqO3zM5g=='),
    (N'J003', N'AQAAAAIAAYagAAAAEBaVQTxydQ9Suj2nuNm67O7T+O8J5UFZXTuZEIUS0yCiwbeoaZKFNZLbqhtwy37oEw=='),
    (N'J004', N'AQAAAAIAAYagAAAAEAckMhuxg4IGBUT8F6ZJxoDyjo4AiSGI4lyn6VwiJjIkEYMTlqrZrOR7tniNfPrAWg=='),
    (N'J005', N'AQAAAAIAAYagAAAAEO/PfJXdqI/+AfgsXllhvEGmZ7qBcA+UKc/pYDzgO1wN8c5iwWfdPGNr5J+t8FV0uA=='),
    (N'J006', N'AQAAAAIAAYagAAAAEJsmUC6s1T45wZvX5itxZn+0Gw6GoBE/XW9bGrSI1Q45qxc/0GMV73QQyxmZ4a9fUw=='),
    (N'J007', N'AQAAAAIAAYagAAAAEN6JZJ4Vhmmpotr0lM7yJc3a0ifrX+PiBPlEbx28FIDp0xAuIOQ9n3J6a5bbRyqlag=='),
    (N'J008', N'AQAAAAIAAYagAAAAEGEKbmemKZ7WtC0/6R8WH/fG/AYvxyTtAiyH+IEv7qfMIAWVUfoDM460VjzoXb2XIw=='),
    (N'J009', N'AQAAAAIAAYagAAAAEFWn7wkvkK7xRCmytxUYpAUODZFVvz7RyGZ7EYsMSXinDOKMsQA7tIYL8mjhMgIMWQ=='),
    (N'J010', N'AQAAAAIAAYagAAAAEPBEDJ9grdf0U8QEMTzUDZFjjOaLoPH8YjHQRGYEC+NpavUaM0UOoORvwxjBjDctMg=='),
    (N'J011', N'AQAAAAIAAYagAAAAEM0Jf5W/ZYVkVsbHcOW9ZlNf3rk92tVvM0++2Sg/J39iGL5qtWN1LhvefsuFrgXfWA=='),
    (N'J012', N'AQAAAAIAAYagAAAAENd77ltlEHq9zTnSLSrm4xzrS33bnaB1/lgoLtjUk0vN6D5SP30fdFB010BiarBBIA=='),
    (N'J013', N'AQAAAAIAAYagAAAAEOgdGn7uVH/SQRLiYe350Ze+s+Fz+4Yb4zWoUBQCDLZG0RQU2T0fllkxGHdhBTQmRQ=='),
    (N'J014', N'AQAAAAIAAYagAAAAEHfp0cAXfHjVsx/420Qyu/O+W8W2fsZ5KPtbXE+0M+Q8+1ySBOpb1aNpiTxfOfwGRA=='),
    (N'J015', N'AQAAAAIAAYagAAAAEAAWTEJ67WvldWTYTsiDB6RJAfcqV/5grPkBKhb7wEEuAuTTDjuWQ+L6xa8qzZSt8A=='),
    (N'J016', N'AQAAAAIAAYagAAAAELDce20gmeCXtvLD+wWs5+GX60xPTKUM376DKKI49BquMtht2Yjoe7gyEipyYlN8OA=='),
    (N'J017', N'AQAAAAIAAYagAAAAEFWVYlG6WOt9e1O1jnb6u6yInACPRyfiA9v/On/nLYtYESJHVEBjZdmzsJVaAhiDyA=='),
    (N'J018', N'AQAAAAIAAYagAAAAEClvMbhLQNasef1+zN+UuEoeQk6ZFOMan/1GrST6J7eCNIX0slTGrGX7NVApjC79vA=='),
    (N'J019', N'AQAAAAIAAYagAAAAEC2yVkEmjWJX7aI0hCIrZUA0hdVoht/IvadaO8L8TXQ3XvD4ykwB+oMru3/Tgzo2QA=='),
    (N'J020', N'AQAAAAIAAYagAAAAEPUhJ3JKewguNPaJlTVwNAzXSWpXu5i0280U9jvLHmshX/nGKiJ1b6b195tmIdoS4Q=='),
    (N'J021', N'AQAAAAIAAYagAAAAEJh+q87omO3f0s1ByGU93nEPwLkY7w2GB/pMsw387LjEI45+e+HLXBPtG3Y4eeAi9A=='),
    (N'J022', N'AQAAAAIAAYagAAAAEGmV2uvUTGkOUfn1ApQ1MaQ/CuitkZCr+SqGX4DYIg738iweKRLBwbRWPqr6rokhcw=='),
    (N'J023', N'AQAAAAIAAYagAAAAEE8z8V3CxWoiJmitsBDYQz0OwOA3CN70mHXZWMUUT1Dxm2syr15ceDjeWEXcv5zvaw=='),
    (N'J024', N'AQAAAAIAAYagAAAAEGtxu17niXXHQinTe9zE9v0Ts77xGkDRxvY45qQ/ED3hPg7xQ0aR0BDi6Q73Z5yHOg==');

    -- Company details and Malaysian office locations.
    DECLARE @companies TABLE (N int PRIMARY KEY, Name nvarchar(100), Industry nvarchar(100), Description nvarchar(500), Street nvarchar(100), City nvarchar(100), Locality nvarchar(100), State nvarchar(100), Postal nvarchar(10), Lat float, Lng float);
    INSERT @companies (N, Name, Industry, Description, Street, City, Locality, State, Postal, Lat, Lng) VALUES
    (1, N'NusaByte Technologies Sdn. Bhd.', N'Information Technology', N'Software development, cloud services and IT support for Malaysian SMEs.', N'Jalan Bangsar', N'Kuala Lumpur', N'Bangsar', N'W.P. Kuala Lumpur', N'59100', 3.129, 101.678),
    (2, N'Meridian Ledger Sdn. Bhd.', N'Finance and Accounting', N'Accounting, payroll and financial advisory services for local businesses.', N'Jalan SS 21/37', N'Petaling Jaya', N'Damansara Utama', N'Selangor', N'47400', 3.136, 101.621),
    (3, N'SihatCare Services Sdn. Bhd.', N'Healthcare', N'Outpatient care, diagnostic support and healthcare administration.', N'Persiaran Kayangan', N'Shah Alam', N'Seksyen 7', N'Selangor', N'40000', 3.067, 101.489),
    (4, N'Ceria Learning Sdn. Bhd.', N'Education', N'Tuition, digital learning content and professional training programmes.', N'Persiaran Multimedia', N'Cyberjaya', N'Cyberjaya', N'Selangor', N'63000', 2.921, 101.655),
    (5, N'Southern Axis Engineering Sdn. Bhd.', N'Manufacturing', N'Industrial automation, precision components and equipment maintenance.', N'Jalan Skudai', N'Johor Bahru', N'Tampoi', N'Johor', N'81200', 1.505, 103.704),
    (6, N'Penara Retail Sdn. Bhd.', N'Retail and E-commerce', N'Online retail operations, customer service and digital marketing.', N'Jalan Magazine', N'George Town', N'George Town', N'Pulau Pinang', N'10300', 5.414, 100.331);

    INSERT dbo.Industries (Id, Name, Description) VALUES
    (N'IND01', N'Information Technology', N'Software, networking and digital services.'),
    (N'IND02', N'Finance and Accounting', N'Accounting, financial planning and business advisory.'),
    (N'IND03', N'Healthcare', N'Clinical services, diagnostics and patient support.'),
    (N'IND04', N'Education', N'Teaching, training and educational technology.'),
    (N'IND05', N'Manufacturing', N'Engineering, production and industrial operations.'),
    (N'IND06', N'Retail and E-commerce', N'Retail, online sales and customer experience.');

    INSERT dbo.Categories (Id, Name, IndustryId) VALUES
    (N'CAT01', N'Software Development', N'IND01'),
    (N'CAT02', N'Cybersecurity and IT Support', N'IND01'),
    (N'CAT03', N'Accounting', N'IND02'),
    (N'CAT04', N'Financial Analysis', N'IND02'),
    (N'CAT05', N'Healthcare Administration', N'IND03'),
    (N'CAT06', N'Laboratory Services', N'IND03'),
    (N'CAT07', N'Teaching', N'IND04'),
    (N'CAT08', N'Learning Design', N'IND04'),
    (N'CAT09', N'Mechanical Engineering', N'IND05'),
    (N'CAT10', N'Quality Assurance', N'IND05'),
    (N'CAT11', N'Digital Marketing', N'IND06'),
    (N'CAT12', N'Customer Service', N'IND06');

    INSERT dbo.Tags (Id, Name, Description) VALUES
    (N'T001', N'C#', N'C# programming'),
    (N'T002', N'ASP.NET Core', N'Web application development'),
    (N'T003', N'SQL Server', N'Relational databases'),
    (N'T004', N'Python', N'Scripting and analysis'),
    (N'T005', N'Cybersecurity', N'Security monitoring and assessment'),
    (N'T006', N'Networking', N'Network configuration and troubleshooting'),
    (N'T007', N'Accounting', N'Financial records and reporting'),
    (N'T008', N'Microsoft Excel', N'Spreadsheets and financial analysis'),
    (N'T009', N'Customer Service', N'Customer support and enquiries'),
    (N'T010', N'Data Analysis', N'Data interpretation and reporting'),
    (N'T011', N'Project Management', N'Planning and coordination'),
    (N'T012', N'Healthcare Administration', N'Patient and clinic administration'),
    (N'T013', N'Laboratory Testing', N'Sample handling and testing'),
    (N'T014', N'Communication', N'Written and verbal communication'),
    (N'T015', N'Git', N'Source control'),
    (N'T016', N'IT Support', N'Technical support and troubleshooting'),
    (N'T017', N'Quality Control', N'Inspection and quality procedures'),
    (N'T018', N'AutoCAD', N'Technical drafting'),
    (N'T019', N'Maintenance', N'Equipment maintenance'),
    (N'T020', N'Inventory Management', N'Stock and operations management'),
    (N'T021', N'Digital Marketing', N'Online campaigns and analytics'),
    (N'T022', N'Social Media', N'Content and community management'),
    (N'T023', N'Teaching', N'Lesson planning and instruction'),
    (N'T024', N'Content Design', N'Learning and digital content creation');

    -- Admin and company accounts.
    INSERT dbo.Users (Id,Username,Email,PasswordHash,CreatedAt,IsBlocked,EmailVerified,FailedOtpAttempts,FailedLoginAttempts,Discriminator)
    SELECT Id,'admin','admin@jobpls.invalid',PasswordHash,DATEADD(month,-8,@utc),0,1,0,0,'Admin'
    FROM @hashes WHERE Id='A001';

    INSERT dbo.Users (Id,Username,Email,PasswordHash,CreatedAt,IsBlocked,EmailVerified,FailedOtpAttempts,FailedLoginAttempts,Discriminator,CompanyName,Description,IndustryId,Website)
    SELECT h.Id, LEFT(c.Name, LEN(c.Name)-10), CONCAT('hr@',LOWER(h.Id),'.example.invalid'), h.PasswordHash,DATEADD(month,-c.N-3,@utc),CASE WHEN c.N=5 THEN 1 ELSE 0 END,1,0,0,'Company',c.Name,c.Description,CONCAT('IND',RIGHT(CONCAT('0',c.N),2)),CONCAT('https://',LOWER(h.Id),'.example.invalid')
    FROM @companies c JOIN @hashes h ON h.Id=CONCAT('E',RIGHT(CONCAT('00',c.N),3));

    INSERT dbo.Addresses (Id,Country,Address1,City,Locality,FirstLevelDivision,PostalCode,CompanyId)
    SELECT CONCAT('ADR-E',RIGHT(CONCAT('00',N),3)),'Malaysia',Street,City,Locality,State,Postal,CONCAT('E',RIGHT(CONCAT('00',N),3)) FROM @companies;
    INSERT dbo.BranchContacts (CompanyId,AddressId,Email,Phone)
    SELECT CompanyId,Id,CONCAT('hr@',LOWER(CompanyId),'.example.invalid'),'Not provided' FROM dbo.Addresses WHERE CompanyId IS NOT NULL;

    -- Job seekers, education and work experience.
    DECLARE @seekers TABLE (N int PRIMARY KEY, FirstName nvarchar(50), LastName nvarchar(50), Gender nvarchar(20), Area int, Institution nvarchar(150), Qualification nvarchar(50), Field nvarchar(100), Age int, Salary decimal(10,2), PreviousCompany nvarchar(100), Position nvarchar(100), Years int);
    INSERT @seekers (N, FirstName, LastName, Gender, Area, Institution, Qualification, Field, Age, Salary, PreviousCompany, Position, Years) VALUES
    (1, N'John', N'Cina', N'Male', 1, N'Universiti Malaya', N'Bachelor''s degree', N'Computer Science', 27, 4800, N'Kota Digital Solutions', N'Software Developer', 3),
    (2, N'Kurt', N'Ankle', N'Male', 1, N'Universiti Teknologi Malaysia', N'Bachelor''s degree', N'Computer Networks and Security', 29, 6200, N'Sentral Networks', N'Security Analyst', 5),
    (3, N'Randy', N'Ortin', N'Male', 2, N'Tunku Abdul Rahman University of Management and Technology', N'Bachelor''s degree', N'Accounting', 26, 4500, N'Awan Accounting Services', N'Accounts Assistant', 2),
    (4, N'Roman', N'Rains', N'Male', 2, N'Universiti Putra Malaysia', N'Bachelor''s degree', N'Finance', 28, 5700, N'Cendana Advisory', N'Finance Executive', 4),
    (5, N'Seth', N'Rollings', N'Male', 3, N'Universiti Kebangsaan Malaysia', N'Bachelor''s degree', N'Biomedical Science', 26, 3800, N'Seri Diagnostics', N'Laboratory Assistant', 2),
    (6, N'Becky', N'Lunch', N'Female', 3, N'Universiti Teknologi MARA', N'Diploma', N'Business Management', 24, 3000, N'Damai Clinic Services', N'Clinic Administrator', 2),
    (7, N'Brock', N'Lessnar', N'Male', 5, N'Universiti Tun Hussein Onn Malaysia', N'Bachelor''s degree', N'Mechanical Engineering', 30, 5400, N'Selatan Components', N'Maintenance Engineer', 6),
    (8, N'Drew', N'McTire', N'Male', 5, N'Politeknik Ibrahim Sultan', N'Diploma', N'Mechanical Engineering', 25, 3500, N'Tebrau Machinery', N'Technician', 3),
    (9, N'Cody', N'Roads', N'Male', 6, N'Universiti Sains Malaysia', N'Bachelor''s degree', N'Marketing', 27, 4200, N'Bayu Commerce', N'Marketing Executive', 3),
    (10, N'Charlotte', N'Flare', N'Female', 6, N'Universiti Sains Malaysia', N'Bachelor''s degree', N'Communication', 26, 3900, N'Mutiara Stores', N'Customer Experience Executive', 2),
    (11, N'Ray', N'Mystereo', N'Male', 1, N'Asia Pacific University', N'Bachelor''s degree', N'Software Engineering', 23, 3500, NULL, NULL, 0),
    (12, N'Finn', N'Baylor', N'Male', 4, N'Multimedia University', N'Bachelor''s degree', N'Multimedia Design', 25, 3600, N'Kanvas Studio', N'Content Designer', 2),
    (13, N'Kevin', N'Owins', N'Male', 6, N'Politeknik Seberang Perai', N'Diploma', N'Business Studies', 28, 3300, N'Utara Distribution', N'Sales Assistant', 4),
    (14, N'Sami', N'Zayne', N'Male', 1, N'Universiti Teknologi MARA', N'Bachelor''s degree', N'Information Systems', 26, 4200, N'Lembah IT Services', N'IT Support Executive', 2),
    (15, N'Bianca', N'Bellaire', N'Female', 4, N'Universiti Pendidikan Sultan Idris', N'Bachelor''s degree', N'Education', 25, 3500, N'Pelita Tuition Centre', N'Tutor', 2),
    (16, N'Rhea', N'Riplay', N'Female', 2, N'Sunway University', N'Bachelor''s degree', N'Finance', 24, 4000, NULL, NULL, 0),
    (17, N'Bayley', N'Bailie', N'Female', 3, N'Universiti Malaya', N'Bachelor''s degree', N'Biomedical Science', 24, 3500, NULL, NULL, 0),
    (18, N'Asuka', N'Asuki', N'Female', 6, N'Universiti Tunku Abdul Rahman', N'Bachelor''s degree', N'Digital Marketing', 25, 4000, N'Seaside Media', N'Content Executive', 2),
    (19, N'Ahmad', N'Hakim', N'Male', 1, N'Universiti Teknologi Malaysia', N'Bachelor''s degree', N'Cybersecurity', 23, 3500, NULL, NULL, 0),
    (20, N'Tan', N'Mei Ling', N'Female', 2, N'Universiti Malaya', N'Bachelor''s degree', N'Accounting', 27, 5000, N'Saujana Finance', N'Accounts Executive', 4),
    (21, N'Nur', N'Aisyah', N'Female', 4, N'Universiti Pendidikan Sultan Idris', N'Bachelor''s degree', N'Teaching English as a Second Language', 24, 3300, N'Bintang Learning Centre', N'English Tutor', 1),
    (22, N'Arjun', N'Kumar', N'Male', 5, N'Universiti Teknikal Malaysia Melaka', N'Bachelor''s degree', N'Mechatronics Engineering', 26, 4600, N'Jaya Automation', N'Automation Technician', 3),
    (23, N'Lim', N'Jia Wei', N'Male', 6, N'Universiti Sains Malaysia', N'Bachelor''s degree', N'Business Analytics', 24, 3800, NULL, NULL, 0),
    (24, N'Siti', N'Farhana', N'Female', 3, N'Universiti Teknologi MARA', N'Diploma', N'Medical Laboratory Technology', 25, 3200, N'Aman Diagnostic Centre', N'Lab Technician', 3);

    DECLARE @areas TABLE (N int PRIMARY KEY, Street nvarchar(100), City nvarchar(100), Locality nvarchar(100), State nvarchar(100), Postal nvarchar(10));
    INSERT @areas (N, Street, City, Locality, State, Postal) VALUES
    (1, N'Jalan Genting Klang', N'Kuala Lumpur', N'Setapak', N'W.P. Kuala Lumpur', N'53300'),
    (2, N'Jalan SS 2/24', N'Petaling Jaya', N'SS 2', N'Selangor', N'47300'),
    (3, N'Jalan Plumbum', N'Shah Alam', N'Seksyen 7', N'Selangor', N'40000'),
    (4, N'Persiaran Bestari', N'Cyberjaya', N'Cyberjaya', N'Selangor', N'63000'),
    (5, N'Jalan Sutera', N'Johor Bahru', N'Taman Sentosa', N'Johor', N'80150'),
    (6, N'Jalan Perak', N'George Town', N'George Town', N'Pulau Pinang', N'10150');

    INSERT dbo.Addresses (Id,Country,Address1,City,Locality,FirstLevelDivision,PostalCode)
    SELECT CONCAT('ADR-J',RIGHT(CONCAT('00',s.N),3)),'Malaysia',a.Street,a.City,a.Locality,a.State,a.Postal
    FROM @seekers s JOIN @areas a ON a.N=s.Area;

    INSERT dbo.Users (Id,Username,Email,PasswordHash,CreatedAt,IsBlocked,EmailVerified,FailedOtpAttempts,FailedLoginAttempts,Discriminator,FirstName,LastName,Gender,Location,PreferredSalary,DateOfBirth,AddressId)
    SELECT h.Id,CONCAT(s.FirstName,' ',s.LastName),CONCAT(LOWER(REPLACE(s.FirstName,' ','')),'.',LOWER(REPLACE(s.LastName,' ','')),'@jobpls.invalid'),h.PasswordHash,DATEADD(day,-70-s.N*3,@utc),0,1,0,0,'JobSeeker',s.FirstName,s.LastName,s.Gender,a.City,s.Salary,DATEADD(day,-s.N*11,DATEADD(year,-s.Age,CAST(@now AS date))),CONCAT('ADR-J',RIGHT(CONCAT('00',s.N),3))
    FROM @seekers s JOIN @areas a ON a.N=s.Area JOIN @hashes h ON h.Id=CONCAT('J',RIGHT(CONCAT('00',s.N),3));

    INSERT dbo.Educations (Id,Institution,Qualification,FieldOfStudy,StartDate,EndDate,JobSeekerId)
    SELECT CONCAT('EDU',RIGHT(CONCAT('00',N),3)),Institution,Qualification,Field,DATEADD(year,18-Age,@now),DATEADD(year,CASE WHEN Qualification='Diploma' THEN 21 ELSE 22 END-Age,@now),CONCAT('J',RIGHT(CONCAT('00',N),3)) FROM @seekers;
    INSERT dbo.Employments (Id,CompanyName,Position,Description,StartDate,EndDate,JobSeekerId)
    SELECT CONCAT('EMP',RIGHT(CONCAT('00',N),3)),PreviousCompany,Position,CONCAT('Worked as ',Position,' and handled daily departmental duties.'),DATEADD(year,-Years,DATEADD(day,-30,@now)),CASE WHEN N%3=0 THEN NULL ELSE DATEADD(day,-30,@now) END,CONCAT('J',RIGHT(CONCAT('00',N),3)) FROM @seekers WHERE Years>0;

    INSERT dbo.JobSeekerTag (JobSeekerId, TagId) VALUES
    (N'J001', N'T001'),
    (N'J001', N'T002'),
    (N'J001', N'T003'),
    (N'J001', N'T015'),
    (N'J002', N'T005'),
    (N'J002', N'T006'),
    (N'J002', N'T004'),
    (N'J002', N'T016'),
    (N'J003', N'T007'),
    (N'J003', N'T008'),
    (N'J003', N'T010'),
    (N'J004', N'T007'),
    (N'J004', N'T008'),
    (N'J004', N'T010'),
    (N'J004', N'T011'),
    (N'J005', N'T012'),
    (N'J005', N'T013'),
    (N'J005', N'T017'),
    (N'J006', N'T009'),
    (N'J006', N'T012'),
    (N'J006', N'T014'),
    (N'J007', N'T018'),
    (N'J007', N'T019'),
    (N'J007', N'T011'),
    (N'J008', N'T018'),
    (N'J008', N'T019'),
    (N'J008', N'T020'),
    (N'J009', N'T021'),
    (N'J009', N'T022'),
    (N'J009', N'T008'),
    (N'J010', N'T009'),
    (N'J010', N'T014'),
    (N'J010', N'T021'),
    (N'J011', N'T001'),
    (N'J011', N'T002'),
    (N'J011', N'T003'),
    (N'J011', N'T004'),
    (N'J012', N'T023'),
    (N'J012', N'T024'),
    (N'J012', N'T014'),
    (N'J013', N'T009'),
    (N'J013', N'T014'),
    (N'J013', N'T020'),
    (N'J014', N'T003'),
    (N'J014', N'T006'),
    (N'J014', N'T016'),
    (N'J015', N'T014'),
    (N'J015', N'T023'),
    (N'J015', N'T024'),
    (N'J016', N'T007'),
    (N'J016', N'T008'),
    (N'J016', N'T010'),
    (N'J017', N'T012'),
    (N'J017', N'T013'),
    (N'J017', N'T017'),
    (N'J018', N'T021'),
    (N'J018', N'T022'),
    (N'J018', N'T024'),
    (N'J019', N'T004'),
    (N'J019', N'T005'),
    (N'J019', N'T006'),
    (N'J020', N'T007'),
    (N'J020', N'T008'),
    (N'J020', N'T010'),
    (N'J021', N'T014'),
    (N'J021', N'T023'),
    (N'J021', N'T024'),
    (N'J022', N'T018'),
    (N'J022', N'T019'),
    (N'J022', N'T020'),
    (N'J023', N'T004'),
    (N'J023', N'T008'),
    (N'J023', N'T010'),
    (N'J023', N'T021'),
    (N'J024', N'T012'),
    (N'J024', N'T013'),
    (N'J024', N'T017');

    INSERT dbo.SubscriptionPlans (Id,Name,Price,DurationMonths,JobPostingLimit) VALUES ('Normal','Normal',99,1,3),('Premium','Premium',199,1,10);
    DECLARE @start datetime2=DATEADD(day,-10,@utc), @expired datetime2=DATEADD(month,-1,DATEADD(day,-3,@utc));
    DECLARE @terms TABLE (PaymentID uniqueidentifier, CompanyID nvarchar(20), PlanID nvarchar(7), StartAt datetime2, PaidAt datetime2);
    INSERT @terms VALUES
    (NEWID(),'E001','Normal',@start,@start),(NEWID(),'E002','Premium',@start,@start),
    (NEWID(),'E003','Normal',@expired,@expired),(NEWID(),'E005','Premium',@start,@start),
    (NEWID(),'E006','Premium',@start,@start),(NEWID(),'E006','Normal',DATEADD(month,1,@start),DATEADD(day,-1,@utc));
    INSERT dbo.PaymentTransactions (PaymentID,CompanyID,PlanID,Amount,Status,CreatedAtUtc,PaidAtUtc,FulfilledAtUtc)
    SELECT t.PaymentID,t.CompanyID,t.PlanID,p.Price,'Paid',DATEADD(minute,-2,t.PaidAt),t.PaidAt,t.PaidAt FROM @terms t JOIN dbo.SubscriptionPlans p ON p.Id=t.PlanID;
    INSERT dbo.Subscriptions (Id,PaymentID,StartAtUtc,EndAtUtc)
    SELECT CONVERT(nvarchar(36),NEWID()),PaymentID,StartAt,DATEADD(month,1,StartAt) FROM @terms;

    -- Vacancies with different publication states and relevant skills.
    DECLARE @jobs TABLE (N int PRIMARY KEY, CompanyNo int, CategoryNo int, Title nvarchar(150), Description nvarchar(1000), Requirements nvarchar(1000), SalaryMin decimal(10,2), SalaryMax decimal(10,2), Status nvarchar(20), JobType nvarchar(30), Views int, Vacancies int);
    INSERT @jobs (N, CompanyNo, CategoryNo, Title, Description, Requirements, SalaryMin, SalaryMax, Status, JobType, Views, Vacancies) VALUES
    (1, 1, 1, N'Junior ASP.NET Developer', N'Build and maintain internal web applications using ASP.NET Core MVC.', N'Degree or diploma in IT; knowledge of C#, SQL Server and Git.', 3500, 4800, N'Active', N'Full-time', 186, 2),
    (2, 1, 2, N'Cybersecurity Analyst', N'Monitor security alerts, investigate incidents and assist with vulnerability assessments.', N'Knowledge of networking, security fundamentals and incident reporting.', 4500, 6500, N'Active', N'Full-time', 241, 2),
    (3, 1, 2, N'IT Support Technician', N'Provide first-level support for office networks and user devices.', N'Diploma in IT and basic networking skills.', 2800, 3800, N'Expired', N'Full-time', 95, 1),
    (4, 1, 1, N'Software Development Intern', N'Assist the development team with testing, documentation and bug fixes.', N'Currently pursuing a computing diploma or degree.', 1000, 1500, N'Draft', N'Internship', 0, 2),
    (5, 2, 3, N'Accounts Executive', N'Prepare monthly accounts, reconcile bank statements and assist with year-end closing.', N'Accounting degree or diploma; proficiency in Excel.', 3500, 5000, N'Active', N'Full-time', 142, 2),
    (6, 2, 4, N'Financial Analyst', N'Prepare financial forecasts, analyse budgets and produce management reports.', N'Degree in finance or accounting; strong analytical skills.', 4500, 6500, N'Active', N'Full-time', 207, 1),
    (7, 2, 3, N'Payroll Assistant', N'Process payroll and maintain employee payment records.', N'Familiarity with payroll operations and Excel.', 2800, 3600, N'Closed', N'Full-time', 71, 1),
    (8, 2, 4, N'Finance Intern', N'Support budget reporting and financial data entry.', N'Currently studying finance or accounting.', 1000, 1300, N'Draft', N'Internship', 0, 1),
    (9, 3, 6, N'Medical Laboratory Technician', N'Prepare specimens, conduct routine laboratory tests and record results.', N'Diploma or degree in medical laboratory technology or related field.', 3000, 4200, N'Active', N'Full-time', 110, 2),
    (10, 3, 5, N'Clinic Administrative Assistant', N'Coordinate appointments, patient records and billing enquiries.', N'Administrative experience and good communication skills.', 2600, 3400, N'Active', N'Full-time', 86, 1),
    (11, 3, 6, N'Laboratory Quality Assistant', N'Maintain laboratory quality records and assist with compliance checks.', N'Relevant science qualification and attention to detail.', 3000, 4000, N'Closed', N'Contract', 63, 1),
    (12, 3, 5, N'Patient Services Coordinator', N'Assist patients with appointment scheduling and service enquiries.', N'Experience in customer service or healthcare administration.', 2800, 3800, N'Draft', N'Full-time', 0, 1),
    (13, 4, 7, N'English Language Tutor', N'Deliver English lessons and prepare progress reports for students.', N'Education qualification or relevant tutoring experience.', 2800, 4000, N'Draft', N'Full-time', 0, 2),
    (14, 4, 8, N'E-learning Content Designer', N'Design digital lessons, worksheets and interactive learning resources.', N'Experience with digital content creation and learning design.', 3200, 4500, N'Draft', N'Full-time', 0, 1),
    (15, 4, 7, N'Part-time Mathematics Tutor', N'Conduct small-group mathematics classes on weekends.', N'Strong mathematics knowledge and communication skills.', 1200, 2000, N'Draft', N'Part-time', 0, 2),
    (16, 4, 8, N'Learning Design Intern', N'Assist with lesson slides and online learning materials.', N'Currently studying education or multimedia.', 900, 1300, N'Draft', N'Internship', 0, 1),
    (17, 5, 9, N'Mechanical Engineer', N'Maintain production equipment and improve manufacturing processes.', N'Mechanical engineering degree and AutoCAD knowledge.', 4200, 6000, N'Active', N'Full-time', 135, 2),
    (18, 5, 10, N'Quality Control Inspector', N'Inspect manufactured components and document quality findings.', N'Diploma in engineering or manufacturing experience.', 2800, 4000, N'Active', N'Full-time', 79, 2),
    (19, 5, 9, N'Maintenance Technician', N'Carry out preventive maintenance on production machinery.', N'Technical diploma and troubleshooting experience.', 2800, 3800, N'Closed', N'Full-time', 52, 1),
    (20, 5, 10, N'Production Assistant', N'Assist with production records and stock checks.', N'Basic computer skills and attention to detail.', 2400, 3200, N'Draft', N'Contract', 0, 2),
    (21, 6, 11, N'Digital Marketing Executive', N'Manage online campaigns, monitor performance and prepare marketing reports.', N'Marketing qualification; experience with social media and analytics.', 3500, 5000, N'Active', N'Full-time', 268, 2),
    (22, 6, 12, N'Customer Service Executive', N'Handle online enquiries, order issues and customer feedback.', N'Good communication skills in English and Bahasa Malaysia.', 2800, 3800, N'Active', N'Full-time', 191, 3),
    (23, 6, 11, N'Social Media Content Creator', N'Create product content and coordinate social media posts.', N'Portfolio of digital content and copywriting skills.', 3000, 4200, N'Closed', N'Contract', 118, 1),
    (24, 6, 12, N'E-commerce Operations Assistant', N'Update product listings and coordinate inventory and orders.', N'Basic Excel skills and familiarity with online marketplaces.', 2600, 3600, N'Draft', N'Full-time', 0, 2);

    INSERT dbo.Jobs (Id,Title,Description,Requirements,SalaryMin,SalaryMax,Status,PostedDate,ExpiryDate,ViewCount,Vacancies,Location,JobType,Latitude,Longitude,CompanyId,CategoryId)
    SELECT CONCAT('JOB',RIGHT(CONCAT('00',j.N),3)),j.Title,j.Description,j.Requirements,j.SalaryMin,j.SalaryMax,j.Status,
    DATEADD(day,CASE WHEN j.Status='Expired' THEN -35 WHEN j.CompanyNo=3 THEN -24 WHEN j.Status='Draft' THEN -1 ELSE -9 END,@now),
    DATEADD(day,CASE WHEN j.Status='Expired' THEN -5 ELSE 15+j.N%7 END,@now),j.Views,j.Vacancies,c.City,j.JobType,
    CASE WHEN j.Status='Draft' THEN NULL ELSE c.Lat END,CASE WHEN j.Status='Draft' THEN NULL ELSE c.Lng END,
    CONCAT('E',RIGHT(CONCAT('00',c.N),3)),CONCAT('CAT',RIGHT(CONCAT('0',j.CategoryNo),2))
    FROM @jobs j JOIN @companies c ON c.N=j.CompanyNo;

    INSERT dbo.JobTag (JobId, TagId) VALUES
    (N'JOB001', N'T001'),
    (N'JOB001', N'T002'),
    (N'JOB001', N'T003'),
    (N'JOB001', N'T015'),
    (N'JOB002', N'T005'),
    (N'JOB002', N'T006'),
    (N'JOB002', N'T004'),
    (N'JOB003', N'T006'),
    (N'JOB003', N'T016'),
    (N'JOB003', N'T014'),
    (N'JOB004', N'T001'),
    (N'JOB004', N'T003'),
    (N'JOB004', N'T015'),
    (N'JOB005', N'T007'),
    (N'JOB005', N'T008'),
    (N'JOB006', N'T007'),
    (N'JOB006', N'T008'),
    (N'JOB006', N'T010'),
    (N'JOB007', N'T007'),
    (N'JOB007', N'T008'),
    (N'JOB007', N'T014'),
    (N'JOB008', N'T007'),
    (N'JOB008', N'T008'),
    (N'JOB009', N'T013'),
    (N'JOB009', N'T017'),
    (N'JOB010', N'T009'),
    (N'JOB010', N'T012'),
    (N'JOB010', N'T014'),
    (N'JOB011', N'T013'),
    (N'JOB011', N'T017'),
    (N'JOB012', N'T009'),
    (N'JOB012', N'T012'),
    (N'JOB013', N'T014'),
    (N'JOB013', N'T023'),
    (N'JOB014', N'T023'),
    (N'JOB014', N'T024'),
    (N'JOB015', N'T014'),
    (N'JOB015', N'T023'),
    (N'JOB016', N'T023'),
    (N'JOB016', N'T024'),
    (N'JOB017', N'T018'),
    (N'JOB017', N'T019'),
    (N'JOB017', N'T011'),
    (N'JOB018', N'T017'),
    (N'JOB018', N'T019'),
    (N'JOB019', N'T018'),
    (N'JOB019', N'T019'),
    (N'JOB020', N'T017'),
    (N'JOB020', N'T020'),
    (N'JOB021', N'T021'),
    (N'JOB021', N'T022'),
    (N'JOB021', N'T010'),
    (N'JOB022', N'T009'),
    (N'JOB022', N'T014'),
    (N'JOB022', N'T020'),
    (N'JOB023', N'T021'),
    (N'JOB023', N'T022'),
    (N'JOB023', N'T024'),
    (N'JOB024', N'T008'),
    (N'JOB024', N'T009'),
    (N'JOB024', N'T020');

    DECLARE @applications TABLE (N int PRIMARY KEY, SeekerNo int, JobNo int, Status nvarchar(20), Remarks nvarchar(500));
    INSERT @applications (N, SeekerNo, JobNo, Status, Remarks) VALUES
    (1, 1, 1, N'Hired', N'Strong C# and MVC experience.'),
    (2, 11, 1, N'Shortlisted', N'Good foundation in web development.'),
    (3, 14, 1, N'Pending', N''),
    (4, 2, 2, N'Shortlisted', N'Relevant security monitoring experience.'),
    (5, 19, 2, N'Pending', N''),
    (6, 11, 2, N'Rejected', N'Role requires security operations experience.'),
    (7, 3, 5, N'Shortlisted', N'Accounting background matches the vacancy.'),
    (8, 20, 5, N'Hired', N'Experienced in monthly closing.'),
    (9, 16, 5, N'Pending', N''),
    (10, 4, 6, N'Shortlisted', N'Financial reporting experience.'),
    (11, 16, 6, N'Pending', N''),
    (12, 23, 6, N'Rejected', N'Finance experience preferred.'),
    (13, 5, 9, N'Hired', N'Relevant laboratory experience.'),
    (14, 17, 9, N'Shortlisted', N'Suitable academic background.'),
    (15, 24, 9, N'Pending', N''),
    (16, 6, 10, N'Shortlisted', N'Clinic administration experience.'),
    (17, 10, 10, N'Rejected', N'Healthcare experience preferred.'),
    (18, 24, 10, N'Pending', N''),
    (19, 7, 17, N'Hired', N'Maintenance engineering experience.'),
    (20, 22, 17, N'Shortlisted', N'Relevant automation skills.'),
    (21, 8, 17, N'Pending', N''),
    (22, 8, 18, N'Shortlisted', N'Technical diploma and inspection experience.'),
    (23, 22, 18, N'Pending', N''),
    (24, 9, 21, N'Hired', N'Strong digital campaign experience.'),
    (25, 18, 21, N'Shortlisted', N'Content and marketing experience.'),
    (26, 23, 21, N'Pending', N''),
    (27, 13, 22, N'Shortlisted', N'Retail operations background.'),
    (28, 10, 22, N'Pending', N''),
    (29, 6, 22, N'Pending', N''),
    (30, 15, 22, N'Rejected', N'Customer service experience preferred.');

    INSERT dbo.JobApplications (Id,[Date],Status,YearsOfExperience,HighestEducation,ExpectedSalary,Remarks,UserId,JobId)
    SELECT CONCAT('APP',RIGHT(CONCAT('00',a.N),3)),DATEADD(day,CASE WHEN j.CompanyNo=3 THEN -18 WHEN j.CompanyNo=5 THEN -8 ELSE -7 END,@now),a.Status,s.Years,s.Qualification,s.Salary,a.Remarks,CONCAT('J',RIGHT(CONCAT('00',s.N),3)),CONCAT('JOB',RIGHT(CONCAT('00',a.JobNo),3))
    FROM @applications a JOIN @seekers s ON s.N=a.SeekerNo JOIN @jobs j ON j.N=a.JobNo;
    -- Upload PDFs in the website; SQL does not create private resume files.

    INSERT dbo.SavedJobs (UserId,JobId,SavedDate)
    SELECT v.UserId,v.JobId,DATEADD(day,-1,@now) FROM (VALUES
    (N'J001', N'JOB002'),
    (N'J002', N'JOB002'),
    (N'J003', N'JOB005'),
    (N'J004', N'JOB006'),
    (N'J005', N'JOB022'),
    (N'J006', N'JOB022'),
    (N'J007', N'JOB002'),
    (N'J008', N'JOB001'),
    (N'J009', N'JOB021'),
    (N'J010', N'JOB022'),
    (N'J011', N'JOB001'),
    (N'J012', N'JOB021'),
    (N'J013', N'JOB022'),
    (N'J014', N'JOB002'),
    (N'J015', N'JOB022'),
    (N'J016', N'JOB006'),
    (N'J017', N'JOB022'),
    (N'J018', N'JOB021'),
    (N'J019', N'JOB002'),
    (N'J020', N'JOB005'),
    (N'J021', N'JOB022'),
    (N'J022', N'JOB001'),
    (N'J023', N'JOB021'),
    (N'J024', N'JOB022')) v(UserId,JobId);

    DECLARE @bookings TABLE (CompanyNo int, SlotNo int, Status nvarchar(20), AppNo int, PRIMARY KEY(CompanyNo,SlotNo));
    INSERT @bookings (CompanyNo, SlotNo, Status, AppNo) VALUES
    (1, 1, N'Completed', 1),
    (1, 2, N'Scheduled', 2),
    (2, 1, N'Completed', 8),
    (2, 2, N'Scheduled', 10),
    (3, 1, N'Completed', 13),
    (3, 2, N'Scheduled', 14),
    (5, 1, N'Completed', 19),
    (6, 1, N'Completed', 24),
    (6, 2, N'Scheduled', 25);

    INSERT dbo.InterviewSlots (SlotId,CompanyId,StartDateTime,EndDateTime,InterviewType,Location,MeetingLink,Status)
    SELECT CONCAT('SL',RIGHT(CONCAT('0',c.N),2),j.N),CONCAT('E',RIGHT(CONCAT('00',c.N),3)),d.StartAt,DATEADD(minute,45,d.StartAt),CASE WHEN j.N=2 THEN 'Online' ELSE 'On-site' END,
    CASE WHEN j.N=2 THEN NULL ELSE CONCAT('Meeting Room 1, ',c.Street,', ',c.City) END,
    CASE WHEN j.N=2 THEN CONCAT('https://meeting.example.invalid/',c.N,'-',j.N) ELSE NULL END,
    CASE WHEN b.AppNo IS NOT NULL THEN 'Booked' ELSE 'Available' END
    FROM @companies c CROSS JOIN (VALUES (1),(2),(3)) j(N)
    LEFT JOIN @bookings b ON b.CompanyNo=c.N AND b.SlotNo=j.N
    CROSS APPLY (VALUES (DATEADD(hour,10,DATEADD(day,CASE WHEN b.Status='Completed' THEN -2 WHEN j.N=2 THEN 1 ELSE 3+j.N END,CONVERT(datetime2,CAST(@now AS date)))))) d(StartAt);
    INSERT dbo.Interviews (InterviewId,ApplicationId,SlotId,Status,BookedAt,ReminderSent)
    SELECT CONCAT('IV',RIGHT(CONCAT('0',CompanyNo),2),SlotNo),CONCAT('APP',RIGHT(CONCAT('00',AppNo),3)),CONCAT('SL',RIGHT(CONCAT('0',CompanyNo),2),SlotNo),Status,DATEADD(day,-4,@now),CASE WHEN Status='Completed' THEN 1 ELSE 0 END
    FROM @bookings;

    INSERT dbo.Announcements (Id,Title,Content,CreatedAt,IsDeleted) VALUES
    ('ANN001','Keep your profile up to date','Job seekers are encouraged to update their skills, work experience and resume before applying for vacancies.',DATEADD(day,-12,@now),0),
    ('ANN002','Interview preparation tips','Review the job description, confirm your interview arrangements and prepare relevant documents before meeting the hiring team.',DATEADD(day,-5,@now),0),
    ('ANN003','Subscription renewal reminder','Companies can review their current posting limit and upcoming subscription expiry from My Subscription.',DATEADD(day,-2,@now),0),
    ('ANN004','Scheduled maintenance completed','The scheduled maintenance has been completed. All recruitment services are available again.',DATEADD(day,-20,@now),1);
    INSERT dbo.AnnouncementRead (UserID,AnnouncementID,ReadAtUtc)
    SELECT Id,'ANN001',DATEADD(day,-1,@utc) FROM dbo.Users WHERE Discriminator='Company' OR Id IN ('J001','J002','J003');

    COMMIT TRANSACTION;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
    SELECT 'Demo data inserted successfully.' AS Result, (SELECT COUNT(*) FROM dbo.Users) AS Users, (SELECT COUNT(*) FROM dbo.Jobs) AS Jobs;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
    THROW;
END CATCH;
