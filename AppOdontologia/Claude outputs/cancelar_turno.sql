-- Cancelar un turno (baja lógica: activa = 0). No se borra la fila.
-- Ejecutar en Supabase > SQL Editor.

create or replace function cancelar_turno(p_id bigint)
returns void
language plpgsql security definer set search_path = public as $$
begin
  update turnos set activa = 0
   where id = p_id and activa = 1;
  if not found then raise exception 'Turno inexistente o ya cancelado'; end if;
end $$;

revoke all on function cancelar_turno(bigint) from public;
grant execute on function cancelar_turno(bigint) to anon, authenticated;

-- Efecto colateral útil: el índice turnos_horario_unico solo cubre activa = 1,
-- así que el horario del turno cancelado queda libre para otro paciente.
