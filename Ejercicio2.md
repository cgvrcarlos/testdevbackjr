# Análisis y Cálculo de Tiempo de Sesión a partir de Logs de Login/Logout

## Descripción del problema

Se cuenta con la tabla ccLogLogin que registra eventos de acceso de usuarios a un sistema.
Cada registro contiene:

* `User_id`: identificador del usuario
* `fecha`: fecha y hora del evento
* `TipoMov`:

  * `1` → Login
  * `0` → Logout

El objetivo es calcular, entre otros puntos:

1. El usuario que **más tiempo total** estuvo logueado.
2. El usuario que **menos tiempo total** estuvo logueado.
3. El **promedio de tiempo de sesión por mes**.
4. Mostrar los resultados en formato:

   ```
   Días, Horas, Minutos, Segundos
   ```

---

## Análisis inicial de los datos

### 1. Orden del archivo CSV

* El archivo **sí está ordenado cronológicamente por fecha** a nivel global.
* **No está ordenado por usuario**, es decir, los eventos de distintos usuarios están intercalados.

Esto es normal en logs reales, pero implica que **no se puede asumir una secuencia perfecta por usuario**.

---

### 2. Análisis por usuario

Al filtrar los eventos por usuario y ordenarlos por fecha, se observan tres casos:

#### ✔ Caso ideal (ej. Usuario 70)

* Los eventos alternan correctamente:

  ```
  login → logout → login → logout → ...
  ```
* Número de logins = número de logouts.
* En estos casos, métodos simples funcionan correctamente.

#### ❌ Caso problemático (ej. Usuario 92)

* El primer evento es un **logout sin login previo**:

  ```
  logout → login → logout → login → ...
  ```
* Esto genera un **logout huérfano**.
* Aunque después los eventos alternan, este primer logout **desfase cualquier emparejamiento por posición**.

---

## Problema con el método `ROW_NUMBER()`

Un enfoque común es:

* Numerar logins y logouts por usuario usando `ROW_NUMBER()`.
* Emparejar login #n con logout #n.

Este método **falla cuando**:

* Hay logouts sin login previo.
* Hay logins consecutivos.
* El número de logins ≠ número de logouts.

En el caso del usuario 92, el logout inicial provoca que:

* El login #1 se empareje con un logout anterior.
* Todas las sesiones queden mal reconstruidas.
* El tiempo total calculado sea incorrecto.

---

## Enfoque adoptado

### Idea clave

> **Cada login inicia una nueva sesión.**
> Los logouts antes del primer login deben ignorarse.

Para lograr esto se construyó un **identificador de sesión (`SessionId`)** usando un conteo acumulado de logins.

---

## Reconstrucción de sesiones

### Paso 1: Crear `SessionId`

Se asigna un número de sesión acumulando los logins:

```sql
SUM(CASE WHEN TipoMov = 1 THEN 1 ELSE 0 END)
OVER (PARTITION BY User_id ORDER BY fecha ROWS UNBOUNDED PRECEDING) AS SessionId
```

Resultado:

* `SessionId = 0` → eventos antes del primer login (basura).
* `SessionId ≥ 1` → sesiones reales.

Esto evita que logouts huérfanos afecten el cálculo.

---

### Paso 2: Construir la tabla de sesiones

Para cada `(User_id, SessionId)` se obtiene:

* `LoginTime` → primera fecha con `TipoMov = 1`
* `LogoutTime` → primera fecha con `TipoMov = 0`

```sql
MIN(CASE WHEN TipoMov = 1 THEN fecha END) AS LoginTime,
MIN(CASE WHEN TipoMov = 0 THEN fecha END) AS LogoutTime
```

Cada fila representa **una sesión reconstruida**.

---

### Paso 3: Filtrar sesiones válidas

Solo se consideran sesiones que cumplen:

* `SessionId > 0`
* `LoginTime IS NOT NULL`
* `LogoutTime IS NOT NULL`
* `LogoutTime > LoginTime`

Esto elimina:

* Logouts huérfanos
* Sesiones incompletas
* Registros inconsistentes

---

### Paso 4: Calcular duración por sesión

La duración se calcula en **segundos**:

```sql
DATEDIFF(SECOND, LoginTime, LogoutTime) AS DuracionSeg
```

Trabajar en segundos:

* Evita errores con tipos `datetime`.
* Facilita la conversión posterior.

---

### Paso 5: Agregar por usuario

