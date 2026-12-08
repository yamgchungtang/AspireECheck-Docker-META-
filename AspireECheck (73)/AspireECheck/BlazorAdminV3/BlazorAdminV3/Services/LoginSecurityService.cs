using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// Provides rate limiting and brute-force protection for login attempts
    /// </summary>
    public interface ILoginSecurityService
    {
        Task<bool> IsLoginAttemptAllowed(string username, string ipAddress);
        Task RecordFailedAttempt(string username, string ipAddress);
        Task RecordSuccessfulLogin(string username, string ipAddress);
        Task<int> GetFailedAttemptCount(string username, string ipAddress);
    }

    public class LoginSecurityService : ILoginSecurityService
    {
        private readonly ILogger<LoginSecurityService> _logger;

        // In-memory rate limiter
        // Key: "username:ipaddress", Value: (failedCount, lockoutUntil, attempts)
        private static readonly ConcurrentDictionary<string, LoginAttemptInfo> 
            _rateLimitCache = new();

        // Configuration
        private const int MaxFailedAttempts = 5;
        private const int LockoutDurationSeconds = 900; // 15 minutes
        private const int FailedAttemptResetHours = 1;

        private class LoginAttemptInfo
        {
            public int FailedAttempts { get; set; }
            public DateTime LockedUntil { get; set; }
            public List<DateTime> AttemptTimes { get; set; } = new();
        }

        public LoginSecurityService(ILogger<LoginSecurityService> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Checks if login attempt is allowed based on rate limiting
        /// </summary>
        public async Task<bool> IsLoginAttemptAllowed(string username, string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(ipAddress))
                return false;

            string key = $"{username}:{ipAddress}";

            // Check in-memory cache
            if (_rateLimitCache.TryGetValue(key, out var cached))
            {
                // Check if still locked out
                if (cached.LockedUntil > DateTime.UtcNow)
                {
                    _logger.LogWarning($"Login attempt blocked for {username} from {ipAddress} - account locked");
                    return false;
                }

                // Clean up old attempts beyond 1 hour
                cached.AttemptTimes.RemoveAll(t => t < DateTime.UtcNow.AddHours(-FailedAttemptResetHours));

                // Count recent failures
                cached.FailedAttempts = cached.AttemptTimes.Count;

                if (cached.FailedAttempts >= MaxFailedAttempts)
                {
                    // Lock account
                    cached.LockedUntil = DateTime.UtcNow.AddSeconds(LockoutDurationSeconds);
                    _logger.LogWarning($"Login attempt blocked for {username} from {ipAddress} - too many failed attempts");
                    return false;
                }
            }

            return await Task.FromResult(true);
        }

        /// <summary>
        /// Records a failed login attempt
        /// </summary>
        public async Task RecordFailedAttempt(string username, string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(ipAddress))
                return;

            string key = $"{username}:{ipAddress}";

            _rateLimitCache.AddOrUpdate(key,
                new LoginAttemptInfo 
                { 
                    FailedAttempts = 1, 
                    AttemptTimes = new() { DateTime.UtcNow },
                    LockedUntil = DateTime.MinValue
                },
                (k, existing) =>
                {
                    existing.FailedAttempts++;
                    existing.AttemptTimes.Add(DateTime.UtcNow);
                    return existing;
                });

            _logger.LogInformation($"Failed login attempt recorded for {username} from {ipAddress}");
            await Task.CompletedTask;
        }

        /// <summary>
        /// Records a successful login attempt
        /// </summary>
        public async Task RecordSuccessfulLogin(string username, string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(ipAddress))
                return;

            string key = $"{username}:{ipAddress}";

            // Clear rate limit cache on successful login
            _rateLimitCache.TryRemove(key, out _);

            _logger.LogInformation($"Successful login recorded for {username} from {ipAddress}");
            await Task.CompletedTask;
        }

        /// <summary>
        /// Gets count of failed attempts for a user from an IP
        /// </summary>
        public async Task<int> GetFailedAttemptCount(string username, string ipAddress)
        {
            string key = $"{username}:{ipAddress}";

            if (_rateLimitCache.TryGetValue(key, out var cached))
            {
                // Clean up old attempts
                cached.AttemptTimes.RemoveAll(t => t < DateTime.UtcNow.AddHours(-1));
                return await Task.FromResult(cached.AttemptTimes.Count);
            }

            return await Task.FromResult(0);
        }
    }
}

