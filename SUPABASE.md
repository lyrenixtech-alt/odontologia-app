# Base de datos (Supabase) – App de turnos del consultorio

Documento de contexto para trabajar en el proyecto **AppOdontologia** (.NET MAUI).
Consultorio odontológico CEIO – Franco Fernández. Un solo odontólogo, una PC y un celular.

## 1. Cómo se conecta la app

- **Sin login.** La app usa la clave pública (anon / publishable) de Supabase.
- **Las tablas están cerradas con RLS y SIN policies.** Desde afuera no se puede leer ni escribir directo.
  Todo pasa por **funciones SQL** (`security definer`) que se llaman por RPC.
- Llamada: `POST {Url}/rest/v1/rpc/{funcion}` con cuerpo JSON `{ "p_argumento": valor, ... }`.
- Encabezados: `apikey: {clave}`. Si la clave empieza con `eyJ` (clásica) también `Authorization: Bearer {clave}`.
  Si empieza con `sb_publishable_` va solo `apikey`.
- Clase del proyecto que lo hace: `Services/ApiService.cs` (`RpcAsync<T>(string funcion, object? args)`).
  Los nombres de las propiedades del objeto `args` deben ser IDÉNTICOS a los argumentos de la función SQL.
- La URL y la clave viven en `Services/SupabaseConfig.cs` (no van en este documento).
  Nunca usar la clave `service_role` en la app.

## 2. Tablas

```sql
create table paciente (
  id         bigint generated always as identity primary key,
  nombre     text not null,
  apellido   text not null,
  documento  text not null unique,          -- constraint: paciente_documento_key
  telefono   text,
  mail       text,
  created_at timestamptz not null default now()
);

create table turnos (
  id           bigint generated always as identity primary key,
  id_paciente  bigint not null references paciente(id),
  fecha        date not null,
  hora         time not null,
  activa       integer not null default 1 check (activa in (0, 1)),       -- 1 vigente, 0 cancelado
  recordatorio integer not null default 0 check (recordatorio in (0, 1)), -- 0 pendiente, 1 enviado
  created_at   timestamptz not null default now()
);

create unique index turnos_horario_unico on turnos (fecha, hora) where activa = 1;
create index turnos_fecha_idx    on turnos (fecha);
create index turnos_paciente_idx on turnos (id_paciente);

alter table paciente enable row level security;
alter table turnos   enable row level security;
-- sin policies a propósito
```

Verificado en la base: tipos de `turnos` (fecha `date`, hora `time`, activa/recordatorio `int4`) e índices
`paciente_documento_key`, `turnos_horario_unico`, `turnos_fecha_idx`, `turnos_paciente_idx`.

Extensión necesaria para buscar sin tildes: `create extension if not exists unaccent schema extensions;`

## 3. Funciones (todas se llaman por RPC)

| Función | Argumentos | Devuelve | Uso |
|---|---|---|---|
| `buscar_pacientes` | `p_texto text` | filas `(id, nombre, apellido, documento, telefono, mail)` | Buscador del registro. Un solo texto, busca en TODAS las columnas, ignora tildes y mayúsculas, mínimo 2 letras, `order by id asc`, máximo 5. |
| `listar_pacientes` | `p_texto text default ''` | igual que arriba | Pantalla Clientes. Sin texto lista todos (máx. 500), por id. |
| `guardar_paciente` | `p_id bigint, p_nombre, p_apellido, p_documento, p_telefono, p_mail` | `bigint` (id) | `p_id = null` crea, si no edita. |
| `crear_turno` | `p_id_paciente bigint, p_nombre, p_apellido, p_documento, p_telefono, p_mail, p_fecha date, p_hora time` | `bigint` (id del turno) | **Una sola llamada**: si `p_id_paciente` es null crea el paciente y después el turno, en una transacción (si el turno falla, no queda el paciente). |
| `actualizar_turno` | `p_id bigint, p_fecha date, p_hora time` | `void` | Reprograma un turno vigente y vuelve `recordatorio` a 0. |
| `listar_turnos` | `p_filtro text default 'proximos'` | filas `(id, id_paciente, fecha, hora, recordatorio, nombre, apellido, documento, telefono, mail, proximo boolean)` | `'proximos'` (más cercano primero), `'anteriores'` o `'todos'` (más reciente primero). Solo `activa = 1`. Compara con la hora de Argentina. |
| `resumen_turnos` | (ninguno) | una fila `(proximos, anteriores, todos)` bigint | Contadores de las pestañas. |
| `marcar_recordatorio` | `p_id bigint, p_enviado integer default 1` | `void` | Botón "Recordar". |
| `cancelar_turno` | `p_id bigint` | `void` | Baja lógica (`activa = 0`); libera el horario. SQL en `AppOdontologia/Claude outputs/cancelar_turno.sql`. |

Permisos: `revoke all ... from public` y `grant execute ... to anon, authenticated` en todas.
Si se agrega login más adelante: dejar solo `authenticated`.

Para ver qué funciones existen realmente en la base:

