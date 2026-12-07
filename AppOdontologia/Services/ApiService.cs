using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AppOdontologia.Exceptions;

namespace AppOdontologia.Services;

public class ApiService
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    readonly HttpClient _http;

    public ApiService()
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(SupabaseConfig.URL.TrimEnd('/') + "/rest/v1/rpc/"),
            Timeout = TimeSpan.FromSeconds(20)
        };

        _http.DefaultRequestHeaders.Add("apikey", SupabaseConfig.ANONKEY);

        // La clave clásica (eyJ...) también va en Authorization. La nueva (sb_publishable_...) solo en apikey.
        if (SupabaseConfig.ANONKEY.StartsWith("eyJ"))
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SupabaseConfig.ANONKEY);
    }

    public async Task<T> RpcAsync<T>(string funcion, object? args = null)
    {
        HttpResponseMessage resp;
        try
        {
            resp = await _http.PostAsJsonAsync(funcion, args ?? new { }, Json);
        }
        catch (TaskCanceledException)   // se venció el Timeout de 20 s
        {
            throw new ApiException("El servidor tardó demasiado en responder. Probá de nuevo.");
        }
        catch (HttpRequestException)    // no hay internet / no se pudo conectar
        {
            throw new ApiException("No hay conexión con el servidor. Revisá tu internet.");
        }

        using (resp)
        {
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new ApiException(Traducir((int)resp.StatusCode, body));

            // Las funciones que devuelven "void" (actualizar_turno, marcar_recordatorio)
            // responden sin cuerpo: no hay nada que deserializar.
            if (string.IsNullOrWhiteSpace(body)) return default!;

            return JsonSerializer.Deserialize<T>(body, Json)!;
        }
    }

    // Convierte el error de Supabase (JSON con message/details/code) en un texto entendible.
    static string Traducir(int status, string body)
    {
        // Los nombres de los índices/constraints aparecen en el texto del error.
        if (body.Contains("turnos_horario_unico")) return "Ese día y horario ya tiene un turno.";
        if (body.Contains("paciente_documento_key")) return "Ya existe un paciente con ese documento.";
        if (status == 401 || body.Contains("Invalid API key")) return "La clave de Supabase no es válida (revisá SupabaseConfig).";
        if (body.Contains("permission denied")) return "Falta el permiso para ejecutar la función (grant execute).";

        // Para el resto, nos quedamos con el campo "message" del JSON si existe.
        var mensaje = body;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var m))
                mensaje = m.GetString() ?? body;
        }
        catch (JsonException) { /* el cuerpo no era JSON: lo dejamos tal cual */ }

        if (status == 404) return $"No se encontró la función o un argumento no coincide: {mensaje}";
        return mensaje;
    }
}
