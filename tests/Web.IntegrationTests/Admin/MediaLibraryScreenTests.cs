using Application.Common;
using Application.Media;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using paginaWeb.Components.Admin.Media;

namespace Web.IntegrationTests.Admin;

/// <summary>Lo que comparten las bibliotecas de medios (cambio <c>fase-7-biblioteca-medios</c>).</summary>
public class MediaLibraryScreenTests
{
    /// <summary>Una biblioteca de pruebas cuyas consultas terminan cuando la prueba lo decide.</summary>
    private sealed class HeldLibrary : MediaLibraryScreen<string>
    {
        public static Dictionary<int, TaskCompletionSource<Result<MediaPage<string>>>> Held { get; } = [];

        protected override MediaKind Kind => MediaKind.Image;
        protected override string Singular => "imagen";
        protected override string Plural => "imágenes";
        protected override string IdOf(string item) => item;
        protected override Task<Result<MediaPage<string>>> QueryAsync(int page) => Held[page].Task;
        protected override IEnumerable<KeyValuePair<string, object?>> FilterQuery() => [];
        protected override void ReadFilter(Func<string, string?> get) { }
        protected override void ResetFilter() { }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) { }

        public Task RefreshNowAsync() => RefreshAsync();
        public Task GoToAsync(int page) => GoToPageAsync(page);
        public int CurrentPage => Page;
        public IReadOnlyList<string> Items => Library?.Items ?? [];
    }

    private static Result<MediaPage<string>> Page(int page, params string[] items) =>
        Result.Success(new MediaPage<string>(items, 24, page, 12, []));

    [Fact]
    public async Task Una_recarga_vieja_no_pisa_la_pagina_que_se_acaba_de_pedir()
    {
        HeldLibrary.Held[1] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        HeldLibrary.Held[2] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var starting = FormHarness<HeldLibrary>.StartAsync(services =>
        {
            services.AddSingleton<MediaModule>();
            services.AddSingleton<IQueryHandler<GetMediaInHistoryCountQuery, int>>(new QueryDouble<GetMediaInHistoryCountQuery, int>(_ => 0));
            services.AddSingleton<ICommandHandler<TagMediaCommand, int>>(new CommandDouble<TagMediaCommand, int>(_ => 0));
            services.AddSingleton<ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>>(
                new CommandDouble<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>(_ => Result.Success<IReadOnlyList<MediaDeleteResult>>([])));
        });
        // El primer pintado pide la página 1: se suelta para partir de una biblioteca cargada.
        HeldLibrary.Held[1].SetResult(Page(1, "p1-a"));
        var screen = await starting;

        HeldLibrary.Held[1] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var refresh = screen.RunAsync(screen.Component.RefreshNowAsync); // una recarga en vivo, con la página 1
        var go = screen.RunAsync(() => screen.Component.GoToAsync(2));    // la persona pasa a la 2
        HeldLibrary.Held[2].SetResult(Page(2, "p2-a"));
        await go;
        HeldLibrary.Held[1].SetResult(Page(1, "p1-b"));                   // la vieja termina la última
        await refresh;

        Assert.Equal(2, screen.Component.CurrentPage);
        Assert.Equal(["p2-a"], screen.Component.Items);
    }
}
