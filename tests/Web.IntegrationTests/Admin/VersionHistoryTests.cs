using System.Net;
using Application.Common;
using Application.History;
using Application.Services;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Historial de versiones con la base real (cambio <c>fase-7-historial</c>).</summary>
[Collection(SiteCollection.Name)]
public class VersionHistoryTests(SiteFactory factory)
{
    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private static (string, string)[] Form(string slug, string text, string status = "Publicado") =>
    [
        ("Title", "Artículo con historial"), ("Slug", slug), ("Summary", "Resumen suficientemente largo para la prueba."),
        ("AuthorId", TestData.AutorId), ("Status", status), ("CategoryId", TestData.CategoriaId),
        ("BlocksJson", $$"""[{"type":"paragraph","text":"{{text}}"},{"type":"bullet-list","items":["Uno","<strong>Dos</strong>"]}]""")
    ];

    private async Task<Result<T>> QueryAsync<TQuery, T>(TQuery query) where TQuery : IQuery<T>
    {
        using var scope = factory.CreateSystemScope();
        return await scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, T>>().HandleAsync(query);
    }

    private async Task<RestoredVersion> RestoreAsync(VersionedContent kind, string id, int number)
    {
        using var scope = factory.CreateSystemScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<RestoreVersionCommand, RestoredVersion>>()
            .HandleAsync(new RestoreVersionCommand(kind, id, number));
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value;
    }

    [Fact]
    public async Task Editar_comparar_y_restaurar_un_articulo_publicado()
    {
        var slug = $"historial-{Guid.NewGuid():N}";
        using var editor = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        using var visitor = factory.CreatePublicClient();
        using (var created = await editor.PostFormAsync("/admin/articulos/nuevo", "/admin/articulos/nuevo", Form(slug, "Texto original correcto")))
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var id = (await Db.Articles.Find(a => a.Slug == slug).SingleAsync()).Id;
        try
        {
            var edit = $"/admin/articulos/editar/{id}";
            using (await editor.PostFormAsync(edit, edit, Form(slug, "Texto original equivocado"))) { }
            using (await editor.PostFormAsync(edit, edit, Form(slug, "Texto original equivocado"))) { } // sin cambios
            Assert.Contains("equivocado", await visitor.GetStringAsync($"/articulos/{slug}"));

            var view = (await QueryAsync<GetContentHistoryQuery, ContentHistoryView>(new(VersionedContent.Articulo, id))).Value;
            Assert.Equal([2, 1], view.Versions.Select(v => v.Number));
            Assert.Equal(2, view.Current); // la huella coincide después de pasar por MongoDB

            var diff = (await QueryAsync<CompareVersionQuery, VersionComparison>(new(VersionedContent.Articulo, id, 2, false))).Value;
            Assert.Equal(1, diff.ComparedWith);
            Assert.Empty(diff.Fields);
            Assert.Equal([ChangeKind.Modificado, ChangeKind.Igual], diff.Blocks.Select(b => b.Kind));

            Assert.Empty((await RestoreAsync(VersionedContent.Articulo, id, 1)).Notices);
            var html = await visitor.GetStringAsync($"/articulos/{slug}");
            Assert.Contains("Texto original correcto", html);
            Assert.Contains("<strong>Dos</strong>", html);

            var page = await editor.GetAsync($"/admin/articulos/{id}/historial");
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            Assert.Contains($"/admin/articulos/{id}/historial", await editor.GetStringAsync(edit));
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == id);
        }
    }

    [Fact]
    public async Task El_formulario_reenvia_las_etiquetas_para_no_borrarlas()
    {
        var article = await Db.Articles.Find(a => a.Tags.Count > 0).FirstAsync();
        using var editor = await AdminClient.SignInAsync(factory, AdminRole.Editor);

        var html = WebUtility.HtmlDecode(await editor.GetStringAsync($"/admin/articulos/editar/{article.Id}"));

        Assert.All(article.Tags, tag => Assert.Contains($"name=\"Tags\" value=\"{tag}\"", html));
    }

    [Fact]
    public async Task Una_pagina_fija_se_restaura_y_mantiene_su_direccion()
    {
        var before = await Db.Pages.Find(p => p.Slug == "politica-de-cookies").SingleAsync();
        try
        {
            using (var scope = factory.CreateSystemScope())
            {
                await scope.ServiceProvider.GetRequiredService<IPageService>().UpdateAsync(before.Id, new Application.DTOs.PageDto
                {
                    Title = "Otro título", Slug = before.Slug, Subtitle = before.Subtitle, Order = before.Order, ShowInFooter = before.ShowInFooter,
                    Blocks = [new Application.DTOs.ContentBlocks.ContentParagraphBlockDto { Text = "Cambiado por error" }]
                });
            }

            var view = (await QueryAsync<GetContentHistoryQuery, ContentHistoryView>(new(VersionedContent.Pagina, before.Id))).Value;
            Assert.Equal(VersionChange.Anterior, view.Versions[^1].Change);
            await RestoreAsync(VersionedContent.Pagina, before.Id, view.Versions[^1].Number);

            var restored = await Db.Pages.Find(p => p.Id == before.Id).SingleAsync();
            Assert.Equal((before.Title, before.Slug, before.Blocks.Count), (restored.Title, restored.Slug, restored.Blocks.Count));
        }
        finally
        {
            await Db.Pages.ReplaceOneAsync(p => p.Id == before.Id, before);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == before.Id);
        }
    }

    [Theory]
    [InlineData(AdminRole.Editor, "/admin/articulos/a00000000000000000000004/historial", HttpStatusCode.OK)]
    [InlineData(AdminRole.Editor, "/admin/articulos/a00000000000000000009999/historial", HttpStatusCode.NotFound)]
    [InlineData(AdminRole.Editor, "/admin/articulos/no-es-un-id/historial", HttpStatusCode.NotFound)]
    [InlineData(AdminRole.Autor, "/admin/articulos/a00000000000000000000004/historial", HttpStatusCode.Redirect)]
    [InlineData(AdminRole.Autor, "/admin/secciones/a00000000000000000000004/historial", HttpStatusCode.Redirect)]
    public async Task El_historial_solo_se_abre_a_quien_puede_editar(AdminRole role, string path, HttpStatusCode expected)
    {
        using var http = await AdminClient.SignInAsync(factory, role);
        using var response = await http.GetAsync(path);
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Conserva_las_ultimas_y_no_repite_numeros_con_guardados_a_la_vez()
    {
        var id = Domain.Common.EntityId.New();
        var repository = new ContentVersionRepository(Db);
        ContentVersion New(int i) => ContentVersion.Create(
            VersionedContent.Articulo, id, new ContentSnapshot { Title = $"v{i}", Blocks = [new ContentParagraphBlock { Text = RichText.Create("a", "a") }] },
            $"{i}", false, VersionChange.Edicion, null, "ana", DateTime.UtcNow);
        try
        {
            for (var i = 0; i < ContentVersion.MaxPerContent; i++) await repository.AppendAsync(New(i));
            await Task.WhenAll(repository.AppendAsync(New(100)), repository.AppendAsync(New(101)), repository.AppendAsync(New(102)));

            var numbers = (await repository.GetAllAsync(VersionedContent.Articulo, id)).Select(v => v.Number).ToList();
            Assert.Equal(Enumerable.Range(4, ContentVersion.MaxPerContent).Reverse(), numbers);
        }
        finally
        {
            await repository.DeleteAllAsync(VersionedContent.Articulo, id);
        }
    }
}
