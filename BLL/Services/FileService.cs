using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace BLL.Services
{
    /// <summary>
    /// Service for handling file operations (upload, delete)
    /// </summary>
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _environment;

        public FileService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        /// <summary>
        /// Saves an uploaded file and returns the relative URL path
        /// </summary>
        public async Task<string> SaveFileAsync(Stream fileStream, string fileName, string folderPath, IEnumerable<string> allowedExtensions, long maxSizeInBytes)
        {
            // Validate file extension
            var fileExtension = Path.GetExtension(fileName).ToLowerInvariant().TrimStart('.');
            if (!allowedExtensions.Contains(fileExtension, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"File extension '{fileExtension}' is not allowed. Allowed extensions: {string.Join(", ", allowedExtensions)}");
            }

            // Validate file size
            if (fileStream.Length > maxSizeInBytes)
            {
                throw new ArgumentException($"File size exceeds maximum allowed size of {maxSizeInBytes / (1024 * 1024)}MB");
            }

            // Generate unique filename
            var uniqueFileName = $"{Guid.NewGuid()}.{fileExtension}";
            var uploadsFolder = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, folderPath.TrimStart('/').TrimStart('\\'));
            
            // Ensure directory exists
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            // Save file
            using (var fileStreamToSave = new FileStream(filePath, FileMode.Create))
            {
                await fileStream.CopyToAsync(fileStreamToSave);
            }

            // Return relative URL path
            return $"/{folderPath.TrimStart('/').TrimStart('\\').Replace('\\', '/')}/{uniqueFileName}";
        }

        /// <summary>
        /// Deletes a file by its URL path
        /// </summary>
        public async Task DeleteFileAsync(string fileUrl, string folderPath)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
            {
                return;
            }

            try
            {
                var fileName = Path.GetFileName(fileUrl);
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    return;
                }

                var uploadsFolder = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, folderPath.TrimStart('/').TrimStart('\\'));
                var filePath = Path.Combine(uploadsFolder, fileName);

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch (Exception)
            {
                // Log error but don't throw - file deletion failure shouldn't break the flow
                // In production, you might want to log this
            }

            await Task.CompletedTask;
        }
    }
}



