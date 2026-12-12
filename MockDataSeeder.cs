// Add this file to your project. If DB/entities use a namespace, add its using directive below.
// Run MockDataSeeder.SeedAsync(db) after applying your EF Core migrations.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

public static class MockDataSeeder
{
    public static async Task SeedAsync(DB db)
    {
        // Safety guard: avoid adding the sample dataset more than once.
        if (await db.Users.AnyAsync())
        {
            Console.WriteLine("Mock data skipped: the Users table already contains records.");
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            // ------------------------------------------------------------
            // 1. Lookup data and addresses
            // ------------------------------------------------------------
            var technology = new Industry
            {
                Name = "Information Technology",
                Description = "Software development, IT services, cloud and cybersecurity."
            };
            var energy = new Industry
            {
                Name = "Renewable Energy",
                Description = "Solar energy, sustainable power and environmental technology."
            };
            var healthcare = new Industry
            {
                Name = "Healthcare",
                Description = "Healthcare services, medical technology and health data."
            };

            db.Industries.AddRange(technology, energy, healthcare);

            var tagNames = new[]
            {
                ("C#", "C# programming and application development."),
                ("ASP.NET Core", "ASP.NET Core web application development."),
                ("SQL", "Relational databases and SQL querying."),
                ("Python", "Python programming and data processing."),
                ("Data Analysis", "Data cleaning, reporting and analytics."),
                ("Cybersecurity", "Information security and security operations."),
                ("Digital Marketing", "Online campaigns, content and marketing analytics."),
                ("UI/UX", "User interface and user experience design."),
                ("Project Management", "Project coordination and delivery.")
            };
            var tags = tagNames.Select(t => new Tag
            {
                Name = t.Item1,
                Description = t.Item2
            }).ToList();
            db.Tags.AddRange(tags);

            // Five residential addresses and six company office/branch addresses.
            var addresses = new List<Address>
            {
                new() { Country = "Malaysia", Address1 = "No. 18, Jalan Anggerik 2", Address2 = "Seksyen 7", Address3 = "", Locality = "Shah Alam", FirstLevelDivision = "Selangor", PostalCode = "40000" },
                new() { Country = "Malaysia", Address1 = "22, Jalan SS 2/55", Address2 = "", Address3 = "", Locality = "Petaling Jaya", FirstLevelDivision = "Selangor", PostalCode = "47300" },
                new() { Country = "Malaysia", Address1 = "15, Jalan Impian 3", Address2 = "Taman Impian", Address3 = "", Locality = "Kajang", FirstLevelDivision = "Selangor", PostalCode = "43000" },
                new() { Country = "Malaysia", Address1 = "8, Jalan Tun Razak", Address2 = "Kampung Baru", Address3 = "", Locality = "Kuala Lumpur", FirstLevelDivision = "Wilayah Persekutuan Kuala Lumpur", PostalCode = "50300" },
                new() { Country = "Malaysia", Address1 = "31, Jalan SS 15/4", Address2 = "", Address3 = "", Locality = "Subang Jaya", FirstLevelDivision = "Selangor", PostalCode = "47500" },

                new() { Country = "Malaysia", Address1 = "Level 12, Tower B, Neo Damansara", Address2 = "Jalan PJU 8/1", Address3 = "Damansara Perdana", Locality = "Petaling Jaya", FirstLevelDivision = "Selangor", PostalCode = "47820" },
                new() { Country = "Malaysia", Address1 = "Suite 6-2, Menara Solaris", Address2 = "Jalan Solaris", Address3 = "Mont Kiara", Locality = "Kuala Lumpur", FirstLevelDivision = "Wilayah Persekutuan Kuala Lumpur", PostalCode = "50480" },
                new() { Country = "Malaysia", Address1 = "Level 9, Menara Suria", Address2 = "Persiaran Multimedia", Address3 = "Cyberjaya", Locality = "Cyberjaya", FirstLevelDivision = "Selangor", PostalCode = "63000" },
                new() { Country = "Malaysia", Address1 = "Lot 8, Jalan Teknologi 5", Address2 = "Kota Damansara", Address3 = "", Locality = "Petaling Jaya", FirstLevelDivision = "Selangor", PostalCode = "47810" },
                new() { Country = "Malaysia", Address1 = "No. 2, Jalan PJU 1A/7", Address2 = "Ara Damansara", Address3 = "", Locality = "Petaling Jaya", FirstLevelDivision = "Selangor", PostalCode = "47301" },
                new() { Country = "Malaysia", Address1 = "Level 5, Komtar", Address2 = "Jalan Penang", Address3 = "George Town", Locality = "George Town", FirstLevelDivision = "Pulau Pinang", PostalCode = "10000" }
            };
            db.Addresses.AddRange(addresses);
            await db.SaveChangesAsync();

            // Additional addresses to support a larger, geographically varied dataset.
            var seekerLocations = new[]
            {
                ("Shah Alam", "Selangor", "40100", "Taman Bukit Jelutong"),
                ("Petaling Jaya", "Selangor", "46200", "Taman Megah"),
                ("Subang Jaya", "Selangor", "47600", "USJ"),
                ("Kuala Lumpur", "Wilayah Persekutuan Kuala Lumpur", "55100", "Taman Maluri"),
                ("Cyberjaya", "Selangor", "63000", "Cyber jaya"),
                ("Puchong", "Selangor", "47100", "Bandar Puteri"),
                ("Klang", "Selangor", "41200", "Taman Berkeley"),
                ("Seremban", "Negeri Sembilan", "70300", "Taman Bukit Kepayang"),
                ("Johor Bahru", "Johor", "80200", "Taman Abad"),
                ("George Town", "Pulau Pinang", "10450", "Pulau Tikus")
            };
            var extraSeekerAddresses = Enumerable.Range(0, 25).Select(i =>
            {
                var loc = seekerLocations[i % seekerLocations.Length];
                return new Address
                {
                    Country = "Malaysia", Address1 = $"{12 + i}, Jalan Murni {1 + (i % 8)}",
                    Address2 = loc.Item4, Address3 = "", Locality = loc.Item1,
                    FirstLevelDivision = loc.Item2, PostalCode = loc.Item3
                };
            }).ToList();

            var officeLocations = new[]
            {
                ("Petaling Jaya", "Selangor", "47800", "Jalan Utara"),
                ("Kuala Lumpur", "Wilayah Persekutuan Kuala Lumpur", "50450", "Jalan Ampang"),
                ("Cyberjaya", "Selangor", "63000", "Persiaran APEC"),
                ("Shah Alam", "Selangor", "40150", "Jalan Tengku Ampuan Zabedah"),
                ("George Town", "Pulau Pinang", "10300", "Jalan Magazine"),
                ("Johor Bahru", "Johor", "80300", "Jalan Wong Ah Fook")
            };
            var extraCompanyAddresses = Enumerable.Range(0, 18).Select(i =>
            {
                var loc = officeLocations[i % officeLocations.Length];
                return new Address
                {
                    Country = "Malaysia", Address1 = $"Suite {2 + i}, {loc.Item4}",
                    Address2 = "Business District", Address3 = "", Locality = loc.Item1,
                    FirstLevelDivision = loc.Item2, PostalCode = loc.Item3
                };
            }).ToList();
            db.Addresses.AddRange(extraSeekerAddresses);
            db.Addresses.AddRange(extraCompanyAddresses);
            await db.SaveChangesAsync();

            // ------------------------------------------------------------
            // 2. Job seekers and companies (User inheritance / TPH)
            // ------------------------------------------------------------
            var jobSeekers = new List<JobSeeker>
            {
                new()
                {
                    Username = "aina.rahman", Email = "aina.rahman@example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "Aina Rahman", Phone = "+60-12-345-6701",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 11, 20),
                    ProfilePhoto = "/mock/profile/aina.jpg",
                    DateOfBirth = new DateOnly(1999, 4, 12), Gender = "Female",
                    Location = "Shah Alam, Selangor", PreferredSalary = 5500.00m,
                    Address = addresses[0], AddressId = addresses[0].Id,
                    Tag = new List<Tag> { FindTag(tags, "C#"), FindTag(tags, "ASP.NET Core"), FindTag(tags, "SQL") }
                },
                new()
                {
                    Username = "daniel.lim", Email = "daniel.lim@example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "Daniel Lim", Phone = "+60-16-234-6702",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 11, 22),
                    ProfilePhoto = "/mock/profile/daniel.jpg",
                    DateOfBirth = new DateOnly(1998, 8, 3), Gender = "Male",
                    Location = "Petaling Jaya, Selangor", PreferredSalary = 6000.00m,
                    Address = addresses[1], AddressId = addresses[1].Id,
                    Tag = new List<Tag> { FindTag(tags, "Python"), FindTag(tags, "Data Analysis"), FindTag(tags, "SQL") }
                },
                new()
                {
                    Username = "siti.aisyah", Email = "siti.aisyah@example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "Siti Nur Aisyah", Phone = "+60-13-456-6703",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 11, 25),
                    ProfilePhoto = "/mock/profile/siti.jpg",
                    DateOfBirth = new DateOnly(2001, 2, 17), Gender = "Female",
                    Location = "Kajang, Selangor", PreferredSalary = 3800.00m,
                    Address = addresses[2], AddressId = addresses[2].Id,
                    Tag = new List<Tag> { FindTag(tags, "Digital Marketing"), FindTag(tags, "Project Management") }
                },
                new()
                {
                    Username = "arjun.kumar", Email = "arjun.kumar@example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "Arjun Kumar", Phone = "+60-17-567-6704",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 11, 27),
                    ProfilePhoto = "/mock/profile/arjun.jpg",
                    DateOfBirth = new DateOnly(1997, 11, 9), Gender = "Male",
                    Location = "Kuala Lumpur", PreferredSalary = 7200.00m,
                    Address = addresses[3], AddressId = addresses[3].Id,
                    Tag = new List<Tag> { FindTag(tags, "Cybersecurity"), FindTag(tags, "SQL"), FindTag(tags, "Python") }
                },
                new()
                {
                    Username = "mei.chen", Email = "mei.chen@example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "Mei Chen", Phone = "+60-11-2345-6705",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 11, 29),
                    ProfilePhoto = "/mock/profile/mei.jpg",
                    DateOfBirth = new DateOnly(2000, 6, 25), Gender = "Female",
                    Location = "Subang Jaya, Selangor", PreferredSalary = 5000.00m,
                    Address = addresses[4], AddressId = addresses[4].Id,
                    Tag = new List<Tag> { FindTag(tags, "UI/UX"), FindTag(tags, "Project Management") }
                }
            };

            var additionalSeekerNames = new[]
            {
                "Amir Hakim", "Nurul Izzati", "Kevin Tan", "Priya Kumar", "Muhammad Faiz",
                "Chloe Wong", "Ravi Shankar", "Nadia Farhana", "Ethan Lee", "Suresh Menon",
                "Alicia Goh", "Haziq Ismail", "Jasmine Lim", "Daniela Fernandez", "Irfan Syafiq",
                "Rachel Ng", "Kumaravel Raj", "Farah Nabila", "Jason Teoh", "Sofia Abdullah",
                "Marcus Chan", "Anusha Devi", "Adam Firdaus", "Grace Yap", "Imran Rosli"
            };
            var seekerTagPairs = new[]
            {
                ("C#", "SQL"), ("Python", "Data Analysis"), ("Digital Marketing", "Project Management"),
                ("Cybersecurity", "SQL"), ("UI/UX", "Project Management"), ("ASP.NET Core", "C#"),
                ("Python", "SQL"), ("Cybersecurity", "Python"), ("UI/UX", "Digital Marketing")
            };
            for (var i = 0; i < additionalSeekerNames.Length; i++)
            {
                var fullName = additionalSeekerNames[i];
                var username = fullName.ToLowerInvariant().Replace(" ", ".");
                var tagPair = seekerTagPairs[i % seekerTagPairs.Length];
                var address = extraSeekerAddresses[i];
                jobSeekers.Add(new JobSeeker
                {
                    Username = username, Email = $"{username}@example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = fullName, Phone = $"+60-12-700-{1000 + i}",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 10, 1).AddDays(i),
                    ProfilePhoto = $"/mock/profile/{username}.jpg",
                    DateOfBirth = new DateOnly(1995 + (i % 8), 1 + (i % 12), 1 + (i % 27)),
                    Gender = i % 2 == 0 ? "Male" : "Female",
                    Location = $"{address.Locality}, {address.FirstLevelDivision}",
                    PreferredSalary = 3500m + (i % 9) * 450m,
                    Address = address, AddressId = address.Id,
                    Tag = new List<Tag> { FindTag(tags, tagPair.Item1), FindTag(tags, tagPair.Item2) }
                });
            }

            var companies = new List<Company>
            {
                new()
                {
                    Username = "nimbus.hr", Email = "careers@nimbus.example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "Nimbus Digital Sdn. Bhd.", Phone = "+60-3-8605-1100",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 10, 5),
                    ProfilePhoto = "/mock/company/nimbus.png",
                    Description = "A Malaysian software company building cloud platforms and business applications.",
                    Website = "https://nimbus.example.test", Industry = technology, IndustryId = technology.Id,
                    Address = new List<Address> { addresses[5], addresses[6] },
                    Tag = new List<Tag> { FindTag(tags, "C#"), FindTag(tags, "ASP.NET Core"), FindTag(tags, "Cybersecurity") }
                },
                new()
                {
                    Username = "greengrid.hr", Email = "jobs@greengrid.example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "GreenGrid Energy Sdn. Bhd.", Phone = "+60-3-8322-2200",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 10, 8),
                    ProfilePhoto = "/mock/company/greengrid.png",
                    Description = "A renewable-energy company delivering commercial solar and energy-efficiency projects.",
                    Website = "https://greengrid.example.test", Industry = energy, IndustryId = energy.Id,
                    Address = new List<Address> { addresses[7], addresses[10] },
                    Tag = new List<Tag> { FindTag(tags, "Project Management"), FindTag(tags, "Data Analysis") }
                },
                new()
                {
                    Username = "meridian.hr", Email = "talent@meridian.example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = "Meridian Healthcare Sdn. Bhd.", Phone = "+60-4-229-3300",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 10, 12),
                    ProfilePhoto = "/mock/company/meridian.png",
                    Description = "A healthcare provider investing in digital patient services and medical technology.",
                    Website = "https://meridian.example.test", Industry = healthcare, IndustryId = healthcare.Id,
                    Address = new List<Address> { addresses[8], addresses[9] },
                    Tag = new List<Tag> { FindTag(tags, "Data Analysis"), FindTag(tags, "Digital Marketing") }
                }
            };

            var additionalCompanyData = new[]
            {
                ("Apex Analytics Sdn. Bhd.", "Apex Analytics", technology),
                ("ByteBridge Technologies Sdn. Bhd.", "ByteBridge", technology),
                ("SolarNest Solutions Sdn. Bhd.", "SolarNest", energy),
                ("CarePulse Digital Sdn. Bhd.", "CarePulse", healthcare),
                ("CloudHarbor Systems Sdn. Bhd.", "CloudHarbor", technology),
                ("SecureWave Consulting Sdn. Bhd.", "SecureWave", technology),
                ("BrightPath Marketing Sdn. Bhd.", "BrightPath", healthcare),
                ("Nova Robotics Sdn. Bhd.", "Nova Robotics", technology),
                ("GreenLeaf Engineering Sdn. Bhd.", "GreenLeaf", energy)
            };
            for (var i = 0; i < additionalCompanyData.Length; i++)
            {
                var data = additionalCompanyData[i];
                var companyNameSlug = data.Item2.ToLowerInvariant().Replace(" ", "");
                var officeAddresses = extraCompanyAddresses.Skip(i * 2).Take(2).ToList();
                companies.Add(new Company
                {
                    Username = $"{companyNameSlug}.hr", Email = $"careers@{companyNameSlug}.example.test",
                    PasswordHash = "MOCK_HASH_REPLACE_BEFORE_AUTHENTICATION",
                    DisplayName = data.Item1, Phone = $"+60-3-8100-{3000 + i}",
                    AccountStatus = "Active", CreatedAt = new DateTime(2026, 9, 10).AddDays(i * 3),
                    ProfilePhoto = $"/mock/company/{companyNameSlug}.png",
                    Description = $"{data.Item1} provides specialist services and digital solutions in its industry.",
                    Website = $"https://{companyNameSlug}.example.test",
                    Industry = data.Item3, IndustryId = data.Item3.Id,
                    Address = officeAddresses,
                    Tag = new List<Tag> { tags[i % tags.Count], tags[(i + 2) % tags.Count] }
                });
            }

            db.JobSeekers.AddRange(jobSeekers);
            db.Companies.AddRange(companies);
            await db.SaveChangesAsync();

            // BranchContact.Address is the primary key in the supplied design.
            // It is intentionally left unset so EF/database identity generation can assign it.
            db.BranchContacts.AddRange(
                new BranchContact { CompanyId = companies[0].Id, Name = "Farah Ismail", Email = "farah.ismail@nimbus.example.test", Phone = "+60-12-800-1101" },
                new BranchContact { CompanyId = companies[0].Id, Name = "Jason Wong", Email = "jason.wong@nimbus.example.test", Phone = "+60-12-800-1102" },
                new BranchContact { CompanyId = companies[1].Id, Name = "Hafiz Zulkifli", Email = "hafiz.zulkifli@greengrid.example.test", Phone = "+60-12-800-2201" },
                new BranchContact { CompanyId = companies[2].Id, Name = "Priya Nair", Email = "priya.nair@meridian.example.test", Phone = "+60-12-800-3301" }
            );
            db.BranchContacts.AddRange(companies.Skip(3).Select((company, i) => new BranchContact
            {
                CompanyId = company.Id, Name = $"Recruitment Contact {i + 1}",
                Email = $"recruitment{(i + 1)}@{company.Username.Replace(".hr", ".example.test")}",
                Phone = $"+60-12-810-{4000 + i}"
            }));

            // ------------------------------------------------------------
            // 3. Education and employment histories
            // ------------------------------------------------------------
            db.Educations.AddRange(
                new Education { JobSeekerId = jobSeekers[0].Id, Institution = "Universiti Teknologi MARA", Qualification = "Bachelor of Information Technology", FieldOfStudy = "Software Engineering", StartDate = new DateTime(2018, 9, 1), EndDate = new DateTime(2022, 8, 31) },
                new Education { JobSeekerId = jobSeekers[1].Id, Institution = "Universiti Malaya", Qualification = "Bachelor of Computer Science", FieldOfStudy = "Data Science", StartDate = new DateTime(2017, 9, 1), EndDate = new DateTime(2021, 7, 31) },
                new Education { JobSeekerId = jobSeekers[2].Id, Institution = "Universiti Kebangsaan Malaysia", Qualification = "Bachelor of Business Administration", FieldOfStudy = "Marketing", StartDate = new DateTime(2019, 9, 1), EndDate = new DateTime(2023, 7, 31) },
                new Education { JobSeekerId = jobSeekers[3].Id, Institution = "Asia Pacific University", Qualification = "Bachelor of Information Technology", FieldOfStudy = "Information Security", StartDate = new DateTime(2016, 9, 1), EndDate = new DateTime(2020, 6, 30) },
                new Education { JobSeekerId = jobSeekers[4].Id, Institution = "Taylor's University", Qualification = "Bachelor of Design", FieldOfStudy = "User Experience Design", StartDate = new DateTime(2018, 9, 1), EndDate = new DateTime(2022, 6, 30) }
            );

            db.Employments.AddRange(
                new Employment { JobSeekerId = jobSeekers[0].Id, CompanyName = "ByteWorks Solutions", Position = "Junior Software Developer", Description = "Maintained internal web applications and built REST API features.", StartDate = new DateTime(2022, 9, 1), EndDate = new DateTime(2025, 2, 28) },
                new Employment { JobSeekerId = jobSeekers[1].Id, CompanyName = "Insight Metrics Sdn. Bhd.", Position = "Data Analyst", Description = "Prepared SQL reports and automated data-cleaning tasks.", StartDate = new DateTime(2021, 8, 1), EndDate = new DateTime(2026, 1, 31) },
                new Employment { JobSeekerId = jobSeekers[2].Id, CompanyName = "MarketLane Media", Position = "Marketing Assistant", Description = "Supported social-media campaigns and monthly performance reporting.", StartDate = new DateTime(2023, 8, 1), EndDate = new DateTime(2025, 12, 31) },
                new Employment { JobSeekerId = jobSeekers[3].Id, CompanyName = "SecurePath Services", Position = "IT Security Executive", Description = "Reviewed security alerts, access logs and vulnerability reports.", StartDate = new DateTime(2020, 8, 1), EndDate = new DateTime(2026, 3, 31) },
                new Employment { JobSeekerId = jobSeekers[4].Id, CompanyName = "PixelCraft Studio", Position = "UI Designer", Description = "Created wireframes, prototypes and design-system components.", StartDate = new DateTime(2022, 7, 1), EndDate = new DateTime(2026, 5, 31) }
            );
            db.Educations.AddRange(jobSeekers.Skip(5).Select((seeker, i) => new Education
            {
                JobSeekerId = seeker.Id, Institution = new[] { "Universiti Malaya", "Universiti Teknologi MARA", "Asia Pacific University", "Taylor's University", "Universiti Kebangsaan Malaysia" }[i % 5],
                Qualification = "Bachelor's Degree", FieldOfStudy = new[] { "Computer Science", "Information Technology", "Business Analytics", "Digital Marketing", "Software Engineering" }[i % 5],
                StartDate = new DateTime(2018 + (i % 4), 9, 1), EndDate = new DateTime(2022 + (i % 4), 7, 31)
            }));
            db.Employments.AddRange(jobSeekers.Skip(5).Select((seeker, i) => new Employment
            {
                JobSeekerId = seeker.Id, CompanyName = $"{new[] { "TechNova", "DataSphere", "PixelWorks", "SecurePath", "BrightLabs" }[i % 5]} Solutions Sdn. Bhd.",
                Position = new[] { "Software Developer", "Data Analyst", "IT Executive", "Marketing Associate", "UI Designer" }[i % 5],
                Description = "Contributed to team projects, operational delivery and continuous process improvement.",
                StartDate = new DateTime(2022 + (i % 3), 1, 1), EndDate = new DateTime(2025 + (i % 2), 6, 30)
            }));

            // ------------------------------------------------------------
            // 4. Job postings
            // ------------------------------------------------------------
            var jobs = new List<Job>
            {
                new() { Title = "Software Engineer", Description = "Develop and maintain scalable web applications and backend services.", Requirements = "C#, ASP.NET Core, REST APIs and SQL Server experience.", SalaryMin = 6500m, SalaryMax = 9000m, Status = "Active", PostedDate = new DateTime(2026, 12, 1), ExpiryDate = new DateTime(2027, 1, 31), ViewCount = 148, Vacancies = 2, Location = "Petaling Jaya, Selangor", Latitude = 3.1357, Longitude = 101.6880, Company = companies[0], CompanyId = companies[0].Id, Tags = new List<Tag> { FindTag(tags, "C#"), FindTag(tags, "ASP.NET Core"), FindTag(tags, "SQL") } },
                new() { Title = "Junior Data Analyst", Description = "Prepare dashboards and analyse operational data for business teams.", Requirements = "Python, SQL, Excel and basic data-visualisation skills.", SalaryMin = 4000m, SalaryMax = 5500m, Status = "Active", PostedDate = new DateTime(2026, 12, 3), ExpiryDate = new DateTime(2027, 1, 20), ViewCount = 96, Vacancies = 1, Location = "Kuala Lumpur", Latitude = 3.1390, Longitude = 101.6869, Company = companies[0], CompanyId = companies[0].Id, Tags = new List<Tag> { FindTag(tags, "Python"), FindTag(tags, "Data Analysis"), FindTag(tags, "SQL") } },
                new() { Title = "Cybersecurity Analyst", Description = "Monitor security events, investigate alerts and support vulnerability management.", Requirements = "Security monitoring, networking fundamentals and incident-response knowledge.", SalaryMin = 6000m, SalaryMax = 8500m, Status = "Active", PostedDate = new DateTime(2026, 11, 28), ExpiryDate = new DateTime(2027, 1, 15), ViewCount = 121, Vacancies = 2, Location = "Cyberjaya, Selangor", Latitude = 2.9213, Longitude = 101.6559, Company = companies[0], CompanyId = companies[0].Id, Tags = new List<Tag> { FindTag(tags, "Cybersecurity"), FindTag(tags, "SQL") } },
                new() { Title = "Renewable Energy Engineer", Description = "Support the design and delivery of commercial solar-energy installations.", Requirements = "Electrical engineering knowledge, project coordination and data analysis.", SalaryMin = 5000m, SalaryMax = 7500m, Status = "Active", PostedDate = new DateTime(2026, 12, 2), ExpiryDate = new DateTime(2027, 2, 5), ViewCount = 74, Vacancies = 2, Location = "Cyberjaya, Selangor", Latitude = 2.9213, Longitude = 101.6559, Company = companies[1], CompanyId = companies[1].Id, Tags = new List<Tag> { FindTag(tags, "Project Management"), FindTag(tags, "Data Analysis") } },
                new() { Title = "Project Coordinator", Description = "Coordinate project schedules, documentation and stakeholder updates.", Requirements = "Communication, scheduling and project-management skills.", SalaryMin = 4000m, SalaryMax = 6000m, Status = "Active", PostedDate = new DateTime(2026, 11, 25), ExpiryDate = new DateTime(2027, 1, 10), ViewCount = 63, Vacancies = 1, Location = "George Town, Penang", Latitude = 5.4141, Longitude = 100.3288, Company = companies[1], CompanyId = companies[1].Id, Tags = new List<Tag> { FindTag(tags, "Project Management") } },
                new() { Title = "Digital Marketing Executive", Description = "Plan digital campaigns and evaluate engagement and conversion results.", Requirements = "Social-media marketing, content writing and campaign analytics.", SalaryMin = 3500m, SalaryMax = 4800m, Status = "Active", PostedDate = new DateTime(2026, 12, 4), ExpiryDate = new DateTime(2027, 1, 25), ViewCount = 88, Vacancies = 1, Location = "Petaling Jaya, Selangor", Latitude = 3.1073, Longitude = 101.6067, Company = companies[2], CompanyId = companies[2].Id, Tags = new List<Tag> { FindTag(tags, "Digital Marketing"), FindTag(tags, "Data Analysis") } },
                new() { Title = "Healthcare Data Coordinator", Description = "Maintain accurate digital records and prepare operational data reports.", Requirements = "Data quality, Excel, SQL fundamentals and attention to detail.", SalaryMin = 4200m, SalaryMax = 5800m, Status = "Active", PostedDate = new DateTime(2026, 11, 30), ExpiryDate = new DateTime(2027, 1, 18), ViewCount = 57, Vacancies = 1, Location = "Kuala Lumpur", Latitude = 3.1466, Longitude = 101.6958, Company = companies[2], CompanyId = companies[2].Id, Tags = new List<Tag> { FindTag(tags, "Data Analysis"), FindTag(tags, "SQL") } },
                new() { Title = "Product Designer (UI/UX)", Description = "Design accessible user experiences for web and mobile products.", Requirements = "Wireframing, prototyping, usability testing and design systems.", SalaryMin = 5000m, SalaryMax = 7000m, Status = "Active", PostedDate = new DateTime(2026, 12, 5), ExpiryDate = new DateTime(2027, 2, 1), ViewCount = 102, Vacancies = 1, Location = "Kuala Lumpur", Latitude = 3.1500, Longitude = 101.7130, Company = companies[0], CompanyId = companies[0].Id, Tags = new List<Tag> { FindTag(tags, "UI/UX"), FindTag(tags, "Project Management") } }
            };

            var additionalJobTitles = new[]
            {
                "Backend Developer", "Frontend Developer", "Full Stack Developer", "Mobile Application Developer",
                "Cloud Engineer", "DevOps Engineer", "QA Automation Engineer", "Software Support Engineer",
                "Data Scientist", "Business Intelligence Analyst", "Database Administrator", "Machine Learning Engineer",
                "IT Auditor", "Information Security Officer", "SOC Analyst", "Network Security Engineer",
                "Solar Project Engineer", "Electrical Design Engineer", "Sustainability Analyst", "Energy Operations Executive",
                "Project Management Executive", "Business Analyst", "Product Owner", "Operations Coordinator",
                "SEO Specialist", "Content Marketing Executive", "Social Media Manager", "Marketing Data Analyst",
                "UX Researcher", "UI Designer", "Graphic Designer", "Product Design Executive",
                "Clinical Systems Analyst", "Healthcare IT Support Executive", "Medical Records Officer", "Health Data Analyst",
                "Technical Writer", "IT Helpdesk Specialist", "System Administrator", "Solutions Architect",
                "Account Executive", "Customer Success Specialist", "HR Operations Executive", "Talent Acquisition Specialist",
                "Procurement Executive", "Finance Systems Analyst", "Robotics Engineer", "Embedded Systems Developer",
                "Quality Assurance Analyst", "Technical Project Manager", "Application Security Engineer", "Reporting Analyst"
            };
            var jobLocations = new[]
            {
                ("Petaling Jaya, Selangor", 3.1073, 101.6067), ("Kuala Lumpur", 3.1390, 101.6869),
                ("Cyberjaya, Selangor", 2.9213, 101.6559), ("Shah Alam, Selangor", 3.0733, 101.5185),
                ("George Town, Penang", 5.4141, 100.3288), ("Johor Bahru, Johor", 1.4927, 103.7414),
                ("Subang Jaya, Selangor", 3.0436, 101.5800), ("Puchong, Selangor", 3.0200, 101.6167)
            };
            var additionalJobs = new List<Job>();
            for (var i = 0; i < additionalJobTitles.Length; i++)
            {
                var category = i % 6;
                var company = companies[(i * 5 + 3) % companies.Count];
                var place = jobLocations[i % jobLocations.Length];
                var description = category switch
                {
                    0 => "Develop, test and maintain reliable software services, APIs and customer-facing applications.",
                    1 => "Prepare datasets, analyse business performance and deliver actionable dashboards and reports.",
                    2 => "Strengthen organisational security through monitoring, assessment and incident-prevention activities.",
                    3 => "Support sustainable infrastructure projects, technical planning and operational performance.",
                    4 => "Coordinate stakeholders, workflows and delivery milestones across business initiatives.",
                    _ => "Create clear, accessible digital experiences and improve product usability through research and design."
                };
                var requirements = category switch
                {
                    0 => "C#, ASP.NET Core, JavaScript, REST APIs, Git and SQL Server fundamentals.",
                    1 => "Python, SQL, Excel, data visualisation and analytical problem-solving skills.",
                    2 => "Networking, security monitoring, vulnerability management and incident-response fundamentals.",
                    3 => "Engineering principles, project coordination, reporting and sustainability awareness.",
                    4 => "Communication, documentation, stakeholder management and project-planning skills.",
                    _ => "UI/UX principles, wireframing, prototyping, usability testing and design tools."
                };
                var requiredTags = category switch
                {
                    0 => new List<Tag> { FindTag(tags, "C#"), FindTag(tags, "ASP.NET Core"), FindTag(tags, "SQL") },
                    1 => new List<Tag> { FindTag(tags, "Python"), FindTag(tags, "Data Analysis"), FindTag(tags, "SQL") },
                    2 => new List<Tag> { FindTag(tags, "Cybersecurity"), FindTag(tags, "SQL") },
                    3 => new List<Tag> { FindTag(tags, "Project Management"), FindTag(tags, "Data Analysis") },
                    4 => new List<Tag> { FindTag(tags, "Project Management"), FindTag(tags, "Digital Marketing") },
                    _ => new List<Tag> { FindTag(tags, "UI/UX"), FindTag(tags, "Project Management") }
                };
                var salaryMin = category switch
                {
                    0 => 4800m + (i % 5) * 450m,
                    1 => 4300m + (i % 5) * 400m,
                    2 => 5200m + (i % 5) * 500m,
                    3 => 4200m + (i % 5) * 400m,
                    4 => 3800m + (i % 5) * 350m,
                    _ => 4000m + (i % 5) * 400m
                };
                var posted = new DateTime(2026, 10, 1).AddDays(i % 68);
                additionalJobs.Add(new Job
                {
                    Title = additionalJobTitles[i], Description = description, Requirements = requirements,
                    SalaryMin = salaryMin, SalaryMax = salaryMin + 2200m,
                    Status = i % 13 == 0 ? "Closed" : "Active", PostedDate = posted,
                    ExpiryDate = posted.AddDays(45), ViewCount = 35 + (i * 29) % 500,
                    Vacancies = 1 + (i % 4), Location = place.Item1,
                    Latitude = place.Item2, Longitude = place.Item3,
                    Company = company, CompanyId = company.Id, Tags = requiredTags
                });
            }
            jobs.AddRange(additionalJobs);
            db.Jobs.AddRange(jobs);
            await db.SaveChangesAsync();

            // ------------------------------------------------------------
            // 5. Saved jobs and recently viewed jobs
            // ------------------------------------------------------------
            db.SavedJobs.AddRange(
                new SavedJob { UserId = jobSeekers[0].Id, JobId = jobs[0].Id, SavedDate = new DateTime(2026, 12, 6) },
                new SavedJob { UserId = jobSeekers[0].Id, JobId = jobs[2].Id, SavedDate = new DateTime(2026, 12, 7) },
                new SavedJob { UserId = jobSeekers[1].Id, JobId = jobs[1].Id, SavedDate = new DateTime(2026, 12, 7) },
                new SavedJob { UserId = jobSeekers[2].Id, JobId = jobs[5].Id, SavedDate = new DateTime(2026, 12, 8) },
                new SavedJob { UserId = jobSeekers[3].Id, JobId = jobs[2].Id, SavedDate = new DateTime(2026, 12, 8) },
                new SavedJob { UserId = jobSeekers[4].Id, JobId = jobs[7].Id, SavedDate = new DateTime(2026, 12, 9) }
            );
            var additionalSavedJobs = new List<SavedJob>();
            for (var seekerIndex = 0; seekerIndex < jobSeekers.Count; seekerIndex++)
            {
                for (var j = 0; j < 5; j++)
                {
                    var jobIndex = (seekerIndex * 7 + 3 + j * 11) % jobs.Count;
                    additionalSavedJobs.Add(new SavedJob
                    {
                        UserId = jobSeekers[seekerIndex].Id, JobId = jobs[jobIndex].Id,
                        SavedDate = new DateTime(2026, 11, 20).AddDays((seekerIndex * 5 + j) % 20)
                    });
                }
            }
            db.SavedJobs.AddRange(additionalSavedJobs);

            db.RecentlyViewedJobs.AddRange(
                new RecentlyViewedJob { UserId = jobSeekers[0].Id, JobId = jobs[0].Id, ViewedDateTime = new DateTime(2026, 12, 9, 10, 15, 0) },
                new RecentlyViewedJob { UserId = jobSeekers[0].Id, JobId = jobs[1].Id, ViewedDateTime = new DateTime(2026, 12, 9, 10, 22, 0) },
                new RecentlyViewedJob { UserId = jobSeekers[1].Id, JobId = jobs[1].Id, ViewedDateTime = new DateTime(2026, 12, 9, 11, 5, 0) },
                new RecentlyViewedJob { UserId = jobSeekers[1].Id, JobId = jobs[3].Id, ViewedDateTime = new DateTime(2026, 12, 9, 11, 40, 0) },
                new RecentlyViewedJob { UserId = jobSeekers[2].Id, JobId = jobs[5].Id, ViewedDateTime = new DateTime(2026, 12, 9, 13, 10, 0) },
                new RecentlyViewedJob { UserId = jobSeekers[3].Id, JobId = jobs[2].Id, ViewedDateTime = new DateTime(2026, 12, 9, 14, 30, 0) },
                new RecentlyViewedJob { UserId = jobSeekers[4].Id, JobId = jobs[7].Id, ViewedDateTime = new DateTime(2026, 12, 9, 15, 0, 0) }
            );
            var additionalRecentlyViewed = new List<RecentlyViewedJob>();
            for (var seekerIndex = 0; seekerIndex < jobSeekers.Count; seekerIndex++)
            {
                for (var j = 0; j < 10; j++)
                {
                    var jobIndex = (seekerIndex * 13 + 3 + j * 7) % jobs.Count;
                    additionalRecentlyViewed.Add(new RecentlyViewedJob
                    {
                        UserId = jobSeekers[seekerIndex].Id, JobId = jobs[jobIndex].Id,
                        ViewedDateTime = new DateTime(2026, 12, 1, 8, 0, 0).AddMinutes(seekerIndex * 37 + j * 19)
                    });
                }
            }
            db.RecentlyViewedJobs.AddRange(additionalRecentlyViewed);

            // ------------------------------------------------------------
            // 6. Subscription plans, subscriptions and payments
            // ------------------------------------------------------------
            var basicPlan = new SubscriptionPlan
            {
                Name = "Starter", Price = 99.00m, Duration = 30, JobPostingLimit = 3,
                IsPremium = false, Description = "Starter plan with up to three active job postings.", Status = "Active"
            };
            var growthPlan = new SubscriptionPlan
            {
                Name = "Growth", Price = 249.00m, Duration = 30, JobPostingLimit = 10,
                IsPremium = true, Description = "Growth plan with enhanced posting capacity.", Status = "Active"
            };
            var enterprisePlan = new SubscriptionPlan
            {
                Name = "Enterprise", Price = 799.00m, Duration = 90, JobPostingLimit = 50,
                IsPremium = true, Description = "Enterprise plan for high-volume recruitment teams.", Status = "Active"
            };
            db.SubscriptionPlans.AddRange(basicPlan, growthPlan, enterprisePlan);
            await db.SaveChangesAsync();

            var subscriptions = new List<Subscription>
            {
                new() { StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2026, 12, 31), Status = "Active", CreatedAt = new DateTime(2026, 11, 29), Company = companies[0], CompanyId = companies[0].Id, SubscriptionPlan = growthPlan, PlanId = growthPlan.Id },
                new() { StartDate = new DateTime(2026, 12, 5), EndDate = new DateTime(2027, 1, 4), Status = "Active", CreatedAt = new DateTime(2026, 12, 4), Company = companies[1], CompanyId = companies[1].Id, SubscriptionPlan = basicPlan, PlanId = basicPlan.Id },
                new() { StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2027, 2, 28), Status = "Active", CreatedAt = new DateTime(2026, 11, 28), Company = companies[2], CompanyId = companies[2].Id, SubscriptionPlan = enterprisePlan, PlanId = enterprisePlan.Id }
            };
            for (var i = 3; i < companies.Count; i++)
            {
                var plan = i % 3 == 0 ? basicPlan : i % 3 == 1 ? growthPlan : enterprisePlan;
                var start = new DateTime(2026, 12, 1).AddDays(i % 10);
                subscriptions.Add(new Subscription
                {
                    StartDate = start, EndDate = start.AddDays(plan.Duration), Status = "Active",
                    CreatedAt = start.AddDays(-2), Company = companies[i], CompanyId = companies[i].Id,
                    SubscriptionPlan = plan, PlanId = plan.Id
                });
            }
            db.Subscriptions.AddRange(subscriptions);
            await db.SaveChangesAsync();

