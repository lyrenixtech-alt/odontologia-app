using System.Collections.ObjectModel;
using AppOdontologia.Helpers;
using AppOdontologia.Models;
using AppOdontologia.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppOdontologia.ViewModels;

public partial class ListaTurnosViewModel : ObservableObject
{
    readonly ConsultorioService _svc;
    int _cargaId;

    public ListaTurnosViewModel(ConsultorioService svc) => _svc = svc;

    public ObservableCollection<TurnoLista> Turnos { get; } = new();

    // "proximos", "anteriores" o "todos": el mismo texto que espera la función SQL
    [ObservableProperty] string filtro = "proximos";
    [ObservableProperty] bool cargando;

    // Contadores de las pestañas
    [ObservableProperty] long proximos;
    [ObservableProperty] long anteriores;
    [ObservableProperty] long todos;

    // Se llama cada vez que se muestra la pantalla (también al volver del formulario)
    [RelayCommand]
    async Task CargarAsync()
    {
        var id = ++_cargaId;               // número de esta carga: si el usuario cambia de pestaña, descartamos la vieja
        Cargando = true;
        try
        {
            var tLista = _svc.ListarTurnosAsync(Filtro);
            var tResumen = _svc.ResumenTurnosAsync();
            await Task.WhenAll(tLista, tResumen);   // las dos consultas salen juntas
            if (id != _cargaId) return;

            Turnos.Clear();
            foreach (var t in tLista.Result) Turnos.Add(t);

            var resumen = tResumen.Result;
            Proximos = resumen.Proximos;
            Anteriores = resumen.Anteriores;
            Todos = resumen.Todos;
        }
        catch (Exception ex)
        {
            if (id == _cargaId) await Alertas.MostrarErrorAsync(ex);
        }
        finally
        {
            if (id == _cargaId) Cargando = false;
        }
    }

    [RelayCommand]
    async Task CambiarFiltroAsync(string nuevo)
    {
        if (nuevo == Filtro) return;
        Filtro = nuevo;
        await CargarAsync();
    }

    // Botón "Nuevo turno": abre el formulario vacío
    [RelayCommand]
    Task NuevoAsync() => Shell.Current.GoToAsync("registro");

    // ✕ de cada fila: pregunta, cancela el turno y recarga la lista
    [RelayCommand]
    async Task CancelarAsync(TurnoLista turno)
    {
        var acepto = await Alertas.ConfirmarAsync(
            "Cancelar turno",
            $"¿Cancelar el turno de {turno.NombreCompleto} del {turno.FechaTexto} a las {turno.HoraTexto}?",
            "Cancelar turno", "Volver");
        if (!acepto) return;

        try
        {
            await _svc.CancelarTurnoAsync(turno.Id);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await Alertas.MostrarErrorAsync(ex);
        }
    }

    // Lápiz de cada fila: abre el formulario con ese turno
    [RelayCommand]
    Task EditarAsync(TurnoLista turno)
        => Shell.Current.GoToAsync("registro", new Dictionary<string, object> { ["turno"] = turno });
}
