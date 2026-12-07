namespace AppOdontologia.Models;

public class Paciente
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Documento { get; set; } = "";
    public string? Telefono { get; set; }
    public string? Mail { get; set; }

    public string NombreCompleto => $"{Nombre} {Apellido}";
}