            db.Payments.AddRange(
                new Payment { Amount = 249.00m, PaymentMethod = "Credit Card", PaymentDate = new DateTime(2026, 11, 29), PaymentStatus = "Successful", TransactionId = "MOCK-TXN-2026-0001", PaidAt = new DateTime(2026, 11, 29, 9, 30, 0), Subscription = subscriptions[0], SubscriptionId = subscriptions[0].Id },
                new Payment { Amount = 99.00m, PaymentMethod = "FPX", PaymentDate = new DateTime(2026, 12, 4), PaymentStatus = "Successful", TransactionId = "MOCK-TXN-2026-0002", PaidAt = new DateTime(2026, 12, 4, 14, 20, 0), Subscription = subscriptions[1], SubscriptionId = subscriptions[1].Id },
                new Payment { Amount = 799.00m, PaymentMethod = "Online Banking", PaymentDate = new DateTime(2026, 11, 28), PaymentStatus = "Successful", TransactionId = "MOCK-TXN-2026-0003", PaidAt = new DateTime(2026, 11, 28, 16, 45, 0), Subscription = subscriptions[2], SubscriptionId = subscriptions[2].Id }
            );
            db.Payments.AddRange(subscriptions.Skip(3).Select((subscription, i) => new Payment
            {
                Amount = subscription.SubscriptionPlan.Price, PaymentMethod = new[] { "FPX", "Credit Card", "Online Banking" }[i % 3],
                PaymentDate = subscription.CreatedAt, PaymentStatus = "Successful",
                TransactionId = $"MOCK-TXN-2026-{i + 4:0000}", PaidAt = subscription.CreatedAt.AddHours(2),
                Subscription = subscription, SubscriptionId = subscription.Id
            }));

