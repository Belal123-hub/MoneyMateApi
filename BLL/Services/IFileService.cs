namespace BLL.Services
{
    /// <summary>
    /// Service interface for file operations
    /// </summary>
    public interface IFileService
    {
        /// <summary>
        /// Saves an uploaded file and returns the relative URL path
        /// </summary>
        Task<string> SaveFileAsync(Stream fileStream, string fileName, string folderPath, IEnumerable<string> allowedExtensions, long maxSizeInBytes);

        /// <summary>
        /// Deletes a file by its URL path
        /// </summary>
        Task DeleteFileAsync(string fileUrl, string folderPath);
    }
}



