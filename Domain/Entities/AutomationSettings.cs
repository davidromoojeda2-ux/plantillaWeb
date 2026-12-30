using Domain.Common;

namespace Domain.Entities;

/// <summary>
/// Configuración durable del pipeline de automatización. Se persiste como documento único.
/// </summary>
public class AutomationSettings
{
    public string Id { get; set; } = EntityId.New();

    /// <summary>Si es false, la automatización no genera artículos (apagado global).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Si es true, los artículos se publican directamente; si false quedan en borrador.</summary>
    public bool AutoPublish { get; set; } = false;

    /// <summary>Pausa las corridas programadas (no impide la ejecución manual).</summary>
    public bool Paused { get; set; } = false;

    /// <summary>Frecuencia de corridas programadas en minutos.</summary>
    public int FrequencyMinutes { get; set; } = 360;

    /// <summary>Ids de categorías habilitadas para la automatización.</summary>
    public List<string> CategoryIds { get; set; } = [];

    /// <summary>Temáticas base consultadas en Serper.</summary>
    public List<string> BaseTopics { get; set; } = [];

    /// <summary>
    /// Si es true, el sistema descubre temas con Serper (tendencias/búsquedas) y usa los
    /// resultados como keywords. Si es false, usa las temáticas base directamente como keywords.
    /// </summary>
    public bool DiscoverWithSerper { get; set; } = true;

    /// <summary>País (código gl) para las consultas de Serper.</summary>
    public string Country { get; set; } = "es";

    /// <summary>Idioma (código hl) para las consultas y la generación.</summary>
    public string Language { get; set; } = "es";

    /// <summary>
    /// Máximo total de artículos por corrida. Con round-robin activo se eleva al menos
    /// al número de temáticas base para generar una pieza por temática.
    /// </summary>
    public int MaxArticlesPerRun { get; set; } = 5;

    /// <summary>
    /// Reparte los candidatos entre las temáticas base (round-robin) en lugar de concatenar
    /// y garantiza al menos un artículo por temática cuando hay candidatos disponibles.
    /// </summary>
    public bool RoundRobinTopics { get; set; } = true;

    /// <summary>Cantidad de palabras deseada para cada artículo generado.</summary>
    public int TargetWords { get; set; } = 1000;

    /// <summary>Presupuesto máximo de tokens por artículo. 0 = automático (según TargetWords).</summary>
    public int MaxTokensPerArticle { get; set; } = 0;

    // ─── Generación avanzada ──────────────────────────────────────────────
    /// <summary>Si es true, los estándares (bloques, tokens y tolerancia) se derivan de TargetWords.</summary>
    public bool AutoStandards { get; set; } = true;

    /// <summary>Plantilla de estructura: "news", "informative", "comparative", "analysis", "guide", "tutorial", "faq", "ppa", "job" o "case".</summary>
    public string ArticleTemplate { get; set; } = "news";

    /// <summary>Tono editorial: "informativo", "analitico", "cronica", "divulgativo" o "amigable".</summary>
    public string Tone { get; set; } = "amigable";

    /// <summary>Cada artículo sale con un hueco para un caso real, y no se puede aprobar hasta que una persona lo ponga.</summary>
    public bool RequireExperience { get; set; } = true;

    /// <summary>Número mínimo de bloques del artículo (no se impone un máximo).</summary>
    public int MinBlocks { get; set; } = 5;

    public bool IncludeList { get; set; } = true;
    public bool IncludeTable { get; set; } = false;
    public bool IncludeQuote { get; set; } = false;
    public bool IncludeConclusion { get; set; } = true;

    /// <summary>Incluir una sección de preguntas frecuentes.</summary>
    public bool IncludeFaq { get; set; } = false;

    /// <summary>Cerrar con un callout de llamada a la acción.</summary>
    public bool IncludeCta { get; set; } = false;

    /// <summary>Incluir enlaces internos y externos de referencia.</summary>
    public bool IncludeLinks { get; set; } = false;

    /// <summary>Temperatura del modelo (0.0–1.0); menor = más estable.</summary>
    public double Temperature { get; set; } = 0.5;

    /// <summary>Intentos de generación con corrección si no cumple la estructura.</summary>
    public int MaxGenerationAttempts { get; set; } = 2;

    /// <summary>Tolerancia de palabras sobre la longitud pedida (porcentaje).</summary>
    public int WordTolerancePercent { get; set; } = 20;

    /// <summary>
    /// Umbrales de párrafo por plantilla. Si una plantilla no aparece, se usan los
    /// valores predeterminados del código. Se guarda como documento embebido.
    /// </summary>
    public Dictionary<string, ParagraphStyleSetting> ParagraphStyles { get; set; } = [];

    /// <summary>Clave de Serper (api.serper.dev).</summary>
    public string SerperApiKey { get; set; } = string.Empty;

    /// <summary>Tipo de búsqueda en Serper: "news" (noticias) o "search" (web).</summary>
    public string SerperType { get; set; } = "news";

    /// <summary>Ventana temporal (tbs): "" cualquiera, qdr:d 24 h, qdr:w semana, qdr:m mes, qdr:y año.</summary>
    public string SerperRecency { get; set; } = "qdr:d";

    /// <summary>Número de resultados por consulta.</summary>
    public int SerperNum { get; set; } = 10;

    /// <summary>Búsqueda segura: "off" o "active".</summary>
    public string SerperSafe { get; set; } = "off";

    /// <summary>Activar autocorrección de Serper.</summary>
    public bool SerperAutocorrect { get; set; } = true;

    /// <summary>Clave del proveedor de IA.</summary>
    public string AiApiKey { get; set; } = string.Empty;

    /// <summary>Identificador del preset de proveedor de IA (openai, deepseek, etc.).</summary>
    public string AiProvider { get; set; } = "openai";

    /// <summary>URL base del endpoint de IA.</summary>
    public string AiBaseUrl { get; set; } = "https://api.openai.com/v1";

    /// <summary>Modelo de IA.</summary>
    public string AiModel { get; set; } = "gpt-4o-mini";

    /// <summary>Si es true, los artículos generados se programan en lugar de publicarse de inmediato.</summary>
    public bool ScheduleEnabled { get; set; } = false;

    /// <summary>Hora (0-23) del horario por defecto de publicación.</summary>
    public int PublishHour { get; set; } = 9;

    /// <summary>Minuto (0-59) del horario por defecto de publicación.</summary>
    public int PublishMinute { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
