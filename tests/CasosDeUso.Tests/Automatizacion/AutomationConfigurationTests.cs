using Application.Automation;
using Application.Common;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.Services;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Automatizacion;

public class AutomationConfigurationTests
{
    private readonly Mock<IAutomationService> _automation = new();
    private readonly Mock<ICategoryService> _categories = new();
    private AutomationSettings? _saved;

    private readonly AutomationSettings _existing = new()
    {
        Enabled = true, Paused = true, SerperApiKey = "clave-serper", AiApiKey = "clave-ia",
        BaseTopics = ["placas solares"], CategoryIds = ["c1", "borrada"], CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    public AutomationConfigurationTests()
    {
        _automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(_existing);
        _automation.Setup(a => a.SaveSettingsAsync(It.IsAny<AutomationSettings>(), It.IsAny<CancellationToken>()))
            .Callback((AutomationSettings s, CancellationToken _) => _saved = s);
        _categories.Setup(c => c.GetAllAsync()).ReturnsAsync([new CategoryResponseDto { Id = "c1" }]);
    }

    private async Task<AutomationConfigurationDto> ReadAsync() =>
        (await new GetAutomationConfigurationHandler(_automation.Object).HandleAsync(new GetAutomationConfigurationQuery())).Value;

    private Task<Result<Unit>> SaveAsync(AutomationConfigurationDto values) =>
        new SaveAutomationConfigurationHandler(_automation.Object, _categories.Object)
            .HandleAsync(new SaveAutomationConfigurationCommand(values));

    [Fact]
    public async Task Las_claves_no_salen_y_en_blanco_se_conservan()
    {
        var values = await ReadAsync();
        Assert.True(values is { HasSerperKey: true, HasAiKey: true, SerperApiKey: "", AiApiKey: "" });

        values.AiApiKey = " nueva ";
        Assert.True((await SaveAsync(values)).IsSuccess);

        Assert.Equal(("clave-serper", "nueva"), (_saved!.SerperApiKey, _saved.AiApiKey));
        Assert.True(_saved.Paused); // guardar no reanuda
        Assert.Equal(_existing.CreatedAt, _saved.CreatedAt);
        Assert.Equal(["c1"], _saved.CategoryIds); // la categoría borrada desaparece
    }

    [Fact]
    public async Task Habilitada_dice_todo_lo_que_falta_y_no_guarda()
    {
        _existing.SerperApiKey = _existing.AiApiKey = string.Empty;
        var values = await ReadAsync();
        values.BaseTopicsText = " \n ";
        values.CategoryIds = ["borrada"];

        var result = await SaveAsync(values);

        Assert.All(["Serper", "IA", "temática", "categoría"], missing => Assert.Contains(missing, result.Error!.Message));
        Assert.Null(_saved);

        values.Enabled = false;
        Assert.True((await SaveAsync(values)).IsSuccess);
    }

    [Fact]
    public async Task Los_valores_fuera_de_rango_se_ajustan()
    {
        var values = await ReadAsync();
        (values.AutoStandards, values.MinBlocks, values.Temperature, values.PublishHour, values.FrequencyHours, values.FrequencyMinutePart) =
            (false, 99, 9, 30, 0, 0);

        Assert.True((await SaveAsync(values)).IsSuccess);

        Assert.Equal((20, 1.5, 23, 1), (_saved!.MinBlocks, _saved.Temperature, _saved.PublishHour, _saved.FrequencyMinutes));
    }

    [Fact]
    public async Task Pausar_y_reanudar_alterna()
    {
        var toggle = new ToggleAutomationPauseHandler(_automation.Object);

        Assert.False((await toggle.HandleAsync(new ToggleAutomationPauseCommand())).Value);
        Assert.False(_saved!.Paused);
        Assert.True((await toggle.HandleAsync(new ToggleAutomationPauseCommand())).Value);
    }

    [Fact]
    public void Una_configuracion_nueva_sale_amigable_para_Espana_y_exige_experiencia()
    {
        var values = AutomationConfigurationDto.FromSettings(new AutomationSettings());

        Assert.Equal(("amigable", "es", true), (values.Tone, values.Country, values.RequireExperience));
        Assert.Equal(("amigable", "es", true), (new AutomationConfigurationDto().Tone, new AutomationConfigurationDto().Country, new AutomationConfigurationDto().RequireExperience));
    }

    [Fact]
    public async Task El_tono_y_el_pais_guardados_se_conservan_y_la_exigencia_se_puede_quitar()
    {
        (_existing.Tone, _existing.Country) = ("informativo", "us");
        var values = await ReadAsync();
        values.RequireExperience = false;

        Assert.True((await SaveAsync(values)).IsSuccess);

        Assert.Equal(("informativo", "us", false), (_saved!.Tone, _saved.Country, _saved.RequireExperience));
    }

    [Fact]
    public async Task La_plantilla_Caso_practico_se_puede_elegir()
    {
        var style = Assert.Single((await ReadAsync()).ParagraphStyles, s => s.Template == "case");

        Assert.Equal(("Caso práctico", 40, 90, 2), (style.Label, style.MinWords, style.MaxWords, style.MaxConsecutive));
    }
}
