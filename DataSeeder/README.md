# DataSeeder - Importador de Datos CSV

Lee archivos CSV y los inserta en las tablas de la base de datos:
- `ccRIACat_Areas.csv` → Tabla `ccRIACat_Areas`
- `ccUsers.csv` → Tabla `ccUsers`
- `ccLogLogin.csv` → Tabla `ccLogLogin`

---

## Cómo Usar

### 1. Preparar los Archivos CSV

Coloca tus archivos CSV en la carpeta `CSV/`:

```
DataSeeder/
├── CSV/
│   ├── ccRIACat_Areas.csv
│   ├── ccUsers.csv
│   └── ccLogLogin.csv
├── Program.cs
└── appsettings.json
```

### 2. Configurar la Conexión

Edita `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=CCenterRIA;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

### 3. Ejecutar

```bash
cd DataSeeder
dotnet run
```

### 4. Salida Esperada

```
=== Cargador de Datos CSV ===

✓ Base de datos lista

Cargando ccRIACat_Areas.csv...
  → 3 áreas existentes eliminadas
  → 3 áreas insertadas
✓ Áreas cargadas

Cargando ccUsers.csv...
  → 10 usuarios existentes eliminados
  → 10 usuarios insertados
✓ Usuarios cargados

Cargando ccLogLogin.csv...
  → 50 registros existentes eliminados
  → 50 registros de login insertados
✓ Registros de login cargados

✓ ¡Proceso completado exitosamente!

Presiona cualquier tecla para salir...
```

---

## Formato de los Archivos CSV

### **ccRIACat_Areas.csv**

```csv
IDArea,AreaName,StatusArea,CreateDate
1,Default,1,2021-09-03 17:32:30
2,Ventas,1,2022-01-15 10:00:00
3,Soporte,1,2022-02-20 14:30:00
```

**Campos:**
- `IDArea`: ID del área (numérico)
- `AreaName`: Nombre del área (texto)
- `StatusArea`: Estado (1=activo, 0=inactivo)
- `CreateDate`: Fecha de creación (formato: YYYY-MM-DD HH:MM:SS)

---

### **ccUsers.csv**

```csv
User_id,Login,Nombres,ApellidoPaterno,ApellidoMaterno,Password,TipoUser_id,Status,fCreate,IDArea,LastLoginAttempt
1,root,Application,administrator,,55BEA0B8D7682CEB26F9140FAF9A69CD,2,1,2009-06-19 17:46:00,1,2024-10-03 13:28:50
2,juan,Juan,Pérez,García,ABC123,1,1,2020-01-01 00:00:00,1,
```

**Campos:**
- `User_id`: ID del usuario
- `Login`: Nombre de usuario
- `Nombres`: Nombre(s)
- `ApellidoPaterno`: Apellido paterno
- `ApellidoMaterno`: Apellido materno (puede estar vacío)
- `Password`: Contraseña (hash MD5)
- `TipoUser_id`: Tipo de usuario
- `Status`: Estado (1=activo, 0=inactivo)
- `fCreate`: Fecha de creación
- `IDArea`: ID del área (debe existir en ccRIACat_Areas)
- `LastLoginAttempt`: Último intento de login (puede estar vacío)

---

### **ccLogLogin.csv**

```csv
User_id,Extension,TipoMov,fecha
1,-8,1,2023-01-05 18:02:44
1,-8,0,2023-01-05 22:15:30
2,-5,1,2023-01-06 09:00:00
```

**Campos:**
- `User_id`: ID del usuario (debe existir en ccUsers)
- `Extension`: Extensión telefónica (puede ser negativa)
- `TipoMov`: Tipo de movimiento (1=Login, 0=Logout)
- `fecha`: Fecha y hora del registro

**Nota:** NO incluyas la columna `Id` ya que se genera automáticamente.

---

## 🔧 Dependencias

```xml
<PackageReference Include="CsvHelper" Version="30.0.1" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Configuration" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="8.0.0" />
```

---

## Advertencias Importantes

1. **Este programa ELIMINA todos los datos existentes** antes de insertar
2. Solo ejecuta esto en bases de datos de desarrollo/prueba
3. Asegúrate de tener respaldos antes de ejecutar en datos importantes
4. Los archivos CSV deben tener exactamente los nombres especificados
5. Las columnas deben coincidir exactamente con los nombres de las propiedades