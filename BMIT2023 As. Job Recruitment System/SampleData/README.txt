HOW TO LOAD (same idea as your practicals' Students.txt)
1. Server Explorer > DB.mdf > Tables > right-click a table > Show Table Data.
2. Click the first cell of the empty last row (the one with *), open the .txt, copy ALL lines, paste (Ctrl+V).
3. Load in this order (parents before children):
   01 Industries, 02 Users (companies), 03 Users (seekers), 04 Tags, 05 Jobs, 06 JobTag, 07 TagUser,
   08 Educations, 09 Employments, 10 JobApplications, 11 ApplicationDocuments, 12 SavedJobs
Both 02 and 03 go into the Users table (03 has three blank columns in the middle: Description, Website, IndustryId).
Blank = NULL. If a blank cell shows empty text instead of NULL (or you get a FOREIGN KEY error on IndustryId), select that cell and press Ctrl+0.
Test logins used by the code: company C101 (TechNova), job seeker U101 (Ali).
Dates are relative to 12 Dec 2026: move ExpiryDate / Date forward if you demo much later.