```sql
select proname, pg_get_function_arguments(oid) as args, prosecdef as security_definer
from pg_proc
where pronamespace = 'public'::regnamespace
order by proname;
```

### SQL de referencia (versión final)

```sql
create or replace function buscar_pacientes(p_texto text)
returns table (id bigint, nombre text, apellido text, documento text, telefono text, mail text)
language sql security definer set search_path = public, extensions as $$
  select p.id, p.nombre, p.apellido, p.documento, p.telefono, p.mail
  from paciente p
  where length(trim(p_texto)) >= 2
    and unaccent(lower(
          p.nombre || ' ' || p.apellido || ' ' || p.documento || ' ' ||
          coalesce(p.telefono, '') || ' ' || coalesce(p.mail, '')
        )) like '%' || unaccent(lower(trim(p_texto))) || '%'
  order by p.id asc
  limit 5;
$$;

create or replace function listar_pacientes(p_texto text default '')
returns table (id bigint, nombre text, apellido text, documento text, telefono text, mail text)
language sql security definer set search_path = public, extensions as $$
  select p.id, p.nombre, p.apellido, p.documento, p.telefono, p.mail
  from paciente p
  where length(trim(coalesce(p_texto, ''))) = 0
     or unaccent(lower(
          p.nombre || ' ' || p.apellido || ' ' || p.documento || ' ' ||
          coalesce(p.telefono, '') || ' ' || coalesce(p.mail, '')
        )) like '%' || unaccent(lower(trim(p_texto))) || '%'
  order by p.id asc
  limit 500;
$$;

create or replace function guardar_paciente(
  p_id bigint, p_nombre text, p_apellido text, p_documento text, p_telefono text, p_mail text
) returns bigint
language plpgsql security definer set search_path = public as $$
declare v_id bigint;
begin
  if p_id is null then
    insert into paciente (nombre, apellido, documento, telefono, mail)
    values (trim(p_nombre), trim(p_apellido), trim(p_documento),
            nullif(trim(p_telefono), ''), nullif(trim(p_mail), ''))
    returning id into v_id;
  else
    update paciente
       set nombre = trim(p_nombre), apellido = trim(p_apellido), documento = trim(p_documento),
           telefono = nullif(trim(p_telefono), ''), mail = nullif(trim(p_mail), '')
     where id = p_id
    returning id into v_id;
    if v_id is null then raise exception 'Paciente inexistente'; end if;
  end if;
  return v_id;
end $$;

create or replace function crear_turno(
  p_id_paciente bigint,
  p_nombre text, p_apellido text, p_documento text, p_telefono text, p_mail text,
  p_fecha date, p_hora time
) returns bigint
language plpgsql security definer set search_path = public as $$
declare
  v_paciente bigint := p_id_paciente;
  v_turno    bigint;
begin
  if v_paciente is null then
    insert into paciente (nombre, apellido, documento, telefono, mail)
    values (trim(p_nombre), trim(p_apellido), trim(p_documento),
            nullif(trim(p_telefono), ''), nullif(trim(p_mail), ''))
    returning id into v_paciente;
  end if;

  insert into turnos (id_paciente, fecha, hora)
  values (v_paciente, p_fecha, p_hora)
  returning id into v_turno;

  return v_turno;
end $$;

create or replace function actualizar_turno(p_id bigint, p_fecha date, p_hora time)
returns void
language plpgsql security definer set search_path = public as $$
begin
  update turnos set fecha = p_fecha, hora = p_hora, recordatorio = 0
   where id = p_id and activa = 1;
  if not found then raise exception 'Turno inexistente o cancelado'; end if;
end $$;

create or replace function listar_turnos(p_filtro text default 'proximos')
returns table (
  id bigint, id_paciente bigint, fecha date, hora time, recordatorio integer,
  nombre text, apellido text, documento text, telefono text, mail text, proximo boolean
)
language sql security definer set search_path = public as $$
  with ahora as (select (now() at time zone 'America/Argentina/Buenos_Aires') as t)
  select t.id, t.id_paciente, t.fecha, t.hora, t.recordatorio,
         p.nombre, p.apellido, p.documento, p.telefono, p.mail,
         ((t.fecha + t.hora) >= a.t) as proximo
  from turnos t
  join paciente p on p.id = t.id_paciente
  cross join ahora a
  where t.activa = 1
    and case lower(p_filtro)
          when 'proximos'   then (t.fecha + t.hora) >= a.t
          when 'anteriores' then (t.fecha + t.hora) <  a.t
          else true
        end
  order by case when lower(p_filtro) = 'proximos' then (t.fecha + t.hora) end asc,
           (t.fecha + t.hora) desc;
$$;

create or replace function resumen_turnos()
returns table (proximos bigint, anteriores bigint, todos bigint)
language sql security definer set search_path = public as $$
  select count(*) filter (where (t.fecha + t.hora) >= a.t),
         count(*) filter (where (t.fecha + t.hora) <  a.t),
         count(*)
  from turnos t
  cross join (select (now() at time zone 'America/Argentina/Buenos_Aires') as t) a
  where t.activa = 1;
$$;

create or replace function marcar_recordatorio(p_id bigint, p_enviado integer default 1)
returns void
language sql security definer set search_path = public as $$
  update turnos set recordatorio = case when p_enviado = 1 then 1 else 0 end where id = p_id;
$$;
```

