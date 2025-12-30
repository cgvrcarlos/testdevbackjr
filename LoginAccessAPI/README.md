# LoginAccessAPI - Documentación de la API

API RESTful para gestión de acceso de usuarios (logins/logouts) en un sistema de call center.

---

## Endpoints Disponibles

### **1. Gestión de Logins/Logouts**

#### **GET /api/logins**
Obtiene todos los registros de login y logout.

**Respuesta:**
```json
{
  "success": true,
  "count": 10,
  "data": [
    {
      "id": 1,
      "user_id": 1,
      "login": "root",
      "nombreCompleto": "Application administrator",
      "areaName": "Default",
      "extension": -8,
      "tipoMov": 1,
      "tipoMovDescripcion": "Login",
      "fecha": "2024-12-30T10:30:00"
    }
  ]
}
```

---

#### **GET /api/logins/{id}**
Obtiene un registro específico por ID.

**Parámetros:**
- `id` (int): ID del registro

**Respuesta 200 OK:**
```json
{
  "success": true,
  "data": {
    "id": 1,
    "user_id": 1,
    "login": "root",
    "nombreCompleto": "Application administrator",
    "areaName": "Default",
    "extension": -8,
    "tipoMov": 1,
    "tipoMovDescripcion": "Login",
    "fecha": "2024-12-30T10:30:00"
  }
}
```

**Respuesta 404 Not Found:**
```json
{
  "success": false,
  "message": "No se encontró el registro con ID 999"
}
```

---

#### **POST /api/logins**
Registra un nuevo login o logout.

**Body:**
```json
{
  "user_id": 1,
  "extension": -8,
  "tipoMov": 1,
  "fecha": "2024-12-30T10:30:00"
}
```

**Campos:**
- `user_id` (int, requerido): ID del usuario
- `extension` (int, requerido): Extensión telefónica (puede ser negativa)
- `tipoMov` (int, requerido): 1 = Login, 0 = Logout
- `fecha` (datetime, opcional): Si no se proporciona, usa fecha/hora actual

**Respuesta 201 Created:**
```json
{
  "success": true,
  "message": "Login registrado exitosamente",
  "data": {
    "id": 15,
    "user_id": 1,
    "login": "root",
    "nombreCompleto": "Application administrator",
    "areaName": "Default",
    "extension": -8,
    "tipoMov": 1,
    "tipoMovDescripcion": "Login",
    "fecha": "2024-12-30T10:30:00"
  }
}
```

**Respuesta 400 Bad Request (Usuario no existe):**
```json
{
  "success": false,
  "message": "El usuario con ID 999 no existe en la tabla ccUsers"
}
```

**Respuesta 400 Bad Request (Login duplicado):**
```json
{
  "success": false,
  "message": "El usuario 'root' (ID: 1) ya tiene un login activo desde 2024-12-30 08:00:00. Debe registrar un logout antes de hacer un nuevo login."
}
```

---

#### **PUT /api/logins/{id}**
Actualiza un registro existente.

**Parámetros:**
- `id` (int): ID del registro a actualizar

**Body:**
```json
{
  "extension": -10,
  "tipoMov": 1,
  "fecha": "2024-12-30T10:30:00"
}
```

**Campos:**
- `extension` (int, requerido): Nueva extensión
- `tipoMov` (int, requerido): Nuevo tipo de movimiento
- `fecha` (datetime, requerido): Nueva fecha

**Respuesta 200 OK:**
```json
{
  "success": true,
  "message": "Registro actualizado exitosamente",
  "data": {
    "id": 1,
    "user_id": 1,
    "extension": -10,
    "tipoMov": 1,
    "fecha": "2024-12-30T10:30:00"
  }
}
```

---

#### **DELETE /api/logins/{id}**
Elimina un registro.

**Parámetros:**
- `id` (int): ID del registro a eliminar

**Respuesta 200 OK:**
```json
{
  "success": true,
  "message": "Registro con ID 1 eliminado exitosamente"
}
```

**Respuesta 404 Not Found:**
```json
{
  "success": false,
  "message": "No se encontró el registro con ID 999"
}
```

---

### **2. Exportación de Datos**

#### **GET /api/CsvExport/work-hours**
Genera y descarga un archivo CSV con las horas trabajadas por usuario.

**Respuesta:**
- Tipo: `text/csv`
- Archivo descargable: `horas_trabajadas_YYYYMMDD_HHMMSS.csv`

