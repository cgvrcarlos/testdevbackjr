using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using LoginAccessAPI.Data;
using LoginAccessAPI.DTOs;
using LoginAccessAPI.Models;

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
            var usuarios = await _context.Users
                .Include(u => u.Area)
                .Include(u => u.LogLogins)
                .Where(u => u.Status == 1) // Solo usuarios activos
                .ToListAsync();

            var workHoursData = new List<WorkHoursDTO>();

            foreach (var usuario in usuarios)
            {
                var totalHoras = CalcularTiempoTotalLogueado(usuario.LogLogins.ToList());

                workHoursData.Add(new WorkHoursDTO
                {
                    Login = usuario.Login,
                    NombreCompleto = $"{usuario.Nombres} {usuario.ApellidoPaterno ?? ""} {usuario.ApellidoMaterno ?? ""}".Trim(),
                    Area = usuario.Area?.AreaName ?? "Sin área",
                    TotalHorasTrabajadas = totalHoras
                });
            }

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

        /// <summary>
        /// Calcula el tiempo total logueado usando el algoritmo de reconstrucción de sesiones
        /// del Ejercicio 2. Este algoritmo maneja correctamente:
        /// - Logouts huérfanos (logout sin login previo)
        /// - Logins consecutivos (login sin logout intermedio)
        /// - Sesiones incompletas
        /// </summary>
        private double CalcularTiempoTotalLogueado(List<CcLogLogin> registros)
        {
            if (!registros.Any())
                return 0;

            var registrosOrdenados = registros.OrderBy(r => r.fecha).ToList();

            var eventosConSesion = new List<EventoConSesion>();
            int sessionId = 0;

            foreach (var registro in registrosOrdenados)
            {
                if (registro.TipoMov == 1)
                {
                    sessionId++;
                }

                eventosConSesion.Add(new EventoConSesion
                {
                    User_id = registro.User_id,
                    fecha = registro.fecha,
                    TipoMov = registro.TipoMov,
                    SessionId = sessionId
                });
            }

            var sesiones = eventosConSesion
                .Where(e => e.SessionId > 0)
                .GroupBy(e => e.SessionId)
                .Select(g => new
                {
                    SessionId = g.Key,
                    LoginTime = g.Where(e => e.TipoMov == 1).Select(e => e.fecha).FirstOrDefault(),
                    LogoutTime = g.Where(e => e.TipoMov == 0).Select(e => e.fecha).FirstOrDefault()
                })
                .ToList();

            double totalHoras = 0;

            foreach (var sesion in sesiones)
            {
                if (sesion.LoginTime != default(DateTime) &&
                    sesion.LogoutTime != default(DateTime) &&
                    sesion.LogoutTime > sesion.LoginTime)
                {
                    var duracion = (sesion.LogoutTime - sesion.LoginTime).TotalHours;
                    totalHoras += duracion;
                }
            }

            return Math.Round(totalHoras, 2);
        }

        /// <summary>
        /// Clase auxiliar para el cálculo de sesiones
        /// </summary>
        private class EventoConSesion
        {
            public int User_id { get; set; }
            public DateTime fecha { get; set; }
            public int TipoMov { get; set; }
            public int SessionId { get; set; }
        }
    }
}