using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Models;

/// <summary>
/// Creates a repeatable set of demo data for the job-recruitment database.
/// Call SeedAsync after applying EF Core migrations.
///
/// Demo account password (for accounts hashed with ASP.NET Core Identity's
/// PasswordHasher): Demo123!
/// </summary>
public static class DbSeeder
{
    private const string SeedMarkerId = "SEED-COMP-001";
    private const string DemoPassword = "Demo123!";

    public static async Task SeedAsync(DB db, CancellationToken cancellationToken = default)
    {
        // A marker makes this safe to call on every application start.
        if (await db.Users.AnyAsync(x => x.Id == SeedMarkerId, cancellationToken))
            return;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Re-check after acquiring the transaction in case two app instances start together.
        if (await db.Users.AnyAsync(x => x.Id == SeedMarkerId, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        var random = new Random(20261212);
        var now = DateTime.UtcNow;
        var passwordHasher = new PasswordHasher<User>();

        // -----------------------------------------------------------------
        // Reference data
        // -----------------------------------------------------------------
        var industries = new List<Industry>
        {
            new() { Id = "SEED-IND-01", Name = "Information Technology", Description = "Software, IT services, cloud and digital products." },
            new() { Id = "SEED-IND-02", Name = "Finance and Banking", Description = "Banking, accounting, insurance and financial services." },
            new() { Id = "SEED-IND-03", Name = "Healthcare", Description = "Hospitals, clinics, laboratories and healthcare services." },
            new() { Id = "SEED-IND-04", Name = "Education", Description = "Schools, training providers and education technology." },
            new() { Id = "SEED-IND-05", Name = "Manufacturing", Description = "Industrial production, quality and maintenance." },
            new() { Id = "SEED-IND-06", Name = "Retail and E-commerce", Description = "Retail operations, merchandising and online commerce." },
            new() { Id = "SEED-IND-07", Name = "Logistics and Supply Chain", Description = "Warehousing, transport and supply-chain operations." },
            new() { Id = "SEED-IND-08", Name = "Construction and Engineering", Description = "Construction, civil engineering and project delivery." },
            new() { Id = "SEED-IND-09", Name = "Energy and Utilities", Description = "Energy generation, utilities and renewable energy." },
            new() { Id = "SEED-IND-10", Name = "Hospitality and Tourism", Description = "Hotels, events, travel and guest services." },
            new() { Id = "SEED-IND-11", Name = "Telecommunications", Description = "Telecommunications networks and digital connectivity." },
            new() { Id = "SEED-IND-12", Name = "Professional Services", Description = "Consulting, human resources and business services." }
        };

        var tagNames = new[]
        {
            "C#", "ASP.NET Core", "SQL Server", "Java", "Python", "JavaScript",
            "React", "Data Analysis", "Cybersecurity", "Cloud Computing",
            "Project Management", "UI/UX", "Communication", "Leadership",
            "Accounting", "Sales", "Marketing", "Logistics", "Mechanical Design",
            "Customer Service", "Human Resources", "Healthcare", "AutoCAD", "Networking"
        };

        var tags = tagNames.Select((name, index) => new Tag
        {
            Id = $"SEED-TAG-{index + 1:00}",
            Name = name,
            Description = $"Experience or knowledge in {name}."
        }).ToList();

        await db.Industries.AddRangeAsync(industries, cancellationToken);
        await db.Tags.AddRangeAsync(tags, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Locations, companies and job seekers
        // -----------------------------------------------------------------
        var cities = new[]
        {
            (City: "Kuala Lumpur", State: "Wilayah Persekutuan Kuala Lumpur", Postal: "50000", Lat: 3.1390, Lon: 101.6869),
            (City: "Petaling Jaya", State: "Selangor", Postal: "46200", Lat: 3.1073, Lon: 101.6067),
            (City: "Shah Alam", State: "Selangor", Postal: "40000", Lat: 3.0733, Lon: 101.5185),
            (City: "Cyberjaya", State: "Selangor", Postal: "63000", Lat: 2.9213, Lon: 101.6559),
            (City: "Johor Bahru", State: "Johor", Postal: "80000", Lat: 1.4927, Lon: 103.7414),
            (City: "George Town", State: "Pulau Pinang", Postal: "10000", Lat: 5.4141, Lon: 100.3288),
            (City: "Ipoh", State: "Perak", Postal: "30000", Lat: 4.5975, Lon: 101.0901),
            (City: "Melaka", State: "Melaka", Postal: "75000", Lat: 2.1896, Lon: 102.2501),
            (City: "Kuching", State: "Sarawak", Postal: "93000", Lat: 1.5533, Lon: 110.3592),
            (City: "Kota Kinabalu", State: "Sabah", Postal: "88000", Lat: 5.9804, Lon: 116.0735),
            (City: "Kuantan", State: "Pahang", Postal: "25000", Lat: 3.8077, Lon: 103.3260),
            (City: "Seremban", State: "Negeri Sembilan", Postal: "70000", Lat: 2.7297, Lon: 101.9381)
        };

        var streetNames = new[]
        {
            "Jalan Tun Razak", "Jalan Teknokrat", "Jalan SS 2", "Persiaran Bestari",
            "Jalan Dato Abdullah Tahir", "Lebuh Pantai", "Jalan Sultan Iskandar",
            "Jalan Hang Tuah", "Jalan Pending", "Jalan Gaya", "Jalan Beserah", "Jalan S2 B"
        };

        Address MakeAddress(string id, int cityIndex, Random rng)
        {
            var city = cities[cityIndex % cities.Length];
            return new Address
            {
                Id = id,
                Country = "Malaysia",
                Address1 = $"No. {rng.Next(1, 180)}, {streetNames[cityIndex % streetNames.Length]}",
                City = city.City,
                Locality = city.City,
                FirstLevelDivision = city.State,
                PostalCode = city.Postal
            };
        }

        var companySpecs = new (string Name, int IndustryIndex, string Slug, string Description)[]
        {
            ("Nusa Digital Labs Sdn. Bhd.", 0, "nusadigital", "Builds business software, web platforms and cloud-based products for local organisations."),
            ("Meridian Cloud Services Sdn. Bhd.", 0, "meridiancloud", "Provides cloud migration, managed infrastructure and application support."),
            ("Kencana Capital Partners Sdn. Bhd.", 1, "kencanacapital", "Provides corporate finance, investment research and financial advisory services."),
            ("Amanah Advisory Group Sdn. Bhd.", 1, "amanahadvisory", "Supports businesses with accounting, audit, tax and risk advisory services."),
            ("Carebridge Health Services Sdn. Bhd.", 2, "carebridgehealth", "Operates community clinics and coordinated patient-care services."),
            ("Sentosa Medical Network Sdn. Bhd.", 2, "sentosamedical", "Provides diagnostic, laboratory and specialist healthcare services."),
            ("Ilmu Learning Group Sdn. Bhd.", 3, "ilmulearning", "Develops learning programmes, teaching resources and digital education services."),
            ("Pioneer Manufacturing Sdn. Bhd.", 4, "pioneermfg", "Manufactures precision components and consumer equipment."),
            ("UrbanCart Retail Sdn. Bhd.", 5, "urbancart", "Runs retail and e-commerce operations for lifestyle and household products."),
            ("SwiftRoute Logistics Sdn. Bhd.", 6, "swiftroute", "Provides warehousing, freight coordination and last-mile delivery services."),
            ("EcoBuild Engineering Sdn. Bhd.", 7, "ecobuild", "Delivers building, infrastructure and engineering project services."),
            ("GreenField Energy Sdn. Bhd.", 8, "greenfieldenergy", "Develops energy-efficiency and renewable-energy projects.")
        };

        var allAddresses = new List<Address>();
        var companies = new List<Company>();
        var companyIndustryIndexes = new List<int>();
        var branchContacts = new List<BranchContact>();

        for (var i = 0; i < companySpecs.Length; i++)
        {
            var spec = companySpecs[i];
            var companyId = i == 0 ? SeedMarkerId : $"SEED-COMP-{i + 1:000}";
            var company = new Company
            {
                Id = companyId,
                Username = $"company{i + 1:00}",
                Email = $"hr{i + 1:00}@{spec.Slug}.example",
                Phone = $"+6012{1000000 + i * 7919:0000000}",
                AccountStatus = "Active",
                CreatedAt = now.AddDays(-random.Next(90, 900)),
                ProfilePhoto = "/images/seed/company.png",
                Role = "Company",
                IsBlocked = false,
                CompanyName = spec.Name,
                Description = spec.Description,
                Website = $"https://{spec.Slug}.example",
                IndustryId = industries[spec.IndustryIndex].Id,
                Industry = industries[spec.IndustryIndex]
            };
            company.PasswordHash = passwordHasher.HashPassword(company, DemoPassword);

            var mainAddress = MakeAddress($"SEED-ADDR-COMP-{i + 1:000}-1", i, random);
            allAddresses.Add(mainAddress);
            company.Address.Add(mainAddress);
            branchContacts.Add(new BranchContact
            {
                CompanyId = company.Id,
                AddressId = mainAddress.Id,
                Email = $"branch.{i + 1:00}@{spec.Slug}.example",
                Phone = company.Phone
            });

            // Give selected companies a second branch.
            if (i % 3 == 0)
            {
                var branchAddress = MakeAddress($"SEED-ADDR-COMP-{i + 1:000}-2", i + 4, random);
                allAddresses.Add(branchAddress);
                company.Address.Add(branchAddress);
                branchContacts.Add(new BranchContact
                {
                    CompanyId = company.Id,
                    AddressId = branchAddress.Id,
                    Email = $"branch2.{i + 1:00}@{spec.Slug}.example",
                    Phone = company.Phone
                });
            }

            companies.Add(company);
            companyIndustryIndexes.Add(spec.IndustryIndex);
        }

        var firstNames = new[]
        {
            "Aisha", "Daniel", "Nurul", "Wei Jian", "Kavitha", "Amir", "Sofia", "Haziq", "Mei Ling", "Arjun",
            "Farah", "Adam", "Priya", "Jia En", "Hakim", "Sarah", "Irfan", "Chloe", "Ravi", "Nadia",
            "Aaron", "Anis", "Ethan", "Siti", "Marcus", "Yasmin", "Dinesh", "Liyana", "Jason", "Amal"
        };
        var lastNames = new[]
        {
            "Rahman", "Lim", "Tan", "Kumar", "Ismail", "Wong", " Abdullah", "Lee", "Mohan", "Ong",
            "Hassan", "Ng", "Chong", "Yusof", "Pillai", "Chan", "Aziz", "Low", "Das", "Ibrahim"
        };

        var seekers = new List<JobSeeker>();
        var seekerAddresses = new List<Address>();
        for (var i = 0; i < 30; i++)
        {
            var firstName = firstNames[i % firstNames.Length];
            var lastName = lastNames[(i * 7) % lastNames.Length].Trim();
            var address = MakeAddress($"SEED-ADDR-JS-{i + 1:000}", (i * 5 + 2) % cities.Length, random);
            seekerAddresses.Add(address);
            allAddresses.Add(address);

            var seeker = new JobSeeker
            {
                Id = $"SEED-JS-{i + 1:000}",
                Username = $"jobseeker{i + 1:000}",
                Email = $"jobseeker{i + 1:000}@example.com",
                Phone = $"+6013{2000000 + i * 6151:0000000}",
                AccountStatus = "Active",
                CreatedAt = now.AddDays(-random.Next(20, 700)),
                ProfilePhoto = "/images/seed/avatar.png",
                Role = "JobSeeker",
                IsBlocked = false,
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = now.Date.AddYears(-random.Next(22, 43)).AddDays(-random.Next(0, 365)),
                Gender = i % 2 == 0 ? "Female" : "Male",
                Location = address.City,
                PreferredSalary = random.Next(30, 91) * 100m,
                AddressId = address.Id,
                Address = address
            };
            seeker.PasswordHash = passwordHasher.HashPassword(seeker, DemoPassword);

            // A few relevant skills for each job seeker.
            for (var j = 0; j < 4; j++)
                seeker.Tag.Add(tags[(i * 3 + j * 5) % tags.Count]);

            seekers.Add(seeker);
        }

        await db.AddRangeAsync(allAddresses, cancellationToken);
        await db.Companies.AddRangeAsync(companies, cancellationToken);
        await db.JobSeekers.AddRangeAsync(seekers, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await db.BranchContacts.AddRangeAsync(branchContacts, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // Additional user accounts linked to each company (recruiters/staff).
        var recruiters = new List<User>();
        for (var i = 0; i < companies.Count; i++)
        {
            var recruiter = new User
            {
                Id = $"SEED-REC-{i + 1:000}",
                Username = $"recruiter{i + 1:000}",
                Email = $"recruiter{i + 1:000}@example.com",
                Phone = $"+6017{3000000 + i * 7129:0000000}",
                AccountStatus = "Active",
                CreatedAt = now.AddDays(-random.Next(10, 500)),
                ProfilePhoto = "/images/seed/avatar.png",
                Role = "Recruiter",
                IsBlocked = false,
                Company = companies[i]
            };
            recruiter.PasswordHash = passwordHasher.HashPassword(recruiter, DemoPassword);
            companies[i].User.Add(recruiter);
            recruiters.Add(recruiter);
        }
        await db.Users.AddRangeAsync(recruiters, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Job seeker education and employment history
        // -----------------------------------------------------------------
        var institutions = new[]
        {
            "Universiti Malaya", "Universiti Teknologi Malaysia", "Universiti Kebangsaan Malaysia",
            "Universiti Putra Malaysia", "Universiti Sains Malaysia", "Taylor's University",
            "Sunway University", "Asia Pacific University", "Multimedia University"
        };
        var qualifications = new[] { "Diploma", "Bachelor's Degree", "Master's Degree", "Professional Certificate" };
        var fields = new[]
        {
            "Computer Science", "Information Technology", "Accounting", "Business Administration",
            "Mechanical Engineering", "Marketing", "Human Resources", "Nursing", "Logistics Management"
        };
        var educationRows = new List<Education>();
        var employmentRows = new List<Employment>();

        for (var i = 0; i < seekers.Count; i++)
        {
            var educationCount = i % 4 == 0 ? 2 : 1;
            for (var j = 0; j < educationCount; j++)
            {
                var start = now.Date.AddYears(-random.Next(3, 8));
                var end = start.AddYears(random.Next(2, 4));
                var education = new Education
                {
                    Id = $"SEED-EDU-{educationRows.Count + 1:000}",
                    Institution = institutions[(i + j * 3) % institutions.Length],
                    Qualification = qualifications[(i + j) % qualifications.Length],
                    FieldOfStudy = fields[(i * 2 + j) % fields.Length],
                    StartDate = start,
                    EndDate = end,
                    JobSeekerId = seekers[i].Id
                };
                seekers[i].Education.Add(education);
                educationRows.Add(education);
            }

            if (i % 5 != 0)
            {
                var employmentCount = i % 3 == 0 ? 2 : 1;
                for (var j = 0; j < employmentCount; j++)
                {
                    var start = now.Date.AddYears(-random.Next(1, 6)).AddMonths(-random.Next(0, 12));
                    var end = start.AddMonths(random.Next(6, 25));
                    var employment = new Employment
                    {
                        Id = $"SEED-EMP-{employmentRows.Count + 1:000}",
                        CompanyName = companySpecs[(i + j) % companySpecs.Length].Name,
                        Position = new[] { "Junior Executive", "Software Developer", "Operations Assistant", "Analyst", "Technician" }[(i + j) % 5],
                        Description = "Supported day-to-day team operations, completed assigned work and collaborated with colleagues.",
                        StartDate = start,
                        EndDate = end,
                        JobSeekerId = seekers[i].Id
                    };
                    seekers[i].Experience.Add(employment);
                    employmentRows.Add(employment);
                }
            }
        }

        await db.Educations.AddRangeAsync(educationRows, cancellationToken);
        await db.Employments.AddRangeAsync(employmentRows, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Jobs: exactly 100 records, spread across the 12 companies
        // -----------------------------------------------------------------
        string[][] jobTitlesByIndustry =
        {
            new[] { "Software Engineer", "Backend Developer", "Frontend Developer", "QA Engineer", "DevOps Engineer", "Data Engineer", "IT Support Specialist" },
            new[] { "Financial Analyst", "Accounts Executive", "Risk Analyst", "Audit Associate", "Treasury Executive", "Credit Analyst" },
            new[] { "Registered Nurse", "Medical Laboratory Technologist", "Clinic Operations Executive", "Pharmacy Assistant", "Healthcare Data Analyst" },
            new[] { "Secondary School Teacher", "Learning Designer", "Academic Coordinator", "Education Consultant", "Student Services Officer" },
            new[] { "Production Engineer", "Quality Assurance Engineer", "Maintenance Technician", "Supply Chain Planner", "Production Supervisor" },
            new[] { "E-commerce Executive", "Merchandiser", "Store Manager", "Digital Marketing Specialist", "Customer Experience Associate" },
            new[] { "Logistics Coordinator", "Fleet Operations Executive", "Warehouse Supervisor", "Supply Chain Analyst", "Transport Planner" },
            new[] { "Civil Engineer", "Quantity Surveyor", "Site Supervisor", "CAD/BIM Technician", "Project Engineer" },
            new[] { "Electrical Engineer", "Renewable Energy Analyst", "Operations Technician", "Energy Project Executive" },
            new[] { "Hotel Operations Executive", "Guest Relations Officer", "Events Coordinator", "Travel Consultant" },
            new[] { "Network Engineer", "Telecommunications Technician", "Network Operations Analyst", "Product Specialist" },
            new[] { "Human Resources Executive", "Management Consultant", "Business Analyst", "Compliance Officer", "Recruitment Specialist" }
        };

        var jobTypes = new[] { "Full-time", "Part-time", "Contract", "Internship", "Hybrid" };
        var jobs = new List<Job>();
        for (var i = 0; i < 100; i++)
        {
            var companyIndex = i % companies.Count;
            var company = companies[companyIndex];
            var industryIndex = companyIndustryIndexes[companyIndex];
            var titleList = jobTitlesByIndustry[industryIndex];
            var title = titleList[(i / companies.Count) % titleList.Length];
            var isClosed = i % 8 == 7;
            var postedDate = isClosed
                ? now.Date.AddDays(-random.Next(45, 90))
                : now.Date.AddDays(-random.Next(1, 40));
            var expiryDate = isClosed
                ? now.Date.AddDays(-random.Next(1, 20))
                : now.Date.AddDays(random.Next(15, 61));
            var city = cities[(companyIndex * 2 + i / companies.Count) % cities.Length];
            var salaryMin = random.Next(25, 81) * 100m;

            var job = new Job
            {
                Id = $"SEED-JOB-{i + 1:000}",
                Title = title,
                Description = $"{company.CompanyName} is looking for a {title}. You will work with the relevant team to deliver day-to-day responsibilities, improve processes and contribute to the organisation's objectives. This position is based in {city.City}, Malaysia.",
                Requirements = "Relevant qualification or equivalent experience; good communication and problem-solving skills; ability to work independently and in a team. Role-specific experience is an advantage.",
                SalaryMin = salaryMin,
                SalaryMax = salaryMin + random.Next(15, 51) * 100m,
                Status = isClosed ? "Closed" : "Open",
                PostedDate = postedDate,
                ExpiryDate = expiryDate,
                ViewCount = random.Next(10, 2501),
                Vacancies = random.Next(1, 6),
                Location = city.City,
                JobType = jobTypes[random.Next(jobTypes.Length)],
                Latitude = city.Lat,
                Longitude = city.Lon,
                CompanyId = company.Id,
                Company = company
            };

            for (var t = 0; t < 3; t++)
                job.Tag.Add(tags[(i * 2 + t * 7) % tags.Count]);

            jobs.Add(job);
        }

        await db.Jobs.AddRangeAsync(jobs, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Saved jobs
        // -----------------------------------------------------------------
        var openJobs = jobs.Where(x => x.Status == "Open").ToList();
        var savedJobs = new List<SavedJob>();
        var savedPairs = new HashSet<string>();
        for (var i = 0; i < 90; i++)
        {
            var seeker = seekers[(i * 7 + i / 4) % seekers.Count];
            var job = openJobs[(i * 11 + i / 3) % openJobs.Count];
            var key = $"{seeker.Id}|{job.Id}";
            if (!savedPairs.Add(key))
                continue;

            savedJobs.Add(new SavedJob
            {
                UserId = seeker.Id,
                JobId = job.Id,
                SavedDate = now.AddDays(-random.Next(0, 35))
            });
        }
        await db.SavedJobs.AddRangeAsync(savedJobs, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Job applications: equal representation of all four requested states
        // -----------------------------------------------------------------
        var pairs = new List<(JobSeeker Seeker, Job Job)>();
        foreach (var seeker in seekers)
            foreach (var job in openJobs)
                pairs.Add((seeker, job));
        Shuffle(pairs, random);

        var applicationCount = Math.Min(160, pairs.Count);
        var applicationStatuses = new[] { "Submitted", "Under Review", "Interview", "Rejected" };
        var applications = new List<JobApplication>();
        for (var i = 0; i < applicationCount; i++)
        {
            var pair = pairs[i];
            var maxDaysSincePosted = Math.Max(1, (int)(now.Date - pair.Job.PostedDate.Date).TotalDays + 1);
            var applicationDate = pair.Job.PostedDate.AddDays(random.Next(0, maxDaysSincePosted));
            applications.Add(new JobApplication
            {
                Id = $"SEED-APP-{i + 1:000}",
                Date = applicationDate,
                Status = applicationStatuses[i % applicationStatuses.Length],
                YearsOfExperience = random.Next(0, 13),
                HighestEducation = qualifications[random.Next(qualifications.Length)],
                ExpectedSalary = random.Next(30, 101) * 100m,
                Remarks = applicationStatuses[i % applicationStatuses.Length] switch
                {
                    "Submitted" => "Application received and awaiting initial review.",
                    "Under Review" => "The recruitment team is reviewing this application.",
                    "Interview" => "Shortlisted for an interview.",
                    "Rejected" => "Not selected for this position.",
                    _ => string.Empty
                },
                UserId = pair.Seeker.Id,
                JobId = pair.Job.Id,
                JobSeeker = pair.Seeker,
                Job = pair.Job
            });
        }

        await db.JobApplications.AddRangeAsync(applications, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // Demo document paths are placeholders; these files are not created on disk.
        var applicationDocuments = new List<ApplicationDocument>();
        for (var i = 0; i < applications.Count; i++)
        {
            if (i % 4 != 0)
            {
                applicationDocuments.Add(new ApplicationDocument
                {
                    Id = $"SEED-DOC-{applicationDocuments.Count + 1:000}",
                    DocumentName = "Resume.pdf",
                    DocumentType = "Resume",
                    FilePath = $"/seed-documents/{applications[i].Id.ToLowerInvariant()}-resume.pdf",
                    UploadedDate = applications[i].Date.AddHours(1),
                    ApplicationId = applications[i].Id
                });
            }

            if (i % 5 == 0)
            {
                applicationDocuments.Add(new ApplicationDocument
                {
                    Id = $"SEED-DOC-{applicationDocuments.Count + 1:000}",
                    DocumentName = "CoverLetter.pdf",
                    DocumentType = "Cover Letter",
                    FilePath = $"/seed-documents/{applications[i].Id.ToLowerInvariant()}-cover-letter.pdf",
                    UploadedDate = applications[i].Date.AddHours(2),
                    ApplicationId = applications[i].Id
                });
            }
        }
        await db.ApplicationDocuments.AddRangeAsync(applicationDocuments, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Interview slots and interviews for applications in Interview state
        // -----------------------------------------------------------------
        var interviewSlots = new List<InterviewSlot>();
        var slotsByCompany = new Dictionary<string, List<InterviewSlot>>();
        foreach (var company in companies)
        {
            var companySlots = new List<InterviewSlot>();
            for (var slotIndex = 0; slotIndex < 10; slotIndex++)
            {
                var start = now.Date.AddDays(3 + slotIndex * 2).AddHours(9 + (slotIndex % 3) * 2);
                var slot = new InterviewSlot
                {
                    SlotId = $"SEED-SLOT-{interviewSlots.Count + 1:000}",
                    StartDateTime = start,
                    EndDateTime = start.AddHours(1),
                    InterviewType = slotIndex % 2 == 0 ? "Online" : "On-site",
                    Location = slotIndex % 2 == 0
                        ? "Online meeting"
                        : (companies.IndexOf(company) < cities.Length ? cities[companies.IndexOf(company)].City : "Kuala Lumpur"),
                    MeetingLink = slotIndex % 2 == 0 ? $"https://meet.example/seed-{interviewSlots.Count + 1:000}" : string.Empty,
                    Status = "Available",
                    CompanyId = company.Id
                };
                companySlots.Add(slot);
                interviewSlots.Add(slot);
            }
            slotsByCompany[company.Id] = companySlots;
        }

        await db.InterviewSlots.AddRangeAsync(interviewSlots, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var interviews = new List<Interview>();
        foreach (var application in applications.Where(x => x.Status == "Interview"))
        {
            var companySlots = slotsByCompany[application.Job.CompanyId];
            var slot = companySlots.FirstOrDefault(x => x.Status == "Available");
            if (slot == null)
                continue;

            slot.Status = "Booked";
            interviews.Add(new Interview
            {
                InterviewId = $"SEED-INT-{interviews.Count + 1:000}",
                Status = "Scheduled",
                BookedAt = now.AddDays(-1),
                ApplicationId = application.Id,
                SlotId = slot.SlotId
            });
        }
        await db.Interviews.AddRangeAsync(interviews, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Announcements and read records
        // -----------------------------------------------------------------
        var announcements = new List<Announcement>
        {
            new() { Id = "SEED-ANN-001", Title = "Welcome to the Job Recruitment Platform", Content = "Complete your profile and keep your employment history up to date to improve the quality of your applications.", CreatedAt = now.AddDays(-18), IsDeleted = false },
            new() { Id = "SEED-ANN-002", Title = "Profile Completion Reminder", Content = "Add your education, experience and relevant skills before applying for suitable vacancies.", CreatedAt = now.AddDays(-12), IsDeleted = false },
            new() { Id = "SEED-ANN-003", Title = "Application Status Updates", Content = "You can review the progress of your applications from your application dashboard.", CreatedAt = now.AddDays(-8), IsDeleted = false },
            new() { Id = "SEED-ANN-004", Title = "Interview Preparation Tips", Content = "Review the job description, prepare examples of your work and check your interview arrangements in advance.", CreatedAt = now.AddDays(-4), IsDeleted = false },
            new() { Id = "SEED-ANN-005", Title = "New Opportunities Added", Content = "New vacancies have been added across technology, finance, healthcare and other industries.", CreatedAt = now.AddDays(-1), IsDeleted = false }
        };
        await db.Announcements.AddRangeAsync(announcements, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var allUsers = new List<User>();
        allUsers.AddRange(companies);
        allUsers.AddRange(seekers);
        allUsers.AddRange(recruiters);
        var announcementReads = new List<AnnouncementRead>();
        for (var i = 0; i < allUsers.Count; i++)
        {
            for (var j = 0; j < announcements.Count; j++)
            {
                if ((i + j) % 3 == 0)
                {
                    announcementReads.Add(new AnnouncementRead
                    {
                        UserId = allUsers[i].Id,
                        AnnouncementId = announcements[j].Id,
                        ReadAtUtc = announcements[j].CreatedAt.AddHours(random.Next(1, 48)),
                        User = allUsers[i],
                        Announcement = announcements[j]
                    });
                }
            }
        }
        await db.AnnouncementRead.AddRangeAsync(announcementReads, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // -----------------------------------------------------------------
        // Subscription plans, payment transactions and subscriptions
        // -----------------------------------------------------------------
        var plans = new List<SubscriptionPlan>
        {
            new() { Id = "SEED-PLAN-STARTER", Name = "Starter", Price = 99.00m, DurationMonths = 1, JobPostingLimit = 5 },
            new() { Id = "SEED-PLAN-GROWTH", Name = "Growth", Price = 249.00m, DurationMonths = 3, JobPostingLimit = 20 },
            new() { Id = "SEED-PLAN-BUSINESS", Name = "Business", Price = 799.00m, DurationMonths = 12, JobPostingLimit = 100 }
        };
        await db.SubscriptionPlans.AddRangeAsync(plans, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var payments = new List<PaymentTransaction>();
        var subscriptions = new List<Subscription>();
        for (var i = 0; i < companies.Count; i++)
        {
            var plan = plans[i % plans.Count];
            var createdAt = now.AddDays(-random.Next(3, 150));
            var payment = new PaymentTransaction
            {
                Id = $"SEED-PAY-{i + 1:000}",
                Amount = plan.Price,
                Status = "Paid",
                StripeSessiond = $"seed_session_{i + 1:000}",
                StripePaymentIntentId = $"seed_pi_{i + 1:000}",
                CreatedAtUtc = createdAt,
                PaidAtUtc = createdAt.AddMinutes(3),
                FulfilledAtUtc = createdAt.AddMinutes(5),
                ReceiptEmailSentAtUtc = createdAt.AddMinutes(6),
                CompanyId = companies[i].Id,
                PlanId = plan.Id,
                Company = companies[i],
                SubscriptionPlan = plan
            };
            var subscription = new Subscription
            {
                Id = $"SEED-SUB-{i + 1:000}",
                StartAtUtc = createdAt.AddMinutes(5),
                EndAtUtc = createdAt.AddMonths(plan.DurationMonths).AddMinutes(5),
                PaymentId = payment.Id,
                PaymentTransaction = payment
            };
            payment.Subscription = subscription;
            companies[i].PaymentTransaction.Add(payment);
            companies[i].Subscription.Add(subscription);
            plan.PaymentTransaction.Add(payment);
            payments.Add(payment);
            subscriptions.Add(subscription);
        }

        await db.PaymentTransactions.AddRangeAsync(payments, cancellationToken);
        await db.Subscriptions.AddRangeAsync(subscriptions, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static void Shuffle<T>(IList<T> items, Random random)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