Se suman todas las duraciones por usuario:

```sql
SUM(DuracionSeg) AS TotalSeg
```

---

## Conversión a Días / Horas / Minutos / Segundos

A partir del total en segundos:

* 1 día = 86400 s
* 1 hora = 3600 s
* 1 minuto = 60 s

```sql
TotalSeg / 86400                       → días
(TotalSeg % 86400) / 3600              → horas
(TotalSeg % 3600) / 60                 → minutos
TotalSeg % 60                          → segundos
```

---

## Resultado final

El usuario con **mayor tiempo total logueado** se obtiene ordenando los totales descendentes:

```sql
ORDER BY TotalSeg DESC
```

El resultado final se presenta en formato legible:

```
X días, Y horas, Z minutos, W segundos
```

### QUERY BASE (reconstrucción de sesiones)

> Este bloque está **incluido en todos los queries**.

```sql
WITH E AS (
    SELECT
        User_id,
        fecha,
        TipoMov,
        SUM(CASE WHEN TipoMov = 1 THEN 1 ELSE 0 END)
          OVER (PARTITION BY User_id ORDER BY fecha ROWS UNBOUNDED PRECEDING) AS SessionId
    FROM dbo.ccLogLogin
),
Sesiones AS (
    SELECT
        User_id,
        SessionId,
        MIN(CASE WHEN TipoMov = 1 THEN fecha END) AS LoginTime,
        MIN(CASE WHEN TipoMov = 0 THEN fecha END) AS LogoutTime
    FROM E
    GROUP BY User_id, SessionId
),
Duraciones AS (
    SELECT
        User_id,
        LoginTime,
        LogoutTime,
        DATEDIFF(SECOND, LoginTime, LogoutTime) AS DuracionSeg
    FROM Sesiones
    WHERE SessionId > 0
      AND LoginTime IS NOT NULL
      AND LogoutTime IS NOT NULL
      AND LogoutTime > LoginTime
)
```

---

### Usuario que **MÁS tiempo** estuvo logueado

```sql
WITH E AS (...),
Sesiones AS (...),
Duraciones AS (...),
Totales AS (
    SELECT
        User_id,
        SUM(CAST(DuracionSeg AS BIGINT)) AS TotalSeg
    FROM Duraciones
    GROUP BY User_id
)
SELECT TOP (1)
    User_id,
    CONCAT(
        TotalSeg / 86400, ' días, ',
        (TotalSeg % 86400) / 3600, ' horas, ',
        (TotalSeg % 3600) / 60, ' minutos, ',
        TotalSeg % 60, ' segundos'
    ) AS TiempoTotalLogueado
FROM Totales
ORDER BY TotalSeg DESC;
```

---

### Usuario que **MENOS tiempo** estuvo logueado

```sql
WITH E AS (...),
Sesiones AS (...),
Duraciones AS (...),
Totales AS (
    SELECT
        User_id,
        SUM(CAST(DuracionSeg AS BIGINT)) AS TotalSeg
    FROM Duraciones
    GROUP BY User_id
)
SELECT TOP (1)
    User_id,
    CONCAT(
        TotalSeg / 86400, ' días, ',
        (TotalSeg % 86400) / 3600, ' horas, ',
        (TotalSeg % 3600) / 60, ' minutos, ',
        TotalSeg % 60, ' segundos'
    ) AS TiempoTotalLogueado
FROM Totales
ORDER BY TotalSeg ASC;
```

---

### Promedio de tiempo de sesión **por mes y por usuario**

```sql
WITH E AS (...),
Sesiones AS (...),
Duraciones AS (...),
Mensual AS (
    SELECT
        User_id,
        DATEFROMPARTS(YEAR(LoginTime), MONTH(LoginTime), 1) AS Mes,
        AVG(CAST(DuracionSeg AS BIGINT)) AS PromedioSeg
    FROM Duraciones
    GROUP BY
        User_id,
        DATEFROMPARTS(YEAR(LoginTime), MONTH(LoginTime), 1)
)
SELECT
    User_id,
    Mes,
    CONCAT(
        PromedioSeg / 86400, ' días, ',
        (PromedioSeg % 86400) / 3600, ' horas, ',
        (PromedioSeg % 3600) / 60, ' minutos, ',
        PromedioSeg % 60, ' segundos'
    ) AS PromedioTiempoLogueado
FROM Mensual
ORDER BY User_id, Mes;
```
