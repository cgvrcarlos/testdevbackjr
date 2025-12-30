using Microsoft.AspNetCore.Mvc;
using LoginAccessAPI.Services;

namespace LoginAccessAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CsvExportController : ControllerBase
    {
        private readonly ICsvExportService _csvExportService;
        private readonly ILogger<CsvExportController> _logger;

        public CsvExportController(ICsvExportService csvExportService, ILogger<CsvExportController> logger)
        {
            _csvExportService = csvExportService;
            _logger = logger;
        }

        /// <summary>
        /// Genera un archivo CSV con las horas trabajadas por usuario
        /// </summary>
        /// <returns>Archivo CSV descargable</returns>
        [HttpGet("work-hours")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GenerateWorkHoursCsv()
        {
            try
            {
                var csvBytes = await _csvExportService.GenerateWorkHoursCsvAsync();
                
                var fileName = $"horas_trabajadas_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                
                return File(csvBytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar el CSV");
                return StatusCode(500, new 
                { 
                    success = false,
                    message = "Error al generar el archivo CSV",
                    detail = ex.Message 
                });
            }
        }
    }
}
