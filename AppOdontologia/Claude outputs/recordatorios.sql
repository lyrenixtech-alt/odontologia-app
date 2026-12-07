-- =====================================================================
-- Recordatorios automáticos por mail, un día antes del turno
-- Se ejecuta en Supabase > SQL Editor. Seguí los pasos en orden.
-- =====================================================================

-- PASO 1 · Extensiones (pg_cron programa tareas; pg_net hace llamadas HTTP)
create extension if not exists pg_cron;
create extension if not exists pg_net;

-- PASO 2 · Guardar la clave de Resend en el Vault (NO en el código)
-- Reemplazá re_XXXXXXXX por tu API key de Resend y ejecutá SOLO esta línea una vez.
select vault.create_secret('re_XXXXXXXX', 'resend_api_key');

-- PASO 3 · Función que busca los turnos de mañana y manda el mail
create or replace function enviar_recordatorios(p_fecha date default null)
returns integer
language plpgsql security definer
set search_path = public, extensions, vault, net as $$
declare
  v_fecha   date := coalesce(p_fecha,
                (now() at time zone 'America/Argentina/Buenos_Aires')::date + 1);
  v_clave   text;
  v_turno   record;
  v_enviados integer := 0;
begin
  select decrypted_secret into v_clave
    from vault.decrypted_secrets where name = 'resend_api_key';
  if v_clave is null then
    raise exception 'Falta el secreto resend_api_key en el Vault';
  end if;

  for v_turno in
    select t.id, t.fecha, t.hora, p.nombre, p.apellido, p.mail
      from turnos t
      join paciente p on p.id = t.id_paciente
     where t.activa = 1
       and t.recordatorio = 0
       and t.fecha = v_fecha
       and p.mail is not null
       and length(trim(p.mail)) > 0
  loop
    perform net.http_post(
      url     := 'https://api.resend.com/emails',
      headers := jsonb_build_object(
                   'Authorization', 'Bearer ' || v_clave,
                   'Content-Type',  'application/json'),
      body    := jsonb_build_object(
                   -- CAMBIAR: con un dominio verificado en Resend, por ej. 'CEIO <turnos@tudominio.com>'.
                   -- Para probar sin dominio se puede usar 'onboarding@resend.dev'.
                   'from',    'CEIO <onboarding@resend.dev>',
                   'to',      jsonb_build_array(trim(v_turno.mail)),
                   'subject', 'Recordatorio de turno – mañana ' || to_char(v_turno.fecha, 'DD/MM'),
                   'html',    format(
                     '<p>Hola %s,</p>'
                     '<p>Te recordamos que mañana <b>%s a las %s</b> tenés turno en CEIO.</p>'
                     '<p>Si no podés asistir, avisanos para reprogramarlo.</p>',
                     replace(replace(v_turno.nombre, '&', '&amp;'), '<', '&lt;'),
                     to_char(v_turno.fecha, 'DD/MM/YYYY'),
                     to_char(v_turno.hora,  'HH24:MI'))
                 )
    );

    update turnos set recordatorio = 1 where id = v_turno.id;
    v_enviados := v_enviados + 1;
  end loop;

  return v_enviados;
end $$;

-- Solo el servidor (cron) debe poder ejecutarla: nada de acceso desde la app
revoke all on function enviar_recordatorios(date) from public, anon, authenticated;

-- PASO 4 · Programarla todos los días a las 10:00 de Argentina (13:00 UTC)
select cron.schedule('recordatorios-turnos', '0 13 * * *', $$select enviar_recordatorios();$$);

-- ---------------------------------------------------------------------
-- PRUEBA (después de los pasos anteriores): crea un turno de mañana con TU mail
-- y ejecutá esto; devuelve cuántos mails mandó.
--   select enviar_recordatorios();
--
-- Ver cómo respondió Resend (200 = enviado):
--   select id, status_code, left(content::text, 200) from net._http_response order by id desc limit 5;
--
-- Ver / quitar la tarea:
--   select * from cron.job;
--   select cron.unschedule('recordatorios-turnos');
-- ---------------------------------------------------------------------
