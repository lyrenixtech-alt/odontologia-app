using System.Collections.ObjectModel;
using AppOdontologia.Helpers;
using AppOdontologia.Models;
using AppOdontologia.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppOdontologia.ViewModels;

// IQueryAttributable: permite que Shell le entregue datos al abrir la pantalla
// (acá, el turno que se quiere editar). Ver ApplyQueryAttributes más abajo.
public partial class TurnosViewModels : ObservableObject, IQueryAttributable
{
    readonly ConsultorioService _svc;
    int _busquedaId;
    bool _suprimir;
    long? _turnoId;                        // si tiene valor, estamos editando ese turno
    TurnoLista? _turnoOriginal;            // el turno tal como está guardado

    public TurnosViewModels(ConsultorioService svc) => _svc = svc;

    public ObservableCollection<Paciente> Resultados { get; } = new();

    // --- Buscador ---
    [ObservableProperty] string busqueda = "";
    [ObservableProperty] bool buscando;
    [ObservableProperty] bool busquedaTerminada;
    [ObservableProperty] Paciente? seleccionado;

    // --- Datos del cliente nuevo (solo se usan si la búsqueda no encontró a nadie) ---
    [ObservableProperty] string nombre = "";
    [ObservableProperty] string apellido = "";
    [ObservableProperty] string mail = "";
    [ObservableProperty] string documento = "";
    [ObservableProperty] string telefono = "";

    // --- Fecha y hora del turno ---
    [ObservableProperty] DateTime fecha = DateTime.Today;
    [ObservableProperty] TimeSpan hora = new(9, 0, 0);

    // Lo que la pantalla muestra u oculta
    public bool HayBusqueda => Busqueda.Length > 0;
    public bool MostrarSeleccion => Seleccionado is not null;
    public bool MostrarLista => Seleccionado is null && Resultados.Count > 0;
    public bool MostrarNuevo => !EsEdicion && Seleccionado is null && BusquedaTerminada && Resultados.Count == 0;

    // Modo edición: el cliente ya está fijado (actualizar_turno solo cambia fecha y hora)
    public bool EsEdicion => _turnoId is not null;
    public bool MostrarBuscador => !EsEdicion;
    public bool PuedeCambiarCliente => !EsEdicion;
    public string TituloPantalla => EsEdicion ? "Editar turno" : "Registro de turno";

    // En Windows el formulario se abre desde el listado y hay que poder volver a él.
    // En Android el formulario es la pantalla principal: no hay a dónde volver.
    public bool PuedeVolver => DeviceInfo.Platform == DevicePlatform.WinUI;

    public string TextoBoton =>
        EsEdicion ? "Guardar cambios"
        : MostrarNuevo ? "Agregar cliente y confirmar turno"
        : "Confirmar turno";

    public string Ayuda =>
        MostrarSeleccion ? "Cliente seleccionado."
        : MostrarLista ? $"{Resultados.Count} coincidencia(s). Elegí una."
        : BusquedaTerminada ? "Ese cliente no está en la base."
        : "Buscá por nombre, apellido o documento. Si no está en la base, vas a poder agregarlo.";

    void Refrescar()
    {
        OnPropertyChanged(nameof(HayBusqueda));
        OnPropertyChanged(nameof(MostrarSeleccion));
        OnPropertyChanged(nameof(MostrarLista));
        OnPropertyChanged(nameof(MostrarNuevo));
        OnPropertyChanged(nameof(EsEdicion));
        OnPropertyChanged(nameof(MostrarBuscador));
        OnPropertyChanged(nameof(PuedeCambiarCliente));
        OnPropertyChanged(nameof(TituloPantalla));
        OnPropertyChanged(nameof(TextoBoton));
        OnPropertyChanged(nameof(Ayuda));
    }

