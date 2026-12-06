namespace BMIT2023_As._Job_Recruitment_System.Models;

#nullable disable warnings

// Entity class (Module 6) - move into DB.cs / add DbSet<SavedJob> when the data layer is ready
// TODO when EF Core is installed (shared DB setup): add [PrimaryKey(nameof(UserID), nameof(JobID))]
// (needs: using Microsoft.EntityFrameworkCore;) - the ERD uses UserID + JobID as the key
public class SavedJob
{
    public int UserID { get; set; }     // FK -> User
    public int JobID { get; set; }      // FK -> Job
    public DateTime SavedDate { get; set; } = DateTime.Now;
}
