using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class ProfileVM
{
    [MaxLength(100)]
    public string? FirstName { get; set; }
    [MaxLength(100)]
    public string? LastName { get; set; }
    [Phone, MaxLength(30)]
    public string? Phone { get; set; }
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }
    [MaxLength(30)]
    public string? Gender { get; set; }
    [MaxLength(200)]
    public string? Location { get; set; }
    [Range(typeof(decimal), "0", "99999999.99")]
    public decimal? PreferredSalary { get; set; }
    public string[] TagIds { get; set; } = [];

    [MaxLength(250)]
    public string? Address1 { get; set; }
    [MaxLength(100)]
    public string? City { get; set; }
    [MaxLength(100)]
    public string? Locality { get; set; }
    [MaxLength(100)]
    public string? State { get; set; }
    [MaxLength(20)]
    public string? PostalCode { get; set; }
    [MaxLength(100)]
    public string? Country { get; set; }
}

public class EducationVM
{
    [Required, MaxLength(200)]
    public string Institution { get; set; } = "";
    [Required, MaxLength(100)]
    public string Qualification { get; set; } = "";
    [Required, MaxLength(100)]
    public string FieldOfStudy { get; set; } = "";
    [Required, DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }
    [Required, DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }
}

public class EmploymentVM
{
    [Required, MaxLength(100)]
    public string CompanyName { get; set; } = "";
    [Required, MaxLength(100)]
    public string Position { get; set; } = "";
    [MaxLength(4000)]
    public string? Description { get; set; }
    [Required, DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }
}
