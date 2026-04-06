using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
namespace PetShop.Services
{
    public class LoginAttemptService
    {
        private readonly PetShopDbContext _context;
        private const int MAX_FAILED_ATTEMPTS = 5;
        private const int LOCKOUT_MINUTES = 5;

        public LoginAttemptService(PetShopDbContext context)
        {
            _context = context;
        }

        private async Task<LoginAttempt> GetOrCreateAttempt(string email)
        {
            var attempt = await _context.LoginAttempts
                .FirstOrDefaultAsync(a => a.Email == email);
            if (attempt == null)
            {
                attempt = new LoginAttempt
                {
                    Email = email,
                    FailedAttempts = 0,
                    LastAttemptDate = DateTime.Now
                };
                _context.LoginAttempts.Add(attempt);
                await _context.SaveChangesAsync();
            }
            return attempt;
        }

        public async Task<bool> IsLockedOut(string email)
        {
            var attempt = await GetOrCreateAttempt(email);
            if (attempt.LockoutEnd.HasValue && attempt.LockoutEnd > DateTime.Now)
            {
                return true;
            }

            if(attempt.LockoutEnd.HasValue && attempt.LockoutEnd <= DateTime.Now)
            {
                await ResetAttempts(email);
            }
            return false;

        }

        public async Task<int?> GetRemainingLockoutSeconds(string email)
        {
            var attempt = await GetOrCreateAttempt(email);

            if (attempt.LockoutEnd.HasValue && attempt.LockoutEnd > DateTime.Now)
            {
                return (int)(attempt.LockoutEnd.Value - DateTime.Now).TotalSeconds;
            }
            return null;
        }

        public async Task<LoginResult> RecordFailedAttempt(string email)
        {
            var attempt = await GetOrCreateAttempt(email);

            attempt.FailedAttempts++;
            attempt.LastAttemptDate = DateTime.Now; 
            if (attempt.FailedAttempts >= MAX_FAILED_ATTEMPTS)
            {
                attempt.LockoutEnd = DateTime.Now.AddMinutes(LOCKOUT_MINUTES);

                await _context.SaveChangesAsync();

                return new LoginResult
                {
                    IsLockedOut = true,
                    RemainingSeconds = LOCKOUT_MINUTES * 60,
                    RemainingAttempts = 0
                };
            }
            await _context.SaveChangesAsync();
            return new LoginResult
            {
                IsLockedOut = false,
                RemainingSeconds = null,
                RemainingAttempts = MAX_FAILED_ATTEMPTS - attempt.FailedAttempts
            };
        }

        public async Task ResetAttempts(string email)
        {
            var attempt = await GetOrCreateAttempt(email);

            attempt.FailedAttempts = 0;
            attempt.LockoutEnd = null;
            attempt.LastAttemptDate = DateTime.Now;
            await _context.SaveChangesAsync();
        }
    }

    public class LoginResult
    {
        public bool IsLockedOut { get; set; }
        public int? RemainingSeconds { get; set; }
        public int? RemainingAttempts { get; set; }
    }
}