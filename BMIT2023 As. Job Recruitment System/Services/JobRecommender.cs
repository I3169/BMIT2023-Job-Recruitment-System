using BMIT2023_As._Job_Recruitment_System.Models;

namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 6 (additional feature): Personalized Job Recommendations. Standalone scoring logic -
// the caller supplies the user's details (profile values + recently viewed jobs).
public static class JobRecommender
{
    public static List<JobSearchVM> Recommend(IEnumerable<JobSearchVM> jobs,
                                              string? location, decimal? expectedSalary,
                                              IEnumerable<string> keywords,
                                              IEnumerable<JobSearchVM> viewed, int take = 10)
    {
        var viewedIDs = viewed.Select(v => v.ID).ToList();
        var viewedTags = viewed.SelectMany(v => v.Tags).Distinct().ToList();
        var words = keywords.Select(k => k.Trim().ToLower()).Where(k => k != "").ToList();

        int Score(JobSearchVM j)
        {
            int n = 0;
            if (location != null && j.Location == location) n += 3;
            if (expectedSalary != null && j.SalaryMin <= expectedSalary && j.SalaryMax >= expectedSalary) n += 2;
            if (j.Tags.Any(t => viewedTags.Contains(t))) n += 2;
            n += words.Count(w => (j.Title + " " + j.Description + " " + j.Category + " " + string.Join(" ", j.Tags)).ToLower().Contains(w));
            return n;
        }

        return jobs.Where(j => !viewedIDs.Contains(j.ID))   // do not recommend what was already viewed
                   .OrderByDescending(Score)
                   .ThenByDescending(j => j.ViewCount)
                   .Take(take)
                   .ToList();
    }
}
