
namespace AIHealthcareAssistant.Models
{
    public class Member
    {
        public int MemberId { get; set; }

        public string MemberName { get; set; } = string.Empty;

        public string PlanName { get; set; } = string.Empty;

        public decimal CoverageAmount { get; set; }

        public decimal AvailableCoverage { get; set; }

        public string Status { get; set; } = string.Empty;
    }
}
