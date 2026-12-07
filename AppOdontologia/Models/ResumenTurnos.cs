namespace AppOdontologia.Models;

/// <summary>La fila única que devuelve resumen_turnos: los contadores de las pestañas.</summary>
public class ResumenTurnos
{
    public long Proximos { get; set; }
    public long Anteriores { get; set; }
    public long Todos { get; set; }
}
