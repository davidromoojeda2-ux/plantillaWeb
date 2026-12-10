using Application.ApiKeys;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Moq;

namespace CasosDeUso.Tests.ClavesApi;

public class ApiKeyTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private readonly List<ApiKey> _store = [];
    private readonly Mock<IApiKeyRepository> _repo = new();

    public ApiKeyTests()
    {
        _repo.Setup(r => r.InsertAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()))
            .Callback((ApiKey k, CancellationToken _) => _store.Add(k)).Returns(Task.CompletedTask);
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string id, CancellationToken _) => _store.FirstOrDefault(k => k.Id == id));
        _repo.Setup(r => r.GetByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string hash, CancellationToken _) => _store.FirstOrDefault(k => k.Hash == hash));
    }

    private async Task<string> CreateAsync(DateTime? expiresAt = null)
    {
        var result = await new CreateApiKeyHandler(_repo.Object, new FixedClock(Now))
            .HandleAsync(new CreateApiKeyCommand(" Claude ", [ApiScopes.ContentRead], expiresAt, "admin"));
        return result.Value.Secret;
    }

    private Task<Application.Common.Result<ApiKeyIdentity>> AuthenticateAsync(string? secret, DateTime? at = null) =>
        new AuthenticateApiKeyHandler(_repo.Object, new FixedClock(at ?? Now)).HandleAsync(new AuthenticateApiKeyCommand(secret));

    [Fact]
    public async Task Crear_guarda_el_hash_y_nunca_la_clave()
    {
        var secret = await CreateAsync();

        var key = Assert.Single(_store);
        Assert.Equal("Claude", key.Name);
        Assert.NotEqual(secret, key.Hash);
        Assert.DoesNotContain(secret, key.Hash);
        Assert.StartsWith(key.Prefix, secret);
        Assert.True(key.Prefix.Length < secret.Length / 2);
    }

    [Fact]
    public async Task Una_clave_valida_devuelve_su_identidad_y_anota_el_uso()
    {
        var result = await AuthenticateAsync(await CreateAsync());

        Assert.Equal("Claude", result.Value.Name);
        Assert.Equal([ApiScopes.ContentRead], result.Value.Scopes);
        _repo.Verify(r => r.TouchLastUsedAsync(result.Value.Id, Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("una_corta")]
    public async Task Lo_que_no_parece_una_clave_se_rechaza_sin_consultar(string? secret)
    {
        Assert.True((await AuthenticateAsync(secret)).IsFailure);
        _repo.Verify(r => r.GetByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Una_clave_revocada_deja_de_valer()
    {
        var secret = await CreateAsync();
        await new RevokeApiKeyHandler(_repo.Object, new FixedClock(Now)).HandleAsync(new RevokeApiKeyCommand(_store[0].Id));

        Assert.True((await AuthenticateAsync(secret)).IsFailure);
    }

    [Fact]
    public async Task Una_clave_caduca_justo_en_su_fecha()
    {
        var secret = await CreateAsync(Now.AddDays(1));

        Assert.True((await AuthenticateAsync(secret, Now.AddDays(1).AddSeconds(-1))).IsSuccess);
        Assert.True((await AuthenticateAsync(secret, Now.AddDays(1))).IsFailure);
    }

    [Fact]
    public void Una_clave_necesita_nombre_permisos_conocidos_y_caducidad_futura()
    {
        static ApiKey Create(string? name, string[] scopes, DateTime? expires = null) =>
            ApiKey.Create(name, scopes, "una_", "hash", "admin", expires, Now);

        Assert.Throws<DomainValidationException>(() => Create(" ", [ApiScopes.ContentRead]));
        Assert.Throws<DomainValidationException>(() => Create("x", []));
        Assert.Throws<DomainValidationException>(() => Create("x", ["content:delete"]));
        Assert.Throws<DomainValidationException>(() => Create("x", [ApiScopes.ContentRead], Now));
    }

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now, TimeSpan.Zero);
    }
}
