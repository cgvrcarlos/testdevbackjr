namespace LoginAccessAPI.DTOs
{
    public class WorkHoursDTO
    {
        public string Login { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public double TotalHorasTrabajadas { get; set; }
    }
}