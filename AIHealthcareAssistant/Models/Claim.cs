
namespace AIHealthcareAssistant.Models
{
    public class Claim
    {
        public int ClaimId { get; set; }

        public int MemberId { get; set; }

        public decimal ClaimAmount { get; set; }

        public string ClaimStatus { get; set; } = string.Empty;

        public string HospitalName { get; set; } = string.Empty;

        public DateTime ClaimDate { get; set; }
    }
}
