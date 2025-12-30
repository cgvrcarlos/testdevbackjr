using Microsoft.EntityFrameworkCore;
using LoginAccessAPI.Data;
using LoginAccessAPI.DTOs;
using LoginAccessAPI.Models;

namespace LoginAccessAPI.Services
{
    public class LoginService : ILoginService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LoginService> _logger;

        public LoginService(ApplicationDbContext context, ILogger<LoginService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<LoginResponseDTO>> GetAllLoginsAsync()
        {
            return await _context.LogLogins
                .Include(l => l.User)
                    .ThenInclude(u => u!.Area)
                .Select(l => new LoginResponseDTO
                {
                    Id = l.Id,
                    User_id = l.User_id,
                    Login = l.User != null ? l.User.Login : null,
                    NombreCompleto = l.User != null 
                        ? $"{l.User.Nombres} {l.User.ApellidoPaterno ?? ""} {l.User.ApellidoMaterno ?? ""}".Trim()
                        : null,
                    AreaName = l.User != null && l.User.Area != null ? l.User.Area.AreaName : null,
                    Extension = l.Extension,
                    TipoMov = l.TipoMov,
                    fecha = l.fecha
                })
                .OrderByDescending(l => l.fecha)
                .ToListAsync();
        }

        public async Task<LoginResponseDTO?> GetLoginByIdAsync(int id)
        {
            var login = await _context.LogLogins
                .Include(l => l.User)
                    .ThenInclude(u => u!.Area)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (login == null)
                return null;

            return new LoginResponseDTO
            {
                Id = login.Id,
                User_id = login.User_id,
                Login = login.User?.Login,
                NombreCompleto = login.User != null 
                    ? $"{login.User.Nombres} {login.User.ApellidoPaterno ?? ""} {login.User.ApellidoMaterno ?? ""}".Trim()
                    : null,
                AreaName = login.User?.Area?.AreaName,
                Extension = login.Extension,
                TipoMov = login.TipoMov,
                fecha = login.fecha
            };
        }

        public async Task<LoginResponseDTO> CreateLoginAsync(LoginCreateDTO loginDto)
        {
            // Validación 1: Verificar que el usuario existe y está activo
            var user = await _context.Users
                .Include(u => u.Area)
                .FirstOrDefaultAsync(u => u.User_id == loginDto.User_id);

            if (user == null)
            {
                throw new InvalidOperationException(
                    $"El usuario con ID {loginDto.User_id} no existe en la tabla ccUsers");
            }

            if (user.Status != 1)
            {
                throw new InvalidOperationException(
                    $"El usuario con ID {loginDto.User_id} no está activo (Status = {user.Status})");
            }

            // Validación 2: Verificar que la fecha no sea futura
            var fechaRegistro = loginDto.fecha ?? DateTime.Now;
            if (fechaRegistro > DateTime.Now)
            {
                throw new InvalidOperationException(
                    "La fecha del registro no puede ser futura");
            }

            // Validación 3: Si es un login (TipoMov = 1), verificar que no haya un login sin logout
            if (loginDto.TipoMov == 1)
            {
                var lastLogin = await _context.LogLogins
                    .Where(l => l.User_id == loginDto.User_id)
                    .OrderByDescending(l => l.fecha)
                    .FirstOrDefaultAsync();

                if (lastLogin != null && lastLogin.TipoMov == 1)
                {
                    throw new InvalidOperationException(
                        $"El usuario '{user.Login}' (ID: {loginDto.User_id}) ya tiene un login activo desde {lastLogin.fecha:yyyy-MM-dd HH:mm:ss}. " +
                        $"Debe registrar un logout antes de hacer un nuevo login.");
                }
            }

            // Validación 4: Si es un logout (TipoMov = 0), verificar que haya un login previo
            if (loginDto.TipoMov == 0)
            {
                var lastLogin = await _context.LogLogins
                    .Where(l => l.User_id == loginDto.User_id)
                    .OrderByDescending(l => l.fecha)
                    .FirstOrDefaultAsync();

                if (lastLogin == null || lastLogin.TipoMov == 0)
                {
                    throw new InvalidOperationException(
                        $"No se puede registrar un logout para el usuario '{user.Login}' (ID: {loginDto.User_id}) " +
                        $"porque no hay un login activo.");
                }

                // Validar que el logout no sea anterior al último login
                if (fechaRegistro < lastLogin.fecha)
                {
                    throw new InvalidOperationException(
                        $"La fecha del logout ({fechaRegistro:yyyy-MM-dd HH:mm:ss}) no puede ser anterior " +
                        $"al último login ({lastLogin.fecha:yyyy-MM-dd HH:mm:ss})");
                }
            }

            // Crear el registro
            var login = new CcLogLogin
            {
                User_id = loginDto.User_id,
                Extension = loginDto.Extension,
                TipoMov = loginDto.TipoMov,
                fecha = fechaRegistro
            };

            _context.LogLogins.Add(login);
            await _context.SaveChangesAsync();

            // Actualizar LastLoginAttempt del usuario si es un login
            if (loginDto.TipoMov == 1)
            {
                user.LastLoginAttempt = fechaRegistro;
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation(
                "Registro creado: Usuario {Login} (ID: {UserId}), Extension {Extension}, TipoMov {TipoMov}, Fecha {Fecha}",
                user.Login, login.User_id, login.Extension, login.TipoMov, login.fecha);

            return await GetLoginByIdAsync(login.Id) 
                ?? throw new InvalidOperationException("Error al recuperar el registro creado");
        }

        public async Task<LoginResponseDTO?> UpdateLoginAsync(int id, LoginUpdateDTO loginDto)
        {
            var login = await _context.LogLogins
                .Include(l => l.User)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (login == null)
                return null;

            // Validación 1: Verificar que la fecha no sea futura
            if (loginDto.fecha > DateTime.Now)
            {
                throw new InvalidOperationException(
                    "La fecha del registro no puede ser futura");
            }

            // Validación 2: Si se cambia el TipoMov, verificar consistencia
            if (loginDto.TipoMov != login.TipoMov)
            {
                // Si se cambia de logout a login
                if (loginDto.TipoMov == 1 && login.TipoMov == 0)
                {
                    var laterLogin = await _context.LogLogins
                        .Where(l => l.User_id == login.User_id && 
                                   l.fecha > login.fecha && 
                                   l.TipoMov == 1 &&
                                   l.Id != id)
                        .AnyAsync();

                    if (laterLogin)
                    {
                        throw new InvalidOperationException(
                            "No se puede cambiar este logout a login porque ya existe un login posterior");
                    }
                }

                // Si se cambia de login a logout
                if (loginDto.TipoMov == 0 && login.TipoMov == 1)
                {
                    var laterLogout = await _context.LogLogins
                        .Where(l => l.User_id == login.User_id && 
                                   l.fecha > login.fecha && 
                                   l.TipoMov == 0 &&
                                   l.Id != id)
                        .AnyAsync();

                    if (laterLogout)
                    {
                        throw new InvalidOperationException(
                            "No se puede cambiar este login a logout porque ya existe un logout posterior");
                    }
                }
            }

            // Validación 3: Si se cambia la fecha, verificar orden cronológico
            if (loginDto.fecha != login.fecha)
            {
                // Buscar el registro anterior del mismo usuario
                var previousRecord = await _context.LogLogins
                    .Where(l => l.User_id == login.User_id && 
                               l.fecha < login.fecha &&
                               l.Id != id)
                    .OrderByDescending(l => l.fecha)
                    .FirstOrDefaultAsync();

                if (previousRecord != null && loginDto.fecha < previousRecord.fecha)
                {
                    throw new InvalidOperationException(
                        $"La nueva fecha ({loginDto.fecha:yyyy-MM-dd HH:mm:ss}) no puede ser anterior " +
                        $"al registro previo ({previousRecord.fecha:yyyy-MM-dd HH:mm:ss})");
                }

                // Buscar el registro posterior del mismo usuario
                var nextRecord = await _context.LogLogins
                    .Where(l => l.User_id == login.User_id && 
                               l.fecha > login.fecha &&
                               l.Id != id)
                    .OrderBy(l => l.fecha)
                    .FirstOrDefaultAsync();

                if (nextRecord != null && loginDto.fecha > nextRecord.fecha)
                {
                    throw new InvalidOperationException(
                        $"La nueva fecha ({loginDto.fecha:yyyy-MM-dd HH:mm:ss}) no puede ser posterior " +
                        $"al registro siguiente ({nextRecord.fecha:yyyy-MM-dd HH:mm:ss})");
                }
            }

            // Actualizar los campos
            login.Extension = loginDto.Extension;
            login.TipoMov = loginDto.TipoMov;
            login.fecha = loginDto.fecha;

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Registro actualizado: ID {Id}, Usuario {Login}, Extension {Extension}, TipoMov {TipoMov}",
                id, login.User?.Login, login.Extension, login.TipoMov);

            return await GetLoginByIdAsync(id);
        }

        public async Task<bool> DeleteLoginAsync(int id)
        {
            var login = await _context.LogLogins
                .Include(l => l.User)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (login == null)
                return false;

            _context.LogLogins.Remove(login);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Registro eliminado: ID {Id}, Usuario {Login}, TipoMov {TipoMov}",
                id, login.User?.Login, login.TipoMov);

            return true;
        }
    }
}
