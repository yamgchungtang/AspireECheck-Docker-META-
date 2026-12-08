using System;
using System.IO;
namespace NIAdminV1.Common
{
    /// <summary>
    /// absolute file path should not be in the arguments of a controller action
    /// </summary>
    public static class SafeFileAccess
    {
        private static readonly string BaseDirectory = Path.Combine(AppContext.BaseDirectory, "uploads");

        static SafeFileAccess()
        {
            // Ensure base directory exists
            if (!Directory.Exists(BaseDirectory))
            {
                Directory.CreateDirectory(BaseDirectory);
            }
        }

        public static string GetSafeFilePath(string filename)
        {
            if (string.IsNullOrWhiteSpace(filename))
                throw new ArgumentException("Filename is required.");

            if (Path.IsPathRooted(filename))
                throw new UnauthorizedAccessException("Absolute paths are not allowed.");

            if (filename.Contains(".."))
                throw new UnauthorizedAccessException("Path traversal attempt detected.");

            var combinedPath = Path.Combine(BaseDirectory, filename);
            var fullPath = Path.GetFullPath(combinedPath);

            if (!fullPath.StartsWith(BaseDirectory, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Attempted to access outside of allowed directory.");

            return fullPath;
        }

        public static string ReadSafeFile(string filename)
        {
            var safePath = GetSafeFilePath(filename);

            if (!File.Exists(safePath))
                throw new FileNotFoundException("The requested file does not exist.");

            return File.ReadAllText(safePath);
        }

        public static byte[] ReadSafeFileByte(string filename)
        {
            var safePath = GetSafeFilePath(filename);

            if (!File.Exists(safePath))
                throw new FileNotFoundException("The requested file does not exist.");

            return File.ReadAllBytes(safePath);
        }

        public static void SaveSafeFile(string filename, string content)
        {
            var safePath = GetSafeFilePath(filename);
            File.WriteAllText(safePath, content);
        }

        public static void SaveSafeFileByte(string filename, byte[] content)
        {
            var safePath = GetSafeFilePath(filename);
            File.WriteAllBytes(safePath, content);
        }
    }
}

