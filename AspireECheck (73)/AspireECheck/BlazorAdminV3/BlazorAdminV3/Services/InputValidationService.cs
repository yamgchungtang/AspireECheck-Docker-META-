using System;
using System.Text.RegularExpressions;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// Provides input validation and sanitization
    /// </summary>
    public interface IInputValidationService
    {
        bool ValidateUsername(string username);
        bool ValidatePassword(string password);
        bool ValidateEmail(string email);
        string SanitizeInput(string input);
    }

    public class InputValidationService : IInputValidationService
    {
        /// <summary>
        /// Validates username format
        /// Allows: alphanumeric, underscore, dash
        /// Length: 1-25 characters
        /// </summary>
        public bool ValidateUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            // Only alphanumeric, underscore, dash
            if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_-]{1,25}$"))
                return false;

            return true;
        }

        /// <summary>
        /// Validates password strength
        /// Minimum 6 characters (can be increased)
        /// </summary>
        public bool ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return false;

            if (password.Length < 6)
                return false;

            if (password.Length > 128)
                return false;

            return true;
        }

        /// <summary>
        /// Validates email format
        /// </summary>
        public bool ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Sanitizes input by removing potentially dangerous characters
        /// </summary>
        public string SanitizeInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            // Remove control characters and null bytes
            input = Regex.Replace(input, @"[\x00-\x1F]", "");

            // Trim whitespace
            input = input.Trim();

            return input;
        }
    }
}
