using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using LoginAccessAPI.Data;
using LoginAccessAPI.DTOs;

namespace LoginAccessAPI.Services
{
    public class CsvExportService : ICsvExportService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CsvExportService> _logger;

        public CsvExportService(ApplicationDbContext context, ILogger<CsvExportService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<byte[]> GenerateWorkHoursCsvAsync()
        {
            // 1. Obtener todos los usuarios con sus datos relacionados
            var usuarios = await _context.Users
                .Include(u => u.Area)
                .Include(u => u.LogLogins)
                .Where(u => u.Status == 1) // Solo usuarios activos
                .ToListAsync();

            // 2. Calcular horas trabajadas por usuario
            var workHoursData = new List<WorkHoursDTO>();

            foreach (var usuario in usuarios)
            {
                // Ordenar logins por fecha
                var logins = usuario.LogLogins
                    .OrderBy(l => l.fecha)
                    .ToList();

                // Calcular total de horas
                double totalHoras = 0;
                DateTime? loginTime = null;

                foreach (var registro in logins)
                {
                    if (registro.TipoMov == 1) // Login
                    {
                        loginTime = registro.fecha;
                    }
                    else if (registro.TipoMov == 0 && loginTime.HasValue) // Logout
                    {
                        var horasTrabajadas = (registro.fecha - loginTime.Value).TotalHours;
                        totalHoras += horasTrabajadas;
                        loginTime = null; // Reset
                    }
                }

                // Crear registro para el CSV
                workHoursData.Add(new WorkHoursDTO
                {
                    Login = usuario.Login,
                    NombreCompleto = $"{usuario.Nombres} {usuario.ApellidoPaterno ?? ""} {usuario.ApellidoMaterno ?? ""}".Trim(),
                    Area = usuario.Area?.AreaName ?? "Sin área",
                    TotalHorasTrabajadas = Math.Round(totalHoras, 2)
                });
            }

            // 3. Generar el CSV en memoria
            using var memoryStream = new MemoryStream();
            using var streamWriter = new StreamWriter(memoryStream, Encoding.UTF8);
            using var csvWriter = new CsvWriter(streamWriter, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                Delimiter = ","
            });

            // Escribir los datos
            await csvWriter.WriteRecordsAsync(workHoursData);
            await streamWriter.FlushAsync();

            _logger.LogInformation("CSV generado con {Count} registros", workHoursData.Count);

            return memoryStream.ToArray();
        }
    }
}