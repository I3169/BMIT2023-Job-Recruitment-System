using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models
{
    public class Company
    {
        //test
        [Key]
        public string CompanyID { get; set; } = "";

        [Required]
        public string CompanyName { get; set; } = "";

        [Required]
        public string OwnerUserID { get; set; } = "";
    }
}
