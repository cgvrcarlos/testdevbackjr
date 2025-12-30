using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using LoginAccessAPI.Data;
using LoginAccessAPI.Models;

namespace DataSeeder
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Cargador de Datos CSV ===\n");

            try
            {
                // 1) Leer configuración (appsettings.json) para obtener la cadena de conexión
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                    .Build();

                var connectionString = configuration.GetConnectionString("DefaultConnection");
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection' en appsettings.json.");

                // 2) Configurar EF Core
                var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlServer(connectionString)
                    .Options;

                // 3) Crear DbContext
                using var context = new ApplicationDbContext(options);

                // 4) Asegurar esquema actualizado por migraciones
                await context.Database.MigrateAsync();
                Console.WriteLine("✓ Migraciones aplicadas / BD lista\n");

                // 5) Carpeta CSV
                var csvFolder = Path.Combine(Directory.GetCurrentDirectory(), "CSV");
                if (!Directory.Exists(csvFolder))
                    throw new DirectoryNotFoundException($"No existe la carpeta CSV en: {csvFolder}");

                // 6) Cargar en orden por relaciones
                Console.WriteLine("Cargando ccRIACat_Areas.csv...");
                await LoadAreas(context, csvFolder);
                Console.WriteLine("✓ Áreas cargadas\n");

                Console.WriteLine("Cargando ccUsers.csv...");
                await LoadUsers(context, csvFolder);
                Console.WriteLine("✓ Usuarios cargados\n");

                Console.WriteLine("Cargando ccLogLogin.csv...");
                await LoadLogLogins(context, csvFolder);
                Console.WriteLine("✓ Registros de login cargados\n");

                Console.WriteLine("✓ ¡Proceso completado exitosamente!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ Error: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"Detalle: {ex.InnerException.Message}");
            }

            Console.WriteLine("\nPresiona cualquier tecla para salir...");
            Console.ReadKey();
        }

        private static CsvConfiguration CsvConfig() => new(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            Delimiter = ",",
            // Quita BOM y espacios de headers
            PrepareHeaderForMatch = args => (args.Header ?? "").Trim().Trim('\uFEFF'),
            // Para que no truene si hay columnas extra o falta alguna (útil si el CSV no es “perfecto”)
            HeaderValidated = null,
            MissingFieldFound = null,
            BadDataFound = null
        };

        // ---------------------------
        // Áreas
        // ---------------------------
        private static async Task LoadAreas(ApplicationDbContext context, string csvFolder)
        {
            var archivo = Path.Combine(csvFolder, "ccRIACat_Areas.csv");
            if (!File.Exists(archivo))
                throw new FileNotFoundException($"No se encontró el archivo: {archivo}");

            using var reader = new StreamReader(archivo, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            using var csv = new CsvReader(reader, CsvConfig());

            var areas = csv.GetRecords<CcRIACat_Area>().ToList();

            await context.Areas.AddRangeAsync(areas);
            await context.SaveChangesAsync();

            context.ChangeTracker.Clear();

            Console.WriteLine($"  → {areas.Count} áreas insertadas");
        }

        // ---------------------------
        // Usuarios
        // ---------------------------
        private static async Task LoadUsers(ApplicationDbContext context, string csvFolder)
        {
            var archivo = Path.Combine(csvFolder, "ccUsers.csv");
            if (!File.Exists(archivo))
                throw new FileNotFoundException($"No se encontró el archivo: {archivo}");

            using var reader = new StreamReader(archivo, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            using var csv = new CsvReader(reader, CsvConfig());

            var usuarios = csv.GetRecords<CcUser>().ToList();

            foreach (var u in usuarios)
                u.Area = null;

            await context.Users.AddRangeAsync(usuarios);
            await context.SaveChangesAsync();

            Console.WriteLine($"  → {usuarios.Count} usuarios insertados");
        }

        // ---------------------------
        // Log de logins
        // ---------------------------
        private static async Task LoadLogLogins(ApplicationDbContext context, string csvFolder)
        {
            var archivo = Path.Combine(csvFolder, "ccLogLogin.csv");
            if (!File.Exists(archivo))
                throw new FileNotFoundException($"No se encontró el archivo: {archivo}");

            using var reader = new StreamReader(archivo, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            using var csv = new CsvReader(reader, CsvConfig());

            // El CSV no trae "Id" (identity), por eso se lee a un DTO
            var registros = csv.GetRecords<CcLogLoginCsv>().ToList();

            var logins = registros.Select(r => new CcLogLogin
            {
                User_id = r.User_id,
                Extension = r.Extension,
                TipoMov = r.TipoMov,
                fecha = r.fecha
            }).ToList();

            await context.LogLogins.AddRangeAsync(logins);
            await context.SaveChangesAsync();

            Console.WriteLine($"  → {logins.Count} registros de login insertados");
        }

        // DTO para leer ccLogLogin.csv (sin campo Id)
        private sealed class CcLogLoginCsv
        {
            public int User_id { get; set; }
            public int Extension { get; set; }
            public int TipoMov { get; set; }
            public DateTime fecha { get; set; }
        }
    }
}

