using Application.Common;
using Application.Exceptions;
using Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace CasosDeUso.Tests.Comun;

public sealed record EchoCommand(string Text, string? Fail = null) : ICommand<string>;

public sealed class EchoHandler : ICommandHandler<EchoCommand, string>
{
    public Task<Result<string>> HandleAsync(EchoCommand command, CancellationToken ct = default) =>
        command.Fail switch
        {
            "validation" => throw new DomainValidationException("Texto no válido.", "Text"),
            "conflict" => throw new ConflictException("Ya existe.", "Text"),
            "notfound" => throw new NotFoundException("Eco", "1"),
            "technical" => throw new InvalidOperationException("Fallo técnico."),
            _ => Task.FromResult<Result<string>>(command.Text)
        };
}

public sealed record CountQuery : IQuery<int>;

public sealed class CountHandler : IQueryHandler<CountQuery, int>
{
    public Task<Result<int>> HandleAsync(CountQuery query, CancellationToken ct = default) =>
        Task.FromResult<Result<int>>(3);
}

public sealed class UseCaseRegistrationTests
{
    private static IServiceProvider Build() =>
        new ServiceCollection()
            .AddLogging()
            .AddUseCases(typeof(UseCaseRegistrationTests).Assembly)
            .BuildServiceProvider();

    [Fact]
    public async Task Registra_comandos_y_consultas_del_ensamblado()
    {
        using var scope = Build().CreateScope();

        var echo = await scope.ServiceProvider.GetRequiredService<ICommandHandler<EchoCommand, string>>()
            .HandleAsync(new EchoCommand("hola"));
        var count = await scope.ServiceProvider.GetRequiredService<IQueryHandler<CountQuery, int>>()
            .HandleAsync(new CountQuery());

        Assert.Equal("hola", echo.Value);
        Assert.Equal(3, count.Value);
    }

    [Theory]
    [InlineData("validation", ErrorType.Validation, "Text")]
    [InlineData("conflict", ErrorType.Conflict, "Text")]
    [InlineData("notfound", ErrorType.NotFound, null)]
    public async Task Las_excepciones_de_negocio_se_convierten_en_errores(string fail, ErrorType type, string? field)
    {
        using var scope = Build().CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<EchoCommand, string>>();

        var result = await handler.HandleAsync(new EchoCommand("x", fail));

        Assert.True(result.IsFailure);
        Assert.Equal(type, result.Error!.Type);
        Assert.Equal(field, result.Error.Field);
    }

    [Fact]
    public async Task Las_excepciones_tecnicas_no_se_ocultan()
    {
        using var scope = Build().CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<EchoCommand, string>>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(new EchoCommand("x", "technical")));
    }
}
