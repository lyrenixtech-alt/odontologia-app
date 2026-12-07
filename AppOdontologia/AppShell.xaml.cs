using AppOdontologia.Views;

namespace AppOdontologia
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Ruta "registro": no está en el menú del Shell, se llega con GoToAsync("registro").
            // Es la que usan "Nuevo turno" y el lápiz del listado.
            Routing.RegisterRoute("registro", typeof(TurnoPage));

            // Windows arranca en el listado; Android, directo en el formulario.
            // Quitamos de la lista el ShellContent que no corresponde.
            if (DeviceInfo.Platform == DevicePlatform.WinUI)
                Items.Remove(ItemRegistro);
            else
                Items.Remove(ItemTurnos);
        }
    }
}
