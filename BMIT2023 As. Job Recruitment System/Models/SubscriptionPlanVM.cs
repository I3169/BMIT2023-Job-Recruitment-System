using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class SubscriptionPlanVM
{
    [Required]
    [Display(Name = "Price (RM)")]
    [Range(typeof(decimal), "2.00", "99999.99",
        ErrorMessage = "Enter a price from RM2.00 to RM99,999.99.")]
    public decimal? Price { get; set; }
}
