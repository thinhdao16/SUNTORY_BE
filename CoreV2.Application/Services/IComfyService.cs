namespace CoreV2.Application.Services
{
    public interface IComfyService
    {
        // Generate Image   
        Task<string> GenerateImageAsync(string prompt);
    }
}