            // ------------------------------------------------------------
            // 7. Job applications and uploaded-document metadata
            // ------------------------------------------------------------
            var applications = new List<JobApplication>
            {
                new() { Date = new DateTime(2026, 12, 5), Status = "Under Review", Remarks = "Application received; awaiting recruiter review.", JobSeeker = jobSeekers[0], UserId = jobSeekers[0].Id, Job = jobs[0], JobId = jobs[0].Id },
                new() { Date = new DateTime(2026, 12, 6), Status = "Hired", Remarks = "Skills and experience match the job requirements.", JobSeeker = jobSeekers[1], UserId = jobSeekers[1].Id, Job = jobs[1], JobId = jobs[1].Id },
                new() { Date = new DateTime(2026, 12, 6), Status = "Under Review", Remarks = "Recruiter review in progress.", JobSeeker = jobSeekers[3], UserId = jobSeekers[3].Id, Job = jobs[2], JobId = jobs[2].Id },
                new() { Date = new DateTime(2026, 12, 7), Status = "Interview", Remarks = "Candidate selected for an initial interview.", JobSeeker = jobSeekers[2], UserId = jobSeekers[2].Id, Job = jobs[5], JobId = jobs[5].Id },
                new() { Date = new DateTime(2026, 12, 8), Status = "Hired", Remarks = "New application submitted.", JobSeeker = jobSeekers[4], UserId = jobSeekers[4].Id, Job = jobs[7], JobId = jobs[7].Id },
                new() { Date = new DateTime(2026, 12, 8), Status = "Rejected", Remarks = "The role requires more relevant work experience.", JobSeeker = jobSeekers[0], UserId = jobSeekers[0].Id, Job = jobs[3], JobId = jobs[3].Id },
                new() { Date = new DateTime(2026, 12, 9), Status = "Interview", Remarks = "Application received successfully.", JobSeeker = jobSeekers[1], UserId = jobSeekers[1].Id, Job = jobs[6], JobId = jobs[6].Id }
            };
            db.JobApplications.AddRange(applications);
            await db.SaveChangesAsync();

