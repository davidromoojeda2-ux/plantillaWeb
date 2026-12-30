using System.Net;
using System.Text;
using System.Text.Json;

namespace ArticleAutomation.Tests;

/// <summary>
/// Ejecuta una llamada a un servicio de IA sobre un HTTP simulado y devuelve el
/// prompt enviado para poder inspeccionarlo en las pruebas.
/// </summary>
internal static class OpenAiPromptCapture
{
    /// <summary>El mensaje del usuario.</summary>
    public static async Task<string> CaptureAsync(Func<HttpClient, Task> call) => (await CaptureAllAsync(call)).User;

    public static async Task<(string System, string User)> CaptureAllAsync(Func<HttpClient, Task> call)
    {
        string? requestBody = null;

        var content = JsonSerializer.Serialize(new
        {
            title = "Título de prueba",
            summary = "Resumen de prueba",
            tags = new[] { "uno", "dos", "tres" },
            blocks = new object[] { new { type = "paragraph", text = "Contenido de prueba." } }
        });
        var chat = JsonSerializer.Serialize(new
        {
            choices = new[] { new { message = new { content } } },
            usage = new { total_tokens = 1 }
        });

        var handler = new StubHttpMessageHandler(request =>
        {
            requestBody = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(chat, Encoding.UTF8, "application/json")
            };
        });

        await call(new HttpClient(handler));

        using var document = JsonDocument.Parse(
            requestBody ?? throw new InvalidOperationException("No se capturó la petición."));

        var messages = document.RootElement.GetProperty("messages");
        return (Content(0), Content(1));

        string Content(int index) => messages[index].GetProperty("content").GetString()!;
    }
}
