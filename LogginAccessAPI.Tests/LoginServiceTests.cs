using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using LoginAccessAPI.Data;
using LoginAccessAPI.Services;
using LoginAccessAPI.Models;
using LoginAccessAPI.DTOs;

namespace LoginAccessAPI.Tests
{
    public class LoginServiceTests
    {
        // ============================================
        // MÉTODO AUXILIAR: Crear Base de Datos en Memoria
        // ============================================
        private ApplicationDbContext CrearContexto()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);

            var area = new CcRIACat_Area
            {
                IDArea = 1,
                AreaName = "Default",
                StatusArea = 1,
                CreateDate = DateTime.Now
            };

            var usuario = new CcUser
            {
                User_id = 1,
                Login = "testuser",
                Nombres = "Test",
                ApellidoPaterno = "User",
                ApellidoMaterno = "Demo",
                Password = "ABC123",
                TipoUser_id = 1,
                Status = 1,  // Activo
                fCreate = DateTime.Now,
                IDArea = 1
            };

            context.Areas.Add(area);
            context.Users.Add(usuario);
            context.SaveChanges();

            return context;
        }

        // ============================================
        // MÉTODO AUXILIAR: Crear el Servicio
        // ============================================
        private LoginService CrearServicio(ApplicationDbContext context)
        {
            var loggerMock = new Mock<ILogger<LoginService>>();
            
            return new LoginService(context, loggerMock.Object);
        }


        // ============================================
        // TEST 1: GET - Obtener todos los logins
        // ============================================
        [Fact]
        public async Task GetAllLogins_CuandoExistenRegistros_RetornaLista()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            context.LogLogins.Add(new CcLogLogin
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1,
                fecha = DateTime.Now
            });
            context.SaveChanges();

            // ACT
            var resultado = await service.GetAllLoginsAsync();

            // ASSERT
            Assert.NotNull(resultado);
            Assert.Single(resultado);
        }


        // ============================================
        // TEST 2: GET por ID - Login existente
        // ============================================
        [Fact]
        public async Task GetLoginById_CuandoExiste_RetornaLogin()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            var login = new CcLogLogin
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1,
                fecha = DateTime.Now
            };
            context.LogLogins.Add(login);
            context.SaveChanges();

            // ACT
            var resultado = await service.GetLoginByIdAsync(login.Id);

            // ASSERT
            Assert.NotNull(resultado);
            Assert.Equal(1, resultado.User_id);
            Assert.Equal(-8, resultado.Extension);
        }


        // ============================================
        // TEST 3: GET por ID - Login que no existe
        // ============================================
        [Fact]
        public async Task GetLoginById_CuandoNoExiste_RetornaNull()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);

            // ACT
            var resultado = await service.GetLoginByIdAsync(999);

            // ASSERT
            Assert.Null(resultado);
        }


        // ============================================
        // TEST 4: POST - Crear login exitosamente
        // ============================================
        [Fact]
        public async Task CreateLogin_ConDatosValidos_CreaLogin()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            var loginDto = new LoginCreateDTO
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1,
                fecha = DateTime.Now
            };

            // ACT
            var resultado = await service.CreateLoginAsync(loginDto);

            // ASSERT
            Assert.NotNull(resultado);
            Assert.Equal(1, resultado.User_id);
            Assert.Equal(-8, resultado.Extension);
            Assert.Equal(1, resultado.TipoMov);
            
            var enBD = await context.LogLogins.FirstOrDefaultAsync();
            Assert.NotNull(enBD);
        }


        // ============================================
        // TEST 5: POST - Usuario no existe
        // ============================================
        [Fact]
        public async Task CreateLogin_UsuarioNoExiste_LanzaExcepcion()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            var loginDto = new LoginCreateDTO
            {
                User_id = 999,  // Usuario que no existe
                Extension = -8,
                TipoMov = 1
            };

            // ACT & ASSERT
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateLoginAsync(loginDto)
            );
            
            Assert.Contains("no existe", exception.Message);
        }


        // ============================================
        // TEST 6: POST - Login duplicado (sin logout previo)
        // ============================================
        [Fact]
        public async Task CreateLogin_LoginDuplicado_LanzaExcepcion()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            // Primer login
            context.LogLogins.Add(new CcLogLogin
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1,  // Login
                fecha = DateTime.Now.AddMinutes(-10)
            });
            context.SaveChanges();

            // Intentar segundo login sin logout
            var segundoLogin = new LoginCreateDTO
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1  // Otro login
            };

            // ACT & ASSERT
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateLoginAsync(segundoLogin)
            );
            
            Assert.Contains("ya tiene un login activo", exception.Message);
        }


        // ============================================
        // TEST 7: POST - Logout sin login previo
        // ============================================
        [Fact]
        public async Task CreateLogin_LogoutSinLogin_LanzaExcepcion()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            var logoutDto = new LoginCreateDTO
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 0  // Logout sin login previo
            };

            // ACT & ASSERT
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateLoginAsync(logoutDto)
            );
            
            Assert.Contains("no hay un login activo", exception.Message);
        }


        // ============================================
        // TEST 8: POST - Logout válido después de login
        // ============================================
        [Fact]
        public async Task CreateLogin_LogoutDespuesDeLogin_Exitoso()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            // Crear login primero
            context.LogLogins.Add(new CcLogLogin
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1,  // Login
                fecha = DateTime.Now.AddMinutes(-10)
            });
            context.SaveChanges();

            // Crear logout
            var logoutDto = new LoginCreateDTO
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 0  // Logout
            };

            // ACT
            var resultado = await service.CreateLoginAsync(logoutDto);

            // ASSERT
            Assert.NotNull(resultado);
            Assert.Equal(0, resultado.TipoMov);
            Assert.Equal("Logout", resultado.TipoMovDescripcion);
        }


        // ============================================
        // TEST 9: POST - Usuario inactivo
        // ============================================
        [Fact]
        public async Task CreateLogin_UsuarioInactivo_LanzaExcepcion()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            // Crear usuario inactivo
            var usuarioInactivo = new CcUser
            {
                User_id = 2,
                Login = "inactivo",
                Nombres = "Usuario",
                ApellidoPaterno = "Inactivo",
                Password = "ABC",
                TipoUser_id = 1,
                Status = 0,  // Inactivo
                fCreate = DateTime.Now,
                IDArea = 1
            };
            context.Users.Add(usuarioInactivo);
            context.SaveChanges();

            var loginDto = new LoginCreateDTO
            {
                User_id = 2,
                Extension = -8,
                TipoMov = 1
            };

            // ACT & ASSERT
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateLoginAsync(loginDto)
            );
            
            Assert.Contains("no está activo", exception.Message);
        }


        // ============================================
        // TEST 10: PUT - Actualizar login existente
        // ============================================
        [Fact]
        public async Task UpdateLogin_LoginExistente_Actualiza()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            var login = new CcLogLogin
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1,
                fecha = DateTime.Now.AddHours(-1)
            };
            context.LogLogins.Add(login);
            context.SaveChanges();

            var updateDto = new LoginUpdateDTO
            {
                Extension = -15,  // Cambiar extensión
                TipoMov = 1,
                fecha = DateTime.Now.AddHours(-1)
            };

            // ACT
            var resultado = await service.UpdateLoginAsync(login.Id, updateDto);

            // ASSERT
            Assert.NotNull(resultado);
            Assert.Equal(-15, resultado.Extension);
        }


        // ============================================
        // TEST 11: PUT - Login que no existe
        // ============================================
        [Fact]
        public async Task UpdateLogin_LoginNoExiste_RetornaNull()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            var updateDto = new LoginUpdateDTO
            {
                Extension = -8,
                TipoMov = 1,
                fecha = DateTime.Now
            };

            // ACT
            var resultado = await service.UpdateLoginAsync(999, updateDto);

            // ASSERT
            Assert.Null(resultado);
        }


        // ============================================
        // TEST 12: DELETE - Eliminar login existente
        // ============================================
        [Fact]
        public async Task DeleteLogin_LoginExistente_Elimina()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);
            
            var login = new CcLogLogin
            {
                User_id = 1,
                Extension = -8,
                TipoMov = 1,
                fecha = DateTime.Now
            };
            context.LogLogins.Add(login);
            context.SaveChanges();

            // ACT
            var resultado = await service.DeleteLoginAsync(login.Id);

            // ASSERT
            Assert.True(resultado);
            
            // Verificar que se eliminó
            var eliminado = await context.LogLogins.FindAsync(login.Id);
            Assert.Null(eliminado);
        }


        // ============================================
        // TEST 13: DELETE - Login que no existe
        // ============================================
        [Fact]
        public async Task DeleteLogin_LoginNoExiste_RetornaFalse()
        {
            // ARRANGE
            var context = CrearContexto();
            var service = CrearServicio(context);

            // ACT
            var resultado = await service.DeleteLoginAsync(999);

            // ASSERT
            Assert.False(resultado);
        }
    }
}