Nota: si se cambia el TIPO DE RETORNO de una función existente, `create or replace` falla;
primero hay que hacer `drop function if exists nombre(tipos);`.

## 4. Errores que devuelve Supabase y cómo mostrarlos

El cuerpo del error es JSON con `message`, `details`, `code`.

| Caso | Cómo se reconoce | Mensaje sugerido |
|---|---|---|
| Horario ya ocupado | el texto contiene `turnos_horario_unico` (código 23505) | "Ese día y horario ya tiene un turno." |
| Documento repetido | contiene `paciente_documento_key` (23505) | "Ya existe un paciente con ese documento." |
| Clave inválida | HTTP 401 / "Invalid API key" | revisar `SupabaseConfig` |
| Función no encontrada | HTTP 404 / "Could not find the function" | nombre de función o de argumento (`p_...`) no coincide |
| Sin permiso | "permission denied for function" | faltan los `grant execute` |

## 5. Mapeo a C# (namespace `AppOdontologia`)

- Se deserializa con `PropertyNameCaseInsensitive = true` (`nombre` → `Nombre`).
- `id_paciente` necesita `[JsonPropertyName("id_paciente")]` (el guion bajo no lo cubre).
- `bigint` → `long`, `date` → `DateOnly`, `time` → `TimeOnly`, `integer` → `int`.
- Modelos: `Models/Paciente.cs` y `Models/Turno.cs` (uno por tabla).
  La lista de turnos usa `Models/TurnoLista.cs` (hereda de `Turno` y agrega los campos del paciente y `Proximo`,
  las columnas planas que devuelve `listar_turnos`) y `Models/ResumenTurnos.cs` para los contadores.
- `Services/ConsultorioService.cs` tiene un método por función SQL. Hoy: `BuscarPacientesAsync`, `CrearTurnoAsync`,
  `ListarTurnosAsync`, `ResumenTurnosAsync`, `ActualizarTurnoAsync`, `CancelarTurnoAsync`.
  Faltan `ListarPacientes`, `GuardarPaciente` y `MarcarRecordatorio`.

Ejemplo de llamada:

```csharp
var lista = await _api.RpcAsync<List<Paciente>>("buscar_pacientes", new { p_texto = "gonz" });

var idTurno = await _api.RpcAsync<long>("crear_turno", new {
    p_id_paciente = (long?)null,          // null => crea el paciente con los datos de abajo
    p_nombre = "María", p_apellido = "González", p_documento = "30123456",
    p_telefono = "221 555 0000", p_mail = "maria@mail.com",
    p_fecha = new DateOnly(2026, 11, 20), p_hora = new TimeOnly(9, 30)
});
```

## 6. Recordatorios (pendiente de armar)

- **Manual y gratis:** botón "Recordar" en la lista de turnos. Abre `https://wa.me/{numero}?text={mensaje}` y llama a
  `marcar_recordatorio`. El número se normaliza a formato `549` + código de área + número.
- **Automático por email, un día antes (opcional):** Edge Function `enviar-recordatorios`
  (código en `AppOdontologia/Claude outputs/index.ts`, envía por SMTP de Gmail) + `pg_cron`
  (`recordatorios_gmail.sql`, todos los días 13:00 UTC = 10:00 Argentina). Toma los turnos de mañana con
  `activa = 1`, `recordatorio = 0` y paciente con `mail`; marca `recordatorio = 1` solo si el envío salió bien.
  Secrets: `SMTP_USER`, `SMTP_PASS`, `CRON_SECRET` (el mismo valor va en el Vault como `cron_secret`).
  `recordatorios.sql` es la versión anterior con Resend, reemplazada por esta.
  Despliegue sin confirmar.

## 7. Seguridad (decisión tomada)

Se decidió **no usar login**. Consecuencia: la clave pública queda dentro de la app y cualquiera que la extraiga
puede llamar a las funciones (por ejemplo `listar_pacientes('')` devuelve todos los pacientes).
Mitigación actual: tablas cerradas con RLS, solo se entra por funciones. Si más adelante se agrega un usuario
único con Supabase Auth: cambiar los `grant` a `authenticated` y revocar `anon`.

## 8. Estado actual

- Base: tablas, índices y RLS verificados. Funciones entregadas como SQL (confirmar con la consulta de la sección 3,
  en especial `cancelar_turno`).
- App: la llamada a `buscar_pacientes` funciona de punta a punta desde la app en Windows.
- Hechos en la app: Registro (buscador, cliente nuevo, fecha/hora, guardar, editar y cancelar) y lista de turnos
  (pestañas con contadores). Windows arranca en la lista; Android, en el registro.
- Pendiente en la app: pantalla Clientes, menú y botón "Recordar".