    // Shell llama a este método al navegar a la pantalla. Si viene un "turno", entramos en modo edición.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("turno", out var valor) && valor is TurnoLista t)
        {
            _turnoId = t.Id;
            _turnoOriginal = t;
            Fecha = t.Fecha.ToDateTime(TimeOnly.MinValue);
            Hora = t.Hora.ToTimeSpan();
            Seleccionado = new Paciente
            {
                Id = t.IdPaciente,
                Nombre = t.Nombre,
                Apellido = t.Apellido,
                Documento = t.Documento,
                Telefono = t.Telefono,
                Mail = t.Mail
            };
            Refrescar();
        }
    }

    // Se ejecuta sola cada vez que cambia "Busqueda" (por lo que escribe el usuario)
    partial void OnBusquedaChanged(string value)
    {
        if (_suprimir) return;
        Seleccionado = null;
        _ = BuscarAsync(value);
    }

    partial void OnSeleccionadoChanged(Paciente? value) => Refrescar();

    async Task BuscarAsync(string texto)
    {
        var id = ++_busquedaId;            // número de esta búsqueda
        Resultados.Clear();
        BusquedaTerminada = false;
        Refrescar();
        if (texto.Trim().Length < 2) return;

        try
        {
            await Task.Delay(300);         // espera a que termine de escribir
            if (id != _busquedaId) return; // ya se escribió otra cosa: descartamos
            Buscando = true;

            var lista = await _svc.BuscarPacientesAsync(texto.Trim());
            if (id != _busquedaId) return; // llegó tarde: descartamos

            foreach (var p in lista) Resultados.Add(p);
            BusquedaTerminada = true;
        }
        catch (Exception ex)
        {
            // Si ya se escribió otra cosa, el error de la búsqueda vieja no interesa
            if (id == _busquedaId) await Alertas.MostrarErrorAsync(ex);
        }
        finally
        {
            if (id == _busquedaId) Buscando = false;
            Refrescar();
        }
    }

    [RelayCommand]
    void Seleccionar(Paciente p)
    {
        _busquedaId++;                     // cancela cualquier búsqueda en curso
        _suprimir = true;
        Busqueda = p.NombreCompleto;
        _suprimir = false;
        Resultados.Clear();
        BusquedaTerminada = false;
        Buscando = false;
        Seleccionado = p;
        Refrescar();
    }

    [RelayCommand]
    void Cambiar()
    {
        Seleccionado = null;
        Resultados.Clear();
        BusquedaTerminada = false;
        Busqueda = "";
        LimpiarNuevo();
        Refrescar();
    }

    // Vuelve a la pantalla anterior (el listado de turnos). Solo se muestra en Windows.
    [RelayCommand]
    Task VolverAsync() => Shell.Current.GoToAsync("..");

    // Mientras se está guardando, un comando asíncrono de CommunityToolkit se deshabilita solo:
    // el botón queda inactivo y no se puede confirmar dos veces.
    [RelayCommand]
    async Task ConfirmarAsync()
    {
        // --- Editar un turno existente: solo cambian fecha y hora ---
        if (EsEdicion)
        {
            try
            {
                await _svc.ActualizarTurnoAsync(
                    _turnoId!.Value,
                    DateOnly.FromDateTime(Fecha),
                    TimeOnly.FromTimeSpan(Hora));

                await Alertas.MostrarAsync("Turno actualizado", $"{Fecha:dd/MM/yyyy} a las {Hora:hh\\:mm}.");
                await VolverAsync();
            }
            catch (Exception ex)
            {
                await Alertas.MostrarErrorAsync(ex);
            }
            return;
        }

        // --- Turno nuevo ---
        long? idPaciente = Seleccionado?.Id;

        if (idPaciente is null)
        {
            if (!MostrarNuevo)
            {
                await Alertas.MostrarAsync("Falta el cliente", "Buscá un cliente o completá sus datos para agregarlo.");
                return;
            }
            if (Vacio(Nombre) || Vacio(Apellido) || Vacio(Documento))
            {
                await Alertas.MostrarAsync("Faltan datos", "Nombre, apellido y documento son obligatorios.");
                return;
            }
        }

        try
        {
            // Si el cliente ya existe mandamos solo su id; si es nuevo, mandamos sus datos y id = null.
            var esNuevo = idPaciente is null;

            await _svc.CrearTurnoAsync(
                idPaciente,
                esNuevo ? Nombre : null,
                esNuevo ? Apellido : null,
                esNuevo ? Documento : null,
                esNuevo ? Telefono : null,
                esNuevo ? Mail : null,
                DateOnly.FromDateTime(Fecha),
                TimeOnly.FromTimeSpan(Hora));

            await Alertas.MostrarAsync("Turno confirmado", $"{Fecha:dd/MM/yyyy} a las {Hora:hh\\:mm}.");

            // Windows: volvemos al listado. Android: dejamos la pantalla lista para el próximo turno.
            if (PuedeVolver) await VolverAsync();
            else Cambiar();
        }
        catch (Exception ex)
        {
            await Alertas.MostrarErrorAsync(ex);
        }
    }

    // Solo disponible al editar (el botón "Cancelar turno" se ve únicamente en modo edición)
    [RelayCommand]
    async Task CancelarTurnoAsync()
    {
        if (_turnoId is null || _turnoOriginal is null) return;

        var acepto = await Alertas.ConfirmarAsync(
            "Cancelar turno",
            // Con los datos guardados: los selectores pueden tener cambios sin guardar
            $"¿Cancelar el turno de {_turnoOriginal.NombreCompleto} del {_turnoOriginal.FechaTexto} a las {_turnoOriginal.HoraTexto}?",
            "Cancelar turno", "Volver");
        if (!acepto) return;

        try
        {
            await _svc.CancelarTurnoAsync(_turnoId.Value);
            await Alertas.MostrarAsync("Turno cancelado", "El turno se canceló.");
            await VolverAsync();
        }
        catch (Exception ex)
        {
            await Alertas.MostrarErrorAsync(ex);
        }
    }

    void LimpiarNuevo()
    {
        Nombre = "";
        Apellido = "";
        Mail = "";
        Documento = "";
        Telefono = "";
    }

    static bool Vacio(string s) => string.IsNullOrWhiteSpace(s);
}