            var additionalApplications = new List<JobApplication>();
            for (var seekerIndex = 0; seekerIndex < jobSeekers.Count; seekerIndex++)
            {
                for (var applicationIndex = 0; applicationIndex < 3; applicationIndex++)
                {
                    var sequence = seekerIndex * 3 + applicationIndex;
                    var jobIndex = (seekerIndex * 11 + applicationIndex * 17 + 9) % jobs.Count;
                    var status = sequence % 5 == 0 ? "Interview" : sequence % 5 == 1 ? "Shortlisted" : sequence % 5 == 2 ? "Under Review" : sequence % 5 == 3 ? "Submitted" : "Rejected";
                    additionalApplications.Add(new JobApplication
                    {
                        Date = new DateTime(2026, 11, 25).AddDays(sequence % 15), Status = status,
                        Remarks = status == "Rejected" ? "The candidate's experience does not fully match the role." : "Application submitted successfully and routed to the recruiting team.",
                        JobSeeker = jobSeekers[seekerIndex], UserId = jobSeekers[seekerIndex].Id,
                        Job = jobs[jobIndex], JobId = jobs[jobIndex].Id
                    });
                }
            }
            applications.AddRange(additionalApplications);
            db.JobApplications.AddRange(additionalApplications);
            await db.SaveChangesAsync();

