using Application.Common;
using Application.Media;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using paginaWeb.Components.Admin.Media;
using Web.IntegrationTests.Admin;

namespace Web.IntegrationTests.Medios;

/// <summary>Borrar una selección en la biblioteca: el aviso del historial sale en la confirmación, antes de borrar.</summary>
public class BorradoEnLoteTests
{
    /// <summary>La pantalla de la biblioteca sin marcado: solo su lógica de selección y borrado.</summary>
    private sealed class Screen : MediaLibraryScreen<ImageLibraryItem>
    {
        protected override MediaKind Kind => MediaKind.Image;
        protected override string Singular => "imagen";
        protected override string Plural => "imágenes";
        protected override string IdOf(ImageLibraryItem item) => item.Image.Id;
        protected override IEnumerable<KeyValuePair<string, object?>> FilterQuery() => [];
        protected override void ReadFilter(Func<string, string?> get) { }
        protected override void ResetFilter() { }

        protected override Task<Result<MediaPage<ImageLibraryItem>>> QueryAsync(int page) =>
            Task.FromResult(Result.Success(new MediaPage<ImageLibraryItem>([], 0, 1, 24, [])));

        public (string? Text, bool Failed) Notice => (Message, IsError);

        public Task DeleteAsync(params string[] ids)
        {
            foreach (var id in ids) Selected.Add(id);
            return DeleteSelectionAsync();
        }
    }

    private sealed class ConfirmJs(bool accept) : IJSRuntime
    {
        public List<string> Asked { get; } = [];

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if (identifier == "appConfirm") Asked.Add((string)args![0]!);
            return new((TValue)(object)accept);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
    }

    private sealed class HistoryDouble(Func<Task<Result<int>>> respond) : IQueryHandler<GetMediaInHistoryCountQuery, int>
    {
        public List<GetMediaInHistoryCountQuery> Received { get; } = [];

        public Task<Result<int>> HandleAsync(GetMediaInHistoryCountQuery query, CancellationToken ct = default)
        {
            Received.Add(query);
            return respond();
        }
    }

    private sealed record Setup(
        FormHarness<Screen> Form, ConfirmJs Js, HistoryDouble History, CommandDouble<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> Delete);

    private static async Task<Setup> OpenAsync(Func<Task<Result<int>>> history, bool accept = true)
    {
        var js = new ConfirmJs(accept);
        var count = new HistoryDouble(history);
        var delete = new CommandDouble<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>(c =>
            Result.Success<IReadOnlyList<MediaDeleteResult>>([.. c.Ids.Select(id => new MediaDeleteResult(id, id, MediaDeleteStatus.Deleted, []))]));
        var form = await FormHarness<Screen>.StartAsync(services =>
        {
            services.AddSingleton<IJSRuntime>(js);
            services.AddSingleton<MediaModule>();
            services.AddSingleton<IQueryHandler<GetMediaInHistoryCountQuery, int>>(count);
            services.AddSingleton<ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>>(delete);
            services.AddSingleton<ICommandHandler<TagMediaCommand, int>>(new CommandDouble<TagMediaCommand, int>(_ => 0));
        });
        return new(form, js, count, delete);
    }

    [Fact]
    public async Task La_confirmacion_dice_cuantas_aparecen_en_versiones_antiguas_antes_de_borrar()
    {
        var (form, js, history, delete) = await OpenAsync(() => Task.FromResult<Result<int>>(2), accept: false);

        await form.RunAsync(() => form.Component.DeleteAsync("a", "b", "c"));

        Assert.Equal(["a", "b", "c"], Assert.Single(history.Received).Ids);
        Assert.EndsWith(MediaUseText.HistoryWarning(2), Assert.Single(js.Asked));
        Assert.Empty(delete.Received); // dijo que no
    }

    [Fact]
    public async Task Si_ninguna_aparece_en_el_historial_la_confirmacion_no_lo_menciona()
    {
        var (form, js, _, delete) = await OpenAsync(() => Task.FromResult<Result<int>>(0));

        await form.RunAsync(() => form.Component.DeleteAsync("a"));

        Assert.DoesNotContain("historial", Assert.Single(js.Asked));
        Assert.Single(delete.Received);
    }

    [Fact]
    public async Task Si_no_se_puede_leer_el_historial_se_avisa_y_no_se_borra_a_ciegas()
    {
        var (form, js, _, delete) = await OpenAsync(() => throw new TimeoutException("MongoDB no responde"));

        await form.RunAsync(() => form.Component.DeleteAsync("a")); // sin capturar, cerraría el circuito de Blazor

        Assert.True(form.Component.Notice.Failed);
        Assert.Equal("No se pudo completar la acción. Inténtalo de nuevo.", form.Component.Notice.Text);
        Assert.Empty(js.Asked);
        Assert.Empty(delete.Received);
    }

    [Fact]
    public async Task Pulsar_borrar_dos_veces_mientras_se_lee_el_historial_solo_pregunta_una_vez()
    {
        var reading = new TaskCompletionSource<Result<int>>();
        var (form, js, history, delete) = await OpenAsync(() => reading.Task);

        var first = form.RunAsync(() => form.Component.DeleteAsync("a"));
        var second = form.RunAsync(() => form.Component.DeleteAsync("a"));
        reading.SetResult(0);
        await Task.WhenAll(first, second);

        Assert.Single(history.Received);
        Assert.Single(js.Asked);
        Assert.Single(delete.Received);
    }
}
