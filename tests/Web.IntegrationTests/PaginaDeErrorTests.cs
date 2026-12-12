using System.Net;
using AngleSharp.Html.Parser;
using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>La página de error responde 500 sea cual sea el método de la petición que falló.</summary>
[Collection(SiteCollection.Name)]
public class PaginaDeErrorTests(SiteFactory factory)
{
    private sealed class Throwing : ICommandHandler<SubmitCommentCommand, Unit>
    {
        public Task<Result<Unit>> HandleAsync(SubmitCommentCommand command, CancellationToken ct = default) =>
            throw new InvalidOperationException("MongoDB no responde");
    }

    [Fact]
    public async Task Una_excepcion_en_un_POST_responde_500_con_la_pagina_de_error_y_no_405()
    {
        await using var site = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<ICommandHandler<SubmitCommentCommand, Unit>, Throwing>()));
        using var http = site.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(SiteFactory.BaseUrl), AllowAutoRedirect = false
        });

        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync($"/articulos/{TestData.ArticuloSlug}"));
        var token = page.QuerySelector("input[name='__RequestVerificationToken']")!.GetAttribute("value")!;

        using var response = await http.PostAsync("/articulos/comentar", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["articleSlug"] = TestData.ArticuloSlug,
            ["AuthorName"] = "Ana",
            ["Content"] = "Un comentario de prueba"
        }));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("No se ha podido procesar tu solicitud", await response.Content.ReadAsStringAsync());
    }
}