            db.ApplicationDocuments.AddRange(
                new ApplicationDocument { DocumentName = "Aina_Rahman_Resume.pdf", DocumentType = "Resume", FilePath = "mock-uploads/applications/aina-rahman-resume.pdf", UploadedDate = new DateTime(2026, 12, 5), ApplicationId = applications[0].Id },
                new ApplicationDocument { DocumentName = "Daniel_Lim_CV.pdf", DocumentType = "Resume", FilePath = "mock-uploads/applications/daniel-lim-cv.pdf", UploadedDate = new DateTime(2026, 12, 6), ApplicationId = applications[1].Id },
                new ApplicationDocument { DocumentName = "Arjun_Kumar_CV.pdf", DocumentType = "Resume", FilePath = "mock-uploads/applications/arjun-kumar-cv.pdf", UploadedDate = new DateTime(2026, 12, 6), ApplicationId = applications[2].Id },
                new ApplicationDocument { DocumentName = "Siti_Aisyah_Portfolio.pdf", DocumentType = "Portfolio", FilePath = "mock-uploads/applications/siti-aisyah-portfolio.pdf", UploadedDate = new DateTime(2026, 12, 7), ApplicationId = applications[3].Id },
                new ApplicationDocument { DocumentName = "Mei_Chen_Portfolio.pdf", DocumentType = "Portfolio", FilePath = "mock-uploads/applications/mei-chen-portfolio.pdf", UploadedDate = new DateTime(2026, 12, 8), ApplicationId = applications[4].Id },
                new ApplicationDocument { DocumentName = "Aina_Rahman_Resume_Rev2.pdf", DocumentType = "Resume", FilePath = "mock-uploads/applications/aina-rahman-resume-rev2.pdf", UploadedDate = new DateTime(2026, 12, 8), ApplicationId = applications[5].Id },
                new ApplicationDocument { DocumentName = "Daniel_Lim_Resume.pdf", DocumentType = "Resume", FilePath = "mock-uploads/applications/daniel-lim-resume.pdf", UploadedDate = new DateTime(2026, 12, 9), ApplicationId = applications[6].Id }
            );
            db.ApplicationDocuments.AddRange(additionalApplications.Select((application, i) => new ApplicationDocument
            {
                DocumentName = $"Candidate_{i + 1:000}_Resume.pdf", DocumentType = "Resume",
                FilePath = $"mock-uploads/applications/candidate-{i + 1:000}-resume.pdf",
                UploadedDate = application.Date, ApplicationId = application.Id
            }));

