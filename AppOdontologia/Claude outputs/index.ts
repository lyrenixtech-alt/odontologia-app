// Edge Function de Supabase: manda por SMTP (Gmail) el recordatorio de los turnos de mañana.
// La dispara pg_cron una vez por día (ver recordatorios_gmail.sql).
//
// Secretos que necesita (Supabase > Edge Functions > Secrets):
//   SMTP_USER      → el mail desde el que se envía (ej. ceio.turnos@gmail.com)
//   SMTP_PASS      → contraseña de APLICACIÓN de 16 letras (no la contraseña normal)
//   CRON_SECRET    → texto largo al azar; el mismo que se guarda en el Vault como cron_secret
//   SMTP_HOST      → (opcional) por defecto smtp.gmail.com
//   SMTP_PORT      → (opcional) por defecto 465
// SUPABASE_URL y SUPABASE_SERVICE_ROLE_KEY ya los pone Supabase solo.

import { createClient } from "npm:@supabase/supabase-js@2";
import { SMTPClient } from "https://deno.land/x/denomailer@1.6.0/mod.ts";

const escapar = (s: string) =>
  s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");

// Fecha de "mañana" en Argentina (UTC-3, sin horario de verano), formato YYYY-MM-DD
function mananaArgentina(): string {
  const ahora = new Date(Date.now() - 3 * 60 * 60 * 1000);
  ahora.setUTCDate(ahora.getUTCDate() + 1);
  return ahora.toISOString().slice(0, 10);
}

Deno.serve(async (req) => {
  // Solo el cron (que conoce el secreto) puede dispararla
  if (req.headers.get("x-cron-secret") !== Deno.env.get("CRON_SECRET")) {
    return new Response("forbidden", { status: 403 });
  }

  // Para pruebas: ...?fecha=2026-11-27
  const fecha = new URL(req.url).searchParams.get("fecha") ?? mananaArgentina();

  const supabase = createClient(
    Deno.env.get("SUPABASE_URL")!,
    Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!, // solo vive en el servidor, nunca en la app
  );

  const { data: turnos, error } = await supabase
    .from("turnos")
    .select("id, fecha, hora, paciente(nombre, apellido, mail)")
    .eq("activa", 1)
    .eq("recordatorio", 0)
    .eq("fecha", fecha);

  if (error) return new Response(JSON.stringify({ error: error.message }), { status: 500 });

  const smtp = new SMTPClient({
    connection: {
      hostname: Deno.env.get("SMTP_HOST") ?? "smtp.gmail.com",
      port: Number(Deno.env.get("SMTP_PORT") ?? "465"),
      tls: true,
      auth: { username: Deno.env.get("SMTP_USER")!, password: Deno.env.get("SMTP_PASS")! },
    },
  });

  let enviados = 0;
  const fallidos: { id: number; motivo: string }[] = [];

  for (const t of turnos ?? []) {
    // deno-lint-ignore no-explicit-any
    const p = (t as any).paciente;
    const mail = p?.mail?.trim();
    if (!mail) continue; // sin mail cargado: se saltea

    const [a, m, d] = t.fecha.split("-");
    const hora = String(t.hora).slice(0, 5);

    try {
      await smtp.send({
        from: `CEIO <${Deno.env.get("SMTP_USER")}>`,
        to: mail,
        subject: `Recordatorio de turno – mañana ${d}/${m}`,
        html:
          `<p>Hola ${escapar(p.nombre)},</p>` +
          `<p>Te recordamos que mañana <b>${d}/${m}/${a} a las ${hora}</b> tenés turno en CEIO.</p>` +
          `<p>Si no podés asistir, avisanos para reprogramarlo.</p>`,
      });
      // Se marca como enviado SOLO si el mail salió bien
      await supabase.from("turnos").update({ recordatorio: 1 }).eq("id", t.id);
      enviados++;
    } catch (e) {
      fallidos.push({ id: t.id, motivo: String(e) });
    }
  }

  await smtp.close();
  return new Response(JSON.stringify({ fecha, enviados, fallidos }), {
    headers: { "Content-Type": "application/json" },
  });
});
