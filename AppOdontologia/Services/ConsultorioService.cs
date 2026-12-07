using AppOdontologia.Models;

namespace AppOdontologia.Services;

public class ConsultorioService
{
    readonly ApiService _api;

    public ConsultorioService(ApiService api) => _api = api;

    public Task<List<Paciente>> BuscarPacientesAsync(string texto)
        => _api.RpcAsync<List<Paciente>>("buscar_pacientes", new { p_texto = texto });

    /// <summary>
    /// Crea un turno. Si idPaciente es null, la función SQL crea primero el paciente
    /// con los datos de nombre/apellido/documento/telefono/mail (todo en una transacción).
    /// Devuelve el id del turno.
    /// </summary>
    public Task<long> CrearTurnoAsync(
        long? idPaciente,
        string? nombre, string? apellido, string? documento, string? telefono, string? mail,
        DateOnly fecha, TimeOnly hora)
        => _api.RpcAsync<long>("crear_turno", new
        {
            p_id_paciente = idPaciente,
            p_nombre = nombre,
            p_apellido = apellido,
            p_documento = documento,
            p_telefono = telefono,
            p_mail = mail,
            p_fecha = fecha,
            p_hora = hora
        });

    /// <summary>Turnos vigentes. filtro: "proximos", "anteriores" o "todos".</summary>
    public Task<List<TurnoLista>> ListarTurnosAsync(string filtro)
        => _api.RpcAsync<List<TurnoLista>>("listar_turnos", new { p_filtro = filtro });

    /// <summary>Cantidad de turnos de cada pestaña.</summary>
    public async Task<ResumenTurnos> ResumenTurnosAsync()
    {
        // La función devuelve una tabla de una sola fila, o sea un arreglo con un elemento.
        var filas = await _api.RpcAsync<List<ResumenTurnos>>("resumen_turnos");
        return filas.FirstOrDefault() ?? new ResumenTurnos();
    }

    /// <summary>Cancela un turno (baja lógica: deja de aparecer en los listados y libera el horario).</summary>
    public Task CancelarTurnoAsync(long idTurno)
        => _api.RpcAsync<object?>("cancelar_turno", new { p_id = idTurno });

    /// <summary>Reprograma un turno vigente (cambia fecha y hora, no el paciente).</summary>
    public Task ActualizarTurnoAsync(long idTurno, DateOnly fecha, TimeOnly hora)
        => _api.RpcAsync<object?>("actualizar_turno", new { p_id = idTurno, p_fecha = fecha, p_hora = hora });
}