            // ------------------------------------------------------------
            // 8. Interview slots and booked interviews
            // ------------------------------------------------------------
            var interviewSlots = new List<InterviewSlot>
            {
                new() { CompanyId = companies[0].Id, StartDateTime = new DateTime(2026, 12, 14, 10, 0, 0), EndDateTime = new DateTime(2026, 12, 14, 10, 45, 0), InterviewType = "Online", Location = "Microsoft Teams", MeetingLink = "https://example.test/meet/nimbus-001", Status = "Booked" },
                new() { CompanyId = companies[0].Id, StartDateTime = new DateTime(2026, 12, 15, 14, 0, 0), EndDateTime = new DateTime(2026, 12, 15, 14, 45, 0), InterviewType = "Online", Location = "Microsoft Teams", MeetingLink = "https://example.test/meet/nimbus-002", Status = "Booked" },
                new() { CompanyId = companies[0].Id, StartDateTime = new DateTime(2026, 12, 16, 11, 0, 0), EndDateTime = new DateTime(2026, 12, 16, 11, 45, 0), InterviewType = "Onsite", Location = "Nimbus Digital, Petaling Jaya", MeetingLink = "", Status = "Available" },
                new() { CompanyId = companies[2].Id, StartDateTime = new DateTime(2026, 12, 17, 9, 30, 0), EndDateTime = new DateTime(2026, 12, 17, 10, 15, 0), InterviewType = "Online", Location = "Google Meet", MeetingLink = "https://example.test/meet/meridian-001", Status = "Booked" },
                new() { CompanyId = companies[1].Id, StartDateTime = new DateTime(2026, 12, 18, 15, 0, 0), EndDateTime = new DateTime(2026, 12, 18, 15, 45, 0), InterviewType = "Onsite", Location = "GreenGrid Energy, Cyberjaya", MeetingLink = "", Status = "Available" }
            };
            var additionalInterviewSlots = new List<InterviewSlot>();
            for (var companyIndex = 0; companyIndex < companies.Count; companyIndex++)
            {
                for (var slotIndex = 0; slotIndex < 3; slotIndex++)
                {
                    var start = new DateTime(2027, 1, 5, 9, 0, 0).AddDays(companyIndex * 2).AddHours(slotIndex * 3);
                    var online = slotIndex % 2 == 0;
                    additionalInterviewSlots.Add(new InterviewSlot
                    {
                        CompanyId = companies[companyIndex].Id, StartDateTime = start,
                        EndDateTime = start.AddMinutes(45), InterviewType = online ? "Online" : "Onsite",
                        Location = online ? "Microsoft Teams" : $"{companies[companyIndex].DisplayName} Office",
                        MeetingLink = online ? $"https://example.test/meet/company-{companyIndex + 1:00}-{slotIndex + 1:00}" : "",
                        Status = "Available"
                    });
                }
            }
            interviewSlots.AddRange(additionalInterviewSlots);
            db.InterviewSlots.AddRange(interviewSlots);
            await db.SaveChangesAsync();

