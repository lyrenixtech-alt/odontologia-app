-- =====================================================================
-- Recordatorios por mail con Gmail (SMTP) — reemplaza la versión con Resend
-- Ejecutar en Supabase > SQL Editor, por pasos.
-- =====================================================================

-- PASO 1 · Limpiar la versión anterior (Resend), si la habías ejecutado
do $$
begin
  perform cron.unschedule('recordatorios-turnos');
exception when others then null;   -- si no existía, no pasa nada
end $$;
drop function if exists enviar_recordatorios(date);
-- Si habías guardado la clave de Resend, borrala desde Dashboard > Integrations > Vault (resend_api_key).

-- PASO 2 · Guardar en el Vault el secreto que usa el cron para llamar a la función.
-- Inventá un texto largo al azar (el MISMO valor va después en el secreto CRON_SECRET de la Edge Function).
-- Ejecutá solo esta línea, una vez:
select vault.create_secret('CAMBIAME-texto-largo-al-azar-xxxxxxxxxxxxxxxx', 'cron_secret');

-- PASO 3 · Programar la llamada diaria: 10:00 de Argentina = 13:00 UTC.
-- Reemplazá TU-PROYECTO por el "Project ref" (Project Settings > General).
select cron.schedule(
  'recordatorios-turnos',
  '0 13 * * *',
  $$
  select net.http_post(
    url     := 'https://TU-PROYECTO.supabase.co/functions/v1/enviar-recordatorios',
    headers := jsonb_build_object(
                 'Content-Type', 'application/json',
                 'x-cron-secret', (select decrypted_secret from vault.decrypted_secrets where name = 'cron_secret')
               ),
    body    := '{}'::jsonb
  );
  $$
);

-- ---------------------------------------------------------------------
-- PRUEBA manual (sin esperar a las 10:00): ejecutá esto con un turno de mañana con TU mail
--   select net.http_post(
--     url     := 'https://TU-PROYECTO.supabase.co/functions/v1/enviar-recordatorios',
--     headers := jsonb_build_object('x-cron-secret',
--                 (select decrypted_secret from vault.decrypted_secrets where name = 'cron_secret')));
-- Respuesta (muestra enviados / fallidos):
--   select id, status_code, content::text from net._http_response order by id desc limit 3;
-- Ver / quitar la tarea:
--   select * from cron.job;
--   select cron.unschedule('recordatorios-turnos');
-- ---------------------------------------------------------------------
