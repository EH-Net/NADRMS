namespace NADRMS.Services
{
    public interface IActivityLogService
    {
        Task LogAsync(string action, string details);
    }
}