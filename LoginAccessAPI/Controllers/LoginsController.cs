using Microsoft.AspNetCore.Mvc;
using LoginAccessAPI.DTOs;
using LoginAccessAPI.Services;

namespace LoginAccessAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class LoginsController : ControllerBase
    {
        private readonly ILoginService _loginService;
        private readonly ILogger<LoginsController> _logger;

        public LoginsController(ILoginService loginService, ILogger<LoginsController> logger)
        {
            _loginService = loginService;
            _logger = logger;
        }

        /// <summary>
        /// Obtiene todos los registros de logins y logouts
        /// </summary>
        /// <returns>Lista de todos los registros de ccLogLogin</returns>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<LoginResponseDTO>>> GetAllLogins()
        {
            try
            {
                var logins = await _loginService.GetAllLoginsAsync();
                return Ok(new
                {
                    success = true,
                    count = logins.Count(),
                    data = logins
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los logins");
                return StatusCode(500, new 
                { 
                    success = false,
                    message = "Error interno del servidor",
                    detail = ex.Message 
                });
            }
        }

        /// <summary>
        /// Obtiene un registro específico por ID
        /// </summary>
        /// <param name="id">ID del registro</param>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<LoginResponseDTO>> GetLogin(int id)
        {
            try
            {
                var login = await _loginService.GetLoginByIdAsync(id);
                if (login == null)
                    return NotFound(new 
                    { 
                        success = false,
                        message = $"No se encontró el registro con ID {id}" 
                    });

                return Ok(new
                {
                    success = true,
                    data = login
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el login {Id}", id);
                return StatusCode(500, new 
                { 
                    success = false,
                    message = "Error interno del servidor",
                    detail = ex.Message 
                });
            }
        }

        /// <summary>
        /// Registra un nuevo login o logout
        /// </summary>
        /// <param name="loginDto">Datos del login/logout a registrar</param>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<LoginResponseDTO>> CreateLogin([FromBody] LoginCreateDTO loginDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    success = false,
                    message = "Datos inválidos",
                    errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                });

            try
            {
                var createdLogin = await _loginService.CreateLoginAsync(loginDto);
                return CreatedAtAction(
                    nameof(GetLogin),
                    new { id = createdLogin.Id },
                    new
                    {
                        success = true,
                        message = $"{createdLogin.TipoMovDescripcion} registrado exitosamente",
                        data = createdLogin
                    });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new 
                { 
                    success = false,
                    message = ex.Message 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el login");
                return StatusCode(500, new 
                { 
                    success = false,
                    message = "Error interno del servidor",
                    detail = ex.Message 
                });
            }
        }

        /// <summary>
        /// Actualiza un registro existente
        /// </summary>
        /// <param name="id">ID del registro a actualizar</param>
        /// <param name="loginDto">Nuevos datos del registro</param>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<LoginResponseDTO>> UpdateLogin(int id, [FromBody] LoginUpdateDTO loginDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    success = false,
                    message = "Datos inválidos",
                    errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                });

            try
            {
                var updatedLogin = await _loginService.UpdateLoginAsync(id, loginDto);
                if (updatedLogin == null)
                    return NotFound(new 
                    { 
                        success = false,
                        message = $"No se encontró el registro con ID {id}" 
                    });

                return Ok(new
                {
                    success = true,
                    message = "Registro actualizado exitosamente",
                    data = updatedLogin
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new 
                { 
                    success = false,
                    message = ex.Message 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el login {Id}", id);
                return StatusCode(500, new 
                { 
                    success = false,
                    message = "Error interno del servidor",
                    detail = ex.Message 
                });
            }
        }

        /// <summary>
        /// Elimina un registro
        /// </summary>
        /// <param name="id">ID del registro a eliminar</param>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteLogin(int id)
        {
            try
            {
                var deleted = await _loginService.DeleteLoginAsync(id);
                if (!deleted)
                    return NotFound(new 
                    { 
                        success = false,
                        message = $"No se encontró el registro con ID {id}" 
                    });

                return Ok(new
                {
                    success = true,
                    message = $"Registro con ID {id} eliminado exitosamente"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar el login {Id}", id);
                return StatusCode(500, new 
                { 
                    success = false,
                    message = "Error interno del servidor",
                    detail = ex.Message 
                });
            }
        }
    }
}