            db.Interviews.AddRange(
                new Interview { ApplicationId = applications[1].Id, SlotId = interviewSlots[0].SlotId, Status = "Scheduled", BookedAt = new DateTime(2026, 12, 9, 9, 15, 0) },
                new Interview { ApplicationId = applications[3].Id, SlotId = interviewSlots[3].SlotId, Status = "Scheduled", BookedAt = new DateTime(2026, 12, 9, 10, 30, 0) },
                new Interview { ApplicationId = applications[0].Id, SlotId = interviewSlots[1].SlotId, Status = "Scheduled", BookedAt = new DateTime(2026, 12, 9, 11, 0, 0) }
            );
            var interviewApplications = additionalApplications.Where(a => a.Status == "Interview").Take(18).ToList();
            for (var i = 0; i < interviewApplications.Count; i++)
            {
                additionalInterviewSlots[i].Status = "Booked";
                db.Interviews.Add(new Interview
                {
                    ApplicationId = interviewApplications[i].Id,
                    SlotId = additionalInterviewSlots[i].SlotId,
                    Status = "Scheduled",
                    BookedAt = new DateTime(2026, 12, 10, 9, 0, 0).AddMinutes(i * 17)
                });
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            Console.WriteLine("Mock data inserted successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static Tag FindTag(IEnumerable<Tag> tags, string name)
    {
        return tags.Single(t => t.Name == name);
    }
}
