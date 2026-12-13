namespace BMIT2023_As._Job_Recruitment_System.Models
{
    public class SlotVM
    {
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public string InterviewType { get; set; } = "Online";
        public string? Location { get; set; }
        public string? MeetingLink { get; set; }
    }
}