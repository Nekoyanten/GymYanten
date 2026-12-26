# GymYanten

Una aplicación web para gimnasios: el entrenador arma rutinas, el cliente anota lo que levantó y ambos ven si hay avance.

![Tablero de progreso con la fuerza estimada, los kilos movidos por semana y las series por músculo](docs/capturas/portada.webp)

## Qué resuelve

En muchos gimnasios el progreso vive en un cuaderno o en la memoria. GymYanten lo convierte en datos: muestra si la fuerza sube, qué músculos se trabajan y quién dejó de venir.

## Qué puede hacer

**Cliente**
- Ve sus rutinas y anota cada sesión desde el celular, con lo que levantó la última vez al lado.
- Revisa su fuerza estimada, los kilos movidos por semana, su racha y sus mejores marcas.
- Corrige sesiones anteriores y descarga sus datos para Excel.

**Entrenador**
- Arma rutinas con ejercicios, series, repeticiones y descanso, y las asigna.
- Ve quién entrenó esta semana y quién lleva 14 días o más sin venir.
- Revisa el progreso de las personas que acompaña, y solo de ellas.

**Administración**
- Crea cuentas, cambia roles y desactiva accesos con efecto inmediato.
- Recupera ejercicios y rutinas archivados.

![Resumen del equipo con las sesiones por semana y las personas que dejaron de venir](docs/capturas/detalle.webp)

## Tecnologías

C# 12, ASP.NET Core 8 MVC, Entity Framework Core 8, SQL Server, ASP.NET Identity y xUnit. Las gráficas están hechas con SVG y JavaScript, sin librerías.

## Cómo ejecutarlo

### En Windows con Visual Studio o la terminal

Necesitas el [SDK de .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0) o uno posterior con el runtime de .NET 8, y SQL Server LocalDB, que viene con Visual Studio.

```bash
git clone https://github.com/Nekoyanten/GymYanten.git
cd GymYanten/src/GymYanten

# Las claves se guardan en tu usuario, fuera del proyecto
dotnet user-secrets set "Admin:Correo" "admin@example.com"
dotnet user-secrets set "Admin:Clave" "elige una frase larga"

# Opcional: datos inventados para probar
dotnet user-secrets set "Demo:Clave" "otra frase larga"

dotnet run --launch-profile http
```

Abre http://localhost:5092. La base de datos se crea sola.

### Con Docker

```bash
cp .env.example .env    # y cambia las claves
docker compose up
```

Abre http://localhost:8080.

### Cuentas de demostración

Todas usan la frase de `Demo:Clave`. Las personas y sus entrenamientos son inventados.

| Correo | Qué muestra |
|---|---|
| `diana@example.com` | Una clienta que avanza |
| `julian@example.com` | Un cliente estancado |
| `laura@example.com` | Una entrenadora con dos personas que dejaron de venir |

### Pruebas

```bash
dotnet test
```

Hay 40. Las de cálculo usan números que se pueden revisar a mano. Las demás abren la aplicación completa contra una base de SQL Server temporal. Usan LocalDB; para otro servidor, define `PRUEBAS_SQL` con la cadena de conexión.

## Cómo está organizado

```
src/GymYanten/
  Controllers/   Reciben la petición y deciden qué página mostrar
  Servicios/     Cálculos del progreso y reglas de quién ve qué
  Security/      Contraseñas e inicio de sesión
  Models/        Entidades, formularios y datos de cada página
  Data/          Base de datos, arranque y datos de demostración
  Views/ wwwroot/
pruebas/GymYanten.Pruebas/
```

## Decisiones y aprendizajes

Volví sobre la primera versión para revisarla como si fuera de otra persona. Esto encontré:

| Antes | Ahora |
|---|---|
| La contraseña de administración estaba en el código | Llega por `user-secrets` o variables de entorno |
| Un cliente podía borrar los registros de otro si cambiaba el número en la dirección | Una sola clase, `Acceso`, decide quién ve qué, y hay pruebas que lo intentan |
| Una cuenta desactivada podía seguir entrando | Se bloquea al entrar y se cierra la sesión que estuviera abierta |
| Cifrado de contraseñas propio | El de ASP.NET Identity. Las claves anteriores siguen sirviendo y se renuevan al entrar |
| Las rutinas eran solo un nombre y una descripción | Tienen ejercicios y personas asignadas. La migración conserva el historial |
| El tablero estaba vacío | Muestra tendencia, volumen, distribución y ausencias |

**Fuerza estimada en lugar de peso.** 60 kg × 8 y 65 kg × 5 no se pueden comparar directamente. La fórmula de Epley los lleva a la misma medida. Deja de ser confiable con muchas repeticiones, así que no se calcula después de 12.

**Los cálculos no tocan la base de datos.** `Estadisticas` recibe registros y devuelve números. Por eso se puede probar sin preparar nada.

**Archivar en lugar de borrar.** Si se elimina un ejercicio, el historial de quienes lo hicieron pierde sentido.

**Las gráficas nacen de una tabla.** Los datos están en la página como tabla y el JavaScript la dibuja. Quien usa lector de pantalla, o no tiene JavaScript, recibe la misma información.

**Qué haría distinto.** Empezaría por las pruebas de permisos. Los errores más graves no se veían al usar la aplicación con normalidad.

## Estado

Terminado como proyecto de portafolio. Le faltarían, para un gimnasio real, recuperar la contraseña por correo y confirmar la dirección al registrarse.

---
Nicolas Yantén · [Portafolio](https://nekoyanten.github.io)
De datos dispersos a algo con forma.
