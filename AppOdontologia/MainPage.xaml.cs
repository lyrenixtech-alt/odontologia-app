using AppOdontologia.Models;
using AppOdontologia.Services;

namespace AppOdontologia;

public partial class MainPage : ContentPage
{
    readonly ApiService _api = new();

    public MainPage()
    {
        InitializeComponent();
    }

    async void OnBuscarClicked(object? sender, EventArgs e)
    {
        lblResultado.Text = "Buscando...";
        try
        {
            var lista = await _api.RpcAsync<List<Paciente>>(
                "buscar_pacientes",
                new { p_texto = txtBuscar.Text ?? "" });

            lblResultado.Text = lista.Count == 0
                ? "Sin resultados"
                : string.Join("\n", lista.Select(p => $"{p.Id} - {p.NombreCompleto} ({p.Documento})"));
        }
        catch (Exception ex)
        {
            lblResultado.Text = "Error: " + ex.Message;
        }
    }
}