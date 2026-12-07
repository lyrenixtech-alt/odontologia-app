using AppOdontologia.ViewModels;

namespace AppOdontologia.Views;

public partial class TurnoPage : ContentPage
{
    // Puntos de corte, tomados del diseño
    const double AnchoDosPaneles = 960;     // desde acá: logo a la izquierda y formulario a la derecha
    const double AnchoDosColumnas = 480;    // desde acá: los campos del cliente nuevo van de a dos por fila
    const double AnchoMaximoFormulario = 560;

    // Recordamos el último estado para tocar las grillas solo cuando cambia de verdad
    bool? _dosPaneles;
    bool? _dosColumnas;

    public TurnoPage(TurnosViewModels vm)
    {
        BindingContext = vm;
        InitializeComponent();

        // SizeChanged se dispara cada vez que cambia el tamaño de la página:
        // al abrir la app, al agrandar/achicar la ventana en Windows, al girar el celular.
        SizeChanged += (_, _) => Adaptar();
    }

    void Adaptar()
    {
        if (Width <= 0) return;

        var dosPaneles = Width >= AnchoDosPaneles;

        if (dosPaneles != _dosPaneles)
        {
            _dosPaneles = dosPaneles;

            if (dosPaneles)
            {
                // Windows: [ logo | formulario ]
                Raiz.ColumnDefinitions = Columnas(GridLength.Star, GridLength.Star);
                Raiz.RowDefinitions = Filas(GridLength.Star);
                Grid.SetRow(PanelLogo, 0);
                Grid.SetColumn(PanelLogo, 0);
                Grid.SetRow(PanelForm, 0);
                Grid.SetColumn(PanelForm, 1);

                PanelLogo.Padding = new Thickness(64);
                PanelForm.Padding = new Thickness(32, 48);
                Contenido.VerticalOptions = LayoutOptions.Center;
                EtiquetaTitulo.FontSize = 36;
            }
            else
            {
                // Celular: logo arriba (260 de alto) y formulario abajo
                Raiz.ColumnDefinitions = Columnas(GridLength.Star);
                Raiz.RowDefinitions = Filas(new GridLength(260), GridLength.Auto);
                Grid.SetRow(PanelLogo, 0);
                Grid.SetColumn(PanelLogo, 0);
                Grid.SetRow(PanelForm, 1);
                Grid.SetColumn(PanelForm, 0);

                PanelLogo.Padding = new Thickness(24);
                PanelForm.Padding = new Thickness(28, 28, 28, 32);
                Contenido.VerticalOptions = LayoutOptions.Start;
                EtiquetaTitulo.FontSize = 26;
            }
        }

        // En Windows el panel de la derecha mide la mitad de la ventana; en celular, todo el ancho.
        // El formulario ocupa ese ancho menos el relleno, con un tope de 560.
        var anchoPanel = dosPaneles ? Width / 2 : Width;
        var anchoUtil = anchoPanel - PanelForm.Padding.HorizontalThickness;
        var anchoFormulario = Math.Max(0, Math.Min(AnchoMaximoFormulario, anchoUtil));
        Contenido.WidthRequest = anchoFormulario;

        // En Windows el panel del logo tiene que llegar hasta abajo aunque el formulario sea corto
        Raiz.MinimumHeightRequest = dosPaneles ? Height : 0;

        var dosColumnas = anchoFormulario >= AnchoDosColumnas;
        if (dosColumnas != _dosColumnas)
        {
            _dosColumnas = dosColumnas;
            Acomodar(GrillaNombre, dosColumnas);
            Acomodar(GrillaDocumento, dosColumnas);
        }
    }

    // Pone los dos campos de una grilla uno al lado del otro (dosColumnas) o uno abajo del otro.
    static void Acomodar(Grid grilla, bool dosColumnas)
    {
        var campos = grilla.Children.OfType<View>().ToList();

        grilla.ColumnDefinitions = dosColumnas
            ? Columnas(GridLength.Star, GridLength.Star)
            : Columnas(GridLength.Star);
        grilla.RowDefinitions = dosColumnas
            ? Filas(GridLength.Auto)
            : Filas(GridLength.Auto, GridLength.Auto);

        for (var i = 0; i < campos.Count; i++)
        {
            Grid.SetColumn(campos[i], dosColumnas ? i : 0);
            Grid.SetRow(campos[i], dosColumnas ? 0 : i);
        }
    }

    static ColumnDefinitionCollection Columnas(params GridLength[] largos)
    {
        var columnas = new ColumnDefinitionCollection();
        foreach (var largo in largos) columnas.Add(new ColumnDefinition(largo));
        return columnas;
    }

    static RowDefinitionCollection Filas(params GridLength[] largos)
    {
        var filas = new RowDefinitionCollection();
        foreach (var largo in largos) filas.Add(new RowDefinition(largo));
        return filas;
    }
}
