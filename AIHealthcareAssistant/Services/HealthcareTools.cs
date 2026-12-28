using AIHealthcareAssistant.Data;
using Microsoft.EntityFrameworkCore;

namespace AIHealthcareAssistant.Services
{
    public class HealthcareTools
    {
        private readonly HealthcareDbContext _dbContext;

        public HealthcareTools(HealthcareDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<object> GetMemberCoverageAsync(int memberId)
        {
            var member = await _dbContext.Members
                .AsNoTracking()
                .Where(member => member.MemberId == memberId)
                .Select(member => new
                {
                    member.MemberId,
                    member.PlanName,
                    member.CoverageAmount,
                    member.AvailableCoverage,
                    member.Status
                })
                .SingleOrDefaultAsync();

            return (object?)member ?? new
            {
                MemberId = memberId,
                Message = "Member not found"
            };
        }

        public async Task<object> GetMemberClaimsAsync(int memberId)
        {
            var claims = await _dbContext.Claims
                .AsNoTracking()
                .Where(claim => claim.MemberId == memberId)
                .OrderByDescending(claim => claim.ClaimDate)
                .Select(claim => new
                {
                    claim.ClaimId,
                    claim.MemberId,
                    claim.ClaimAmount,
                    claim.ClaimStatus,
                    claim.HospitalName,
                    claim.ClaimDate
                })
                .ToListAsync();

            return claims;
        }

        public async Task<object> GetClaimStatusAsync(int claimId)
        {
            var claim = await _dbContext.Claims
                .AsNoTracking()
                .Where(claim => claim.ClaimId == claimId)
                .Select(claim => new
                {
                    claim.ClaimId,
                    claim.MemberId,
                    claim.ClaimAmount,
                    claim.ClaimStatus,
                    claim.HospitalName,
                    claim.ClaimDate
                })
                .SingleOrDefaultAsync();

            return (object?)claim ?? new
            {
                ClaimId = claimId,
                Message = "Claim not found"
            };
        }
    }
}
