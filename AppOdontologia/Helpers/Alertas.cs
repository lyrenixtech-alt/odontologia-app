using AppOdontologia.Exceptions;

namespace AppOdontologia.Helpers;

/// <summary>Avisos al usuario que comparten todos los ViewModels.</summary>
public static class Alertas
{
    public static Task MostrarAsync(string titulo, string mensaje)
        => Shell.Current.DisplayAlertAsync(titulo, mensaje, "OK");

    // Pregunta Sí/No. Devuelve true si el usuario aceptó.
    public static Task<bool> ConfirmarAsync(string titulo, string mensaje, string si = "Sí", string no = "No")
        => Shell.Current.DisplayAlertAsync(titulo, mensaje, si, no);

    // Los ApiException ya traen un mensaje listo para el usuario.
    // Cualquier otro error es inesperado: lo mostramos genérico y dejamos el detalle en la ventana de Salida.
    public static Task MostrarErrorAsync(Exception ex)
    {
        if (ex is ApiException)
            return MostrarAsync("No se pudo completar", ex.Message);

        System.Diagnostics.Debug.WriteLine(ex);
        return MostrarAsync("Error inesperado", "Ocurrió un error inesperado. Probá de nuevo.");
    }
}
