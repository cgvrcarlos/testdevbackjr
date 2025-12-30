# Sistema de Gestión de Acceso de Usuarios - LoginAccessAPI

Este proyecto fue desarrollado como parte de una prueba técnica para demostrar conocimientos en:

- Desarrollo de APIs RESTful con ASP.NET Core
- Uso de Entity Framework Core para acceso a datos
- Pruebas unitarias con xUnit
- Importación/exportación de datos con CSV

## Estructura del Proyecto

```
LoginAccessAPI/
├── LoginAccessAPI/           # Proyecto principal de la API
│   ├── Controllers/          # Controladores REST
│   ├── Services/             # Lógica de negocio
│   ├── Models/               # Modelos de datos (Entidades)
│   ├── DTOs/                 # Data Transfer Objects
│   ├── Data/                 # Contexto de base de datos
│   └── README.md             # Documentación de la API
├── DataSeeder/               # Aplicación de consola para importar CSV
│   ├── CSV/                  # Archivos CSV de datos
│   ├── Program.cs            # Lógica de importación
│   └── README.md             # Documentación del seeder
├── LoginAccessAPI.Tests/     # Proyecto de pruebas unitarias
│   ├── LoginServiceTests.cs  # Tests del servicio
│   └── README.md             # Documentación de tests
└── README.md                 # Este archivo
```

## Modelo de Datos

### Tablas Principales

**ccUsers** - Usuarios del sistema
- User_id (PK)
- Login, Nombres, ApellidoPaterno, ApellidoMaterno
- Password, TipoUser_id, Status
- IDArea (FK), fCreate, LastLoginAttempt

**ccLogLogin** - Registro de logins/logouts
- Id (PK, auto-generado)
- User_id (FK)
- Extension
- TipoMov (1=Login, 0=Logout)
- fecha

**ccRIACat_Areas** - Áreas de la empresa
- IDArea (PK)
- AreaName, StatusArea, CreateDate

## Instalación

1. **Clonar el repositorio**
   ```bash
   git clone <URL_DEL_REPOSITORIO>
   cd LoginAccessAPI
   ```

2. **Configurar la base de datos**
   
   Si usas Docker:
   ```bash
   docker run -e 'ACCEPT_EULA=Y' -e 'MSSQL_SA_PASSWORD=YourStrong!Passw0rd' \
     -p 1433:1433 --name sqlserver \
     -d mcr.microsoft.com/mssql/server:2019-latest
   ```

3. **Configurar cadena de conexión**
   
   Editar `LoginAccessAPI/appsettings.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost,1433;Database=testbackdev;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
     }
   }
   ```

4. **Ejecutar migraciones**
   ```bash
   cd LoginAccessAPI
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

5. **Cargar datos iniciales (opcional)**
   ```bash
   cd ../DataSeeder
   dotnet run
   ```

6. **Ejecutar la API**
   ```bash
   cd ../LoginAccessAPI
   dotnet run
   ```

7. **Abrir Swagger**
   ```
   https://localhost:7XXX/swagger
   ```

## Funcionalidades Implementadas

### Ejercicio 1: API RESTful (40 puntos) ✅

- ✅ **GET /api/logins** - Obtener todos los registros de login/logout
- ✅ **GET /api/logins/{id}** - Obtener un registro específico
- ✅ **POST /api/logins** - Registrar nuevo login/logout
- ✅ **PUT /api/logins/{id}** - Actualizar un registro
- ✅ **DELETE /api/logins/{id}** - Eliminar un registro

**Validaciones implementadas:**
- Usuario debe existir en ccUsers
- Usuario debe estar activo (Status = 1)
- No permitir login duplicado sin logout previo
- No permitir logout sin login previo
- Validación de fechas y consistencia temporal

### Ejercicio 2: Extracción de información (30 Puntos) ✅

Ver documentación en `Ejercicio2.md`

### Ejercicio 3: Exportación a CSV (30 puntos) ✅

- ✅ **GET /api/CsvExport/work-hours** - Generar CSV con horas trabajadas

**Datos incluidos:**
- Login del usuario
- Nombre completo
- Área
- Total de horas trabajadas (calculado)

### Pruebas Unitarias (Puntos Extra) ✅

- ✅ 13 tests unitarios con cobertura completa
- ✅ Tests de operaciones CRUD
- ✅ Tests de validaciones de negocio
- ✅ Uso de InMemory Database
