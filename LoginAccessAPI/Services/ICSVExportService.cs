namespace LoginAccessAPI.Services
{
    public interface ICsvExportService
    {
        Task<byte[]> GenerateWorkHoursCsvAsync();
    }
}