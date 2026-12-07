using AppOdontologia.ViewModels;

namespace AppOdontologia.Views;

public partial class ListaTurnosPage : ContentPage
{
    const double AnchoMaximo = 1180;       // el diseño limita el contenido a 1180 px

    readonly ListaTurnosViewModel _vm;

    public ListaTurnosPage(ListaTurnosViewModel vm)
    {
        _vm = vm;
        BindingContext = vm;
        InitializeComponent();

        SizeChanged += (_, _) =>
        {
            if (Width > 0) Contenido.WidthRequest = Math.Min(AnchoMaximo, Width);
        };
    }

    // Se ejecuta al abrir la pantalla y también al volver del formulario,
    // así el listado siempre muestra los turnos al día.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarCommand.ExecuteAsync(null);
    }
}
