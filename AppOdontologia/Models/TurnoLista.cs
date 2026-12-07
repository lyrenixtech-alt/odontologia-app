using System.Globalization;
using System.Text.Json.Serialization;

namespace AppOdontologia.Models;

/// <summary>
/// Una fila de listar_turnos: los datos del turno (heredados de Turno) más los del paciente,
/// que la función devuelve "planos" en las mismas columnas.
/// </summary>
public class TurnoLista : Turno
{
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Documento { get; set; } = "";
    public string? Telefono { get; set; }
    public string? Mail { get; set; }

    /// <summary>true si el turno es de ahora en adelante (hora de Argentina).</summary>
    public bool Proximo { get; set; }

    // Textos listos para mostrar en la tabla
    [JsonIgnore] public string NombreCompleto => $"{Nombre} {Apellido}";
    [JsonIgnore] public string FechaTexto => Fecha.ToString("ddd dd/MM/yyyy", CultureInfo.GetCultureInfo("es-AR"));
    [JsonIgnore] public string HoraTexto => Hora.ToString("HH:mm");
    [JsonIgnore] public string Estado => Proximo ? "Próximo" : "Anterior";
}
