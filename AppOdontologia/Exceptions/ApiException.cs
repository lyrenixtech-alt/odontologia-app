namespace AppOdontologia.Exceptions;

/// <summary>
/// Error al hablar con Supabase. Su Message ya está redactado para mostrárselo al usuario.
/// </summary>
public class ApiException : Exception
{
    public ApiException(string message) : base(message) { }
}
