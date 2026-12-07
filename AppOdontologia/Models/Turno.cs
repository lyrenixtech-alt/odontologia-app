using System.Text.Json.Serialization;

namespace AppOdontologia.Models;

public class Turno
{
    public long Id { get; set; }

    [JsonPropertyName("id_paciente")]
    public long IdPaciente { get; set; }

    public DateOnly Fecha { get; set; }
    public TimeOnly Hora { get; set; }
    public int Activa { get; set; } = 1;
    public int Recordatorio { get; set; }

    [JsonIgnore] public bool RecordatorioEnviado => Recordatorio == 1;
}