**Contenido del CSV:**
```csv
Login,NombreCompleto,Area,TotalHorasTrabajadas
root,Application administrator,Default,8.50
juan,Juan Pérez García,Ventas,7.25
maria,Maria Lopez Sanchez,Soporte,9.00
```

**Cálculo de horas:**
- Solo se cuentan pares completos de login-logout
- Se suma el tiempo transcurrido entre cada login y su logout correspondiente
- Las horas se muestran con 2 decimales

---

## Validaciones Implementadas

### **Validaciones de POST /api/logins**

1. **Usuario debe existir**
   - Verifica que `user_id` exista en la tabla `ccUsers`
   - Error: "El usuario con ID X no existe en la tabla ccUsers"

2. **Usuario debe estar activo**
   - Verifica que `Status = 1` en `ccUsers`
   - Error: "El usuario con ID X no está activo (Status = 0)"

3. **No permitir login duplicado**
   - Si `TipoMov = 1` (login), verifica que no haya otro login activo
   - Error: "El usuario 'X' ya tiene un login activo desde FECHA"

4. **No permitir logout sin login**
   - Si `TipoMov = 0` (logout), verifica que haya un login previo
   - Error: "No se puede registrar un logout porque no hay un login activo"

5. **Validar orden cronológico**
   - El logout debe ser posterior al login
   - Error: "La fecha del logout no puede ser anterior al último login"

6. **Fecha no futura**
   - La fecha no puede ser mayor a la fecha/hora actual
   - Error: "La fecha del registro no puede ser futura"

---

## Códigos de Estado HTTP

| Código | Descripción |
|--------|-------------|
| 200 OK | Operación exitosa (GET, PUT, DELETE) |
| 201 Created | Recurso creado exitosamente (POST) |
| 400 Bad Request | Datos inválidos o validación fallida |
| 404 Not Found | Recurso no encontrado |
| 500 Internal Server Error | Error del servidor |

---

## Ejemplos de Uso

### **Usando curl**

**Obtener todos los logins:**
```bash
curl -X GET "https://localhost:7001/api/logins"
```

**Crear un login:**
```bash
curl -X POST "https://localhost:7001/api/logins" \
  -H "Content-Type: application/json" \
  -d '{
    "user_id": 1,
    "extension": -8,
    "tipoMov": 1
  }'
```

**Actualizar un registro:**
```bash
curl -X PUT "https://localhost:7001/api/logins/1" \
  -H "Content-Type: application/json" \
  -d '{
    "extension": -10,
    "tipoMov": 1,
    "fecha": "2024-12-30T10:30:00"
  }'
```

**Eliminar un registro:**
```bash
curl -X DELETE "https://localhost:7001/api/logins/1"
```

**Descargar CSV:**
```bash
curl -X GET "https://localhost:7001/api/CsvExport/work-hours" \
  -o horas_trabajadas.csv
```

---

### **Usando Postman**

1. Importar la colección desde Swagger:
   - Abrir `https://localhost:7001/swagger/v1/swagger.json`
   - En Postman: Import → Link → Pegar URL

2. O crear requests manualmente con los ejemplos de arriba

---

## Arquitectura

```
Controllers/
├── LoginsController.cs      # Endpoints CRUD de logins
└── CsvExportController.cs   # Endpoint de exportación

Services/
├── LoginService.cs          # Lógica de negocio de logins
├── CsvExportService.cs      # Lógica de exportación
└── Interfaces/
    ├── ILoginService.cs
    └── ICsvExportService.cs

Models/
├── CcUser.cs               # Entidad de usuarios
├── CcLogLogin.cs           # Entidad de logins/logouts
└── CcRIACat_Area.cs        # Entidad de áreas

DTOs/
├── LoginCreateDTO.cs       # DTO para crear login
├── LoginUpdateDTO.cs       # DTO para actualizar login
├── LoginResponseDTO.cs     # DTO de respuesta
└── WorkHoursDTO.cs         # DTO para CSV de horas

Data/
└── ApplicationDbContext.cs  # Contexto de EF Core
```

---

## Configuración

### **appsettings.json**

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=CCenterRIA;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

---

## Ejecutar la API

```bash
# Desarrollo (con recarga automática)
dotnet watch run

# Producción
dotnet run

# Especificar puerto
dotnet run --urls "https://localhost:5001"
```

---

## Dependencias

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="8.0.0" />
<PackageReference Include="CsvHelper" Version="30.0.1" />
<PackageReference Include="Swashbuckle.AspNetCore" Version="6.5.0" />
```

