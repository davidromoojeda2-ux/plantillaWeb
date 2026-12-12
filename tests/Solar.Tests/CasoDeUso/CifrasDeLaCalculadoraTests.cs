using Application;
using Application.Common;
using Application.Interfaces;
using Application.Security;
using Application.Solar;
using Domain.Entities;
using Domain.Solar;
using Infrastructure.Solar;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Solar.Tests.CasoDeUso;

/// <summary>Los agentes proponen, las personas aprueban y firman (ADR-013).</summary>
public class CifrasDeLaCalculadoraTests
{
    private static readonly EmbeddedSolarParametersFile Archivo = new();
    private static readonly ArchivoDePrueba Base = new(Archivo);
    private static readonly EmbeddedSolarProductionCatalog Catalogo = new();
    private const string Fuente = "https://www.omie.es/es/market-results";

    private readonly CifrasEnMemoria _repositorio = new();
    private readonly AuditoriaEnMemoria _auditoria = new();
    private readonly ActorFijo _actor = new(Actor.Agent("k1", "Agente de cifras", [ApiScopes.SolarRead, ApiScopes.SolarPropose]));
    private readonly RelojMovil _reloj = new(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));
    private readonly ServiceProvider _servicios;

    public CifrasDeLaCalculadoraTests() =>
        _servicios = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddSingleton<ISolarProductionCatalog>(Catalogo)
            .AddSingleton<ISolarParametersFile>(Base)
            .AddSingleton<ISolarFigureRepository>(_repositorio)
            .AddSingleton<IAuditTrail>(_auditoria)
            .AddSingleton<ICurrentActor>(_actor)
            .AddSingleton<TimeProvider>(_reloj)
            .AddSingleton(Usuarios())
            .BuildServiceProvider();

    /// <summary>La firma lleva el nombre visible, nunca el usuario de acceso.</summary>
    private static IAdminUserRepository Usuarios()
    {
        var usuarios = new Mock<IAdminUserRepository>();
        usuarios.Setup(u => u.GetByIdAsync("u1")).ReturnsAsync(Usuario("ana", "Ana"));
        usuarios.Setup(u => u.GetByIdAsync("u3")).ReturnsAsync(Usuario("luis", "Luis"));
        usuarios.Setup(u => u.GetByIdAsync("u2")).ReturnsAsync(Usuario("eva", "Eva"));
        return usuarios.Object;
    }

    private static AdminUser Usuario(string usuario, string nombre) =>
        AdminUser.Create(usuario, $"{usuario}@example.test", nombre, AdminRole.Editor, "hash", DateTime.UtcNow);

    private static Actor Editora => Actor.User("u1", "ana", AdminRole.Editor);

    private static ProposeSolarFigureCommand Precio(decimal valor, DateOnly? consultado = null) => new(
        SolarAssumptionIds.EnergyPrice, SolarFigureField.Value, valor, null, "OMIE y peajes vigentes", Fuente,
        consultado ?? new DateOnly(2026, 12, 11), "La tarifa media ha subido");

    private async Task<Result<T>> Ejecutar<T>(ICommand<T> comando)
    {
        using var ambito = _servicios.CreateScope();
        var tipo = typeof(ICommandHandler<,>).MakeGenericType(comando.GetType(), typeof(T));
        dynamic caso = ambito.ServiceProvider.GetRequiredService(tipo);
        return await caso.HandleAsync((dynamic)comando, CancellationToken.None);
    }

    private async Task<SolarFiguresOverview> Resumen()
    {
        using var ambito = _servicios.CreateScope();
        var caso = ambito.ServiceProvider.GetRequiredService<IQueryHandler<GetSolarFiguresQuery, SolarFiguresOverview>>();
        return (await caso.HandleAsync(new GetSolarFiguresQuery())).Value;
    }

    private Task<SolarParameterSet> Vigentes() => _servicios.GetRequiredService<ISolarParametersSource>().GetAsync().AsTask();

    [Fact]
    public async Task Proponer_deja_la_propuesta_pendiente_con_su_efecto_y_no_cambia_las_cifras()
    {
        var propuesta = (await Ejecutar(Precio(0.25m))).Value;

        Assert.Equal(SolarProposalStatus.Pending, propuesta.Status);
        Assert.True(propuesta.ProposedByAgent);
        Assert.Equal((0.20m, 0.25m), (propuesta.CurrentNumber, propuesta.Number));
        // Con la misma factura, una luz más cara supone menos kWh: el ahorro del ejemplo cambia.
        Assert.NotEqual(propuesta.Impact!.CurrentAnnualSaving, propuesta.Impact.ProposedAnnualSaving);
        Assert.Empty(_repositorio.Versiones);
        Assert.Equal(0.20m, (await Vigentes()).Values.EnergyPrice);
        Assert.Equal(AuditAction.SolarFigureProposed, Assert.Single(_auditoria.Acciones));
    }

    [Fact]
    public async Task Una_cifra_fuera_de_rango_no_llega_a_la_cola()
    {
        var resultado = await Ejecutar(Precio(2m));

        Assert.Equal(ErrorType.Validation, resultado.Error!.Type);
        Assert.Contains("precioEnergia", resultado.Error.Message);
        Assert.Empty(_repositorio.Propuestas);
    }

    [Fact]
    public async Task Proponer_dos_veces_lo_mismo_es_un_conflicto()
    {
        await Ejecutar(Precio(0.25m));

        Assert.Equal(ErrorType.Conflict, (await Ejecutar(Precio(0.25m))).Error!.Type);
        Assert.Single(_repositorio.Propuestas);
    }

    [Fact]
    public async Task El_mismo_valor_solo_se_propone_para_poner_al_dia_la_fuente()
    {
        var precio = Archivo.Get().Values.EnergyPrice;

        Assert.Equal(ErrorType.Validation, (await Ejecutar(Precio(precio, ArchivoDePrueba.Consultado))).Error!.Type);
        Assert.True((await Ejecutar(Precio(precio, ArchivoDePrueba.Consultado.AddDays(2)))).IsSuccess);
    }

    [Fact]
    public async Task Sin_el_ambito_de_proponer_no_se_propone()
    {
        _actor.Actor = Actor.Agent("k2", "Solo lectura", [ApiScopes.SolarRead]);

        Assert.Equal(ErrorType.Forbidden, (await Ejecutar(Precio(0.25m))).Error!.Type);
    }

    [Fact]
    public async Task Aprobar_crea_la_version_la_aplica_al_momento_y_deja_sin_efecto_las_demas_del_mismo_dato()
    {
        var primera = (await Ejecutar(Precio(0.25m))).Value;
        var segunda = (await Ejecutar(Precio(0.24m))).Value;
        var otra = (await Ejecutar(new ProposeSolarFigureCommand(
            SolarAssumptionIds.SurplusPrice, SolarFigureField.Value, 0.05m, null, "OMIE", Fuente, new DateOnly(2026, 12, 11), "Excedentes"))).Value;
        await Vigentes(); // el lector ya tiene las cifras en caché
        _actor.Actor = Editora;

        Assert.Equal(1, (await Ejecutar(new ApproveSolarProposalCommand(primera.Id))).Value);

        Assert.Equal(0.25m, (await Vigentes()).Values.EnergyPrice);
        var version = Assert.Single(_repositorio.Versiones);
        Assert.Equal((primera.Id, "Ana", false), (version.ProposalId, version.CreatedBy, version.IsReviewed));
        Assert.Equal(SolarProposalStatus.Approved, _repositorio.Propuesta(primera.Id).Status);
        Assert.Equal(SolarProposalStatus.Superseded, _repositorio.Propuesta(segunda.Id).Status);
        Assert.Equal(SolarProposalStatus.Pending, _repositorio.Propuesta(otra.Id).Status);
    }

    [Fact]
    public async Task Ningun_agente_aprueba_ni_firma_aunque_tenga_todos_los_permisos()
    {
        var propuesta = (await Ejecutar(Precio(0.25m))).Value;
        _actor.Actor = new Actor(ActorKind.Agent, "k3", "Agente", RolePermissions.All);

        Assert.Equal(ErrorType.Forbidden, (await Ejecutar(new ApproveSolarProposalCommand(propuesta.Id))).Error!.Type);
        Assert.Equal(ErrorType.Forbidden, (await Ejecutar(new RejectSolarProposalCommand(propuesta.Id, null))).Error!.Type);
        Assert.Equal(ErrorType.Forbidden, (await Ejecutar(new SignSolarFiguresCommand(0, true))).Error!.Type);
        Assert.Empty(_repositorio.Versiones);
    }

    [Fact]
    public async Task Una_autora_no_ve_ni_aprueba_las_cifras()
    {
        Assert.False(RolePermissions.For(AdminRole.Autor).Contains(Permission.SolarFiguresView));
        Assert.True(RolePermissions.For(AdminRole.Editor).IsSupersetOf(
            [Permission.SolarFiguresView, Permission.SolarFiguresPropose, Permission.SolarFiguresApprove]));
        Assert.DoesNotContain(Permission.SolarFiguresApprove, RolePermissions.ForScopes(ApiScopes.All));

        var propuesta = (await Ejecutar(Precio(0.25m))).Value;
        _actor.Actor = Actor.User("u2", "Eva", AdminRole.Autor);
        Assert.Equal(ErrorType.Forbidden, (await Ejecutar(new ApproveSolarProposalCommand(propuesta.Id))).Error!.Type);
    }

    [Fact]
    public async Task Si_otra_persona_se_adelanta_la_aprobacion_es_un_conflicto_y_la_propuesta_sigue_pendiente()
    {
        var propuesta = (await Ejecutar(Precio(0.25m))).Value;
        _actor.Actor = Editora;
        _repositorio.NumeroOcupado = true;

        Assert.Equal(ErrorType.Conflict, (await Ejecutar(new ApproveSolarProposalCommand(propuesta.Id))).Error!.Type);
        Assert.Equal(SolarProposalStatus.Pending, _repositorio.Propuesta(propuesta.Id).Status);
    }

    [Fact]
    public async Task Firmar_exige_confirmar_y_revisar_la_ultima_version()
    {
        _actor.Actor = Editora;

        Assert.Equal(ErrorType.Validation, (await Ejecutar(new SignSolarFiguresCommand(0, false))).Error!.Type);
        Assert.Equal(ErrorType.Conflict, (await Ejecutar(new SignSolarFiguresCommand(3, true))).Error!.Type);
        Assert.Equal(1, (await Ejecutar(new SignSolarFiguresCommand(0, true))).Value);

        var vigentes = await Vigentes();
        Assert.Equal(("Ana", new DateOnly(2026, 12, 12)), (vigentes.ReviewedBy, vigentes.ReviewedOn));
    }

    [Fact]
    public async Task Sobre_cifras_firmadas_quien_aprueba_firma_la_version_nueva()
    {
        _actor.Actor = Editora;
        await Ejecutar(new SignSolarFiguresCommand(0, true));
        var propuesta = (await Ejecutar(Precio(0.25m))).Value;
        _actor.Actor = Actor.User("u3", "luis", AdminRole.Administrador);

        await Ejecutar(new ApproveSolarProposalCommand(propuesta.Id));

        Assert.Equal("Luis", (await Vigentes()).ReviewedBy);
    }

    [Fact]
    public async Task Rechazar_guarda_quien_y_por_que()
    {
        var propuesta = (await Ejecutar(Precio(0.25m))).Value;
        _actor.Actor = Editora;

        Assert.True((await Ejecutar(new RejectSolarProposalCommand(propuesta.Id, "La fuente es de otro año"))).IsSuccess);

        var rechazada = _repositorio.Propuesta(propuesta.Id);
        Assert.Equal((SolarProposalStatus.Rejected, "Ana", "La fuente es de otro año"), (rechazada.Status, rechazada.DecidedBy, rechazada.DecisionNote));
        Assert.Empty(_repositorio.Versiones);
    }

    [Fact]
    public async Task Los_avisos_dicen_que_falta_la_firma_que_la_ayuda_vence_y_que_hay_propuestas()
    {
        await Ejecutar(Precio(0.25m));

        var resumen = await Resumen();

        Assert.Contains(resumen.Warnings, w => w.Kind == SolarFiguresWarningKind.Unsigned);
        Assert.Contains(resumen.Warnings, w => w.Kind == SolarFiguresWarningKind.AidEnding && w.Message.Contains("vence en 19 días"));
        Assert.Contains(resumen.Warnings, w => w.Kind == SolarFiguresWarningKind.PendingProposals);
        Assert.DoesNotContain(resumen.Warnings, w => w.Kind == SolarFiguresWarningKind.StaleSource);
        Assert.NotNull(Assert.Single(resumen.Pending).Impact);
        Assert.Equal(0, Assert.Single(resumen.History).Number);
        Assert.Equal(Archivo.Get().Assumptions.Count, resumen.Values.Count);
    }

    [Fact]
    public async Task Los_precios_de_la_luz_se_revisan_cada_60_dias_y_el_resto_cada_ano()
    {
        _reloj.Ahora = new DateTimeOffset(2027, 2, 15, 10, 0, 0, TimeSpan.Zero);

        var resumen = await Resumen();

        var antiguos = resumen.Warnings.Where(w => w.Kind == SolarFiguresWarningKind.StaleSource).Select(w => w.TargetId).ToList();
        Assert.Equal([SolarAssumptionIds.EnergyPrice, SolarAssumptionIds.SurplusPrice], antiguos);
        Assert.Contains(resumen.Warnings, w => w.Kind == SolarFiguresWarningKind.AidExpired);
    }

    [Fact]
    public async Task Sin_base_de_datos_la_calculadora_sigue_con_las_ultimas_cifras()
    {
        _repositorio.Falla = true;

        Assert.Equal(Archivo.Get().Values.EnergyPrice, (await Vigentes()).Values.EnergyPrice);
    }

    [Fact]
    public async Task Una_version_que_ya_no_encaja_con_el_archivo_no_se_usa()
    {
        var hoy = new DateOnly(2026, 12, 12);
        _repositorio.Versiones.Add(Base.Initial.Apply(
            new SolarFigureChange(new SolarFigureTarget(SolarAssumptionIds.EnergyPrice, SolarFigureField.Value), 2m, null, "X", Fuente, hoy),
            "Ana", DateTime.UtcNow, hoy, null));

        Assert.Equal(Archivo.Get().Values.EnergyPrice, (await Vigentes()).Values.EnergyPrice);
    }

    private sealed class CifrasEnMemoria : ISolarFigureRepository
    {
        public List<SolarFigureVersion> Versiones { get; } = [];
        public List<SolarFigureProposal> Propuestas { get; } = [];
        public bool NumeroOcupado { get; set; }
        public bool Falla { get; set; }

        public SolarFigureProposal Propuesta(string id) => Propuestas.Single(p => p.Id == id);

        public Task<SolarFigureVersion?> GetLatestVersionAsync(CancellationToken ct = default) =>
            Falla ? throw new TimeoutException("Sin base de datos") : Task.FromResult(Versiones.MaxBy(v => v.Number));

        public Task<List<SolarFigureVersion>> GetVersionsAsync(int limit, CancellationToken ct = default) =>
            Task.FromResult(Versiones.OrderByDescending(v => v.Number).Take(limit).ToList());

        public Task<bool> TryAppendVersionAsync(SolarFigureVersion version, CancellationToken ct = default)
        {
            if (NumeroOcupado || Versiones.Any(v => v.Number == version.Number)) return Task.FromResult(false);
            Versiones.Add(version);
            return Task.FromResult(true);
        }

        public Task<SolarFigureProposal?> GetProposalAsync(string id, CancellationToken ct = default) =>
            Task.FromResult(Propuestas.FirstOrDefault(p => p.Id == id));

        public Task<List<SolarFigureProposal>> GetPendingProposalsAsync(CancellationToken ct = default) =>
            Task.FromResult(Propuestas.Where(p => p.Status == SolarProposalStatus.Pending).OrderBy(p => p.CreatedAt).ToList());

        public Task<List<SolarFigureProposal>> GetDecidedProposalsAsync(int limit, CancellationToken ct = default) =>
            Task.FromResult(Propuestas.Where(p => p.Status != SolarProposalStatus.Pending).Take(limit).ToList());

        public Task AddProposalAsync(SolarFigureProposal proposal, CancellationToken ct = default)
        {
            Propuestas.Add(proposal);
            return Task.CompletedTask;
        }

        public Task UpdateProposalAsync(SolarFigureProposal proposal, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class AuditoriaEnMemoria : IAuditTrail
    {
        public List<AuditAction> Acciones { get; } = [];

        public Task RecordAsync(AuditAction action, string? targetId, string? summary, CancellationToken ct = default)
        {
            Acciones.Add(action);
            return Task.CompletedTask;
        }

        public Task RecordAsync(Actor actor, AuditAction action, string? targetId, string? summary, CancellationToken ct = default) =>
            RecordAsync(action, targetId, summary, ct);
    }

    private sealed class ActorFijo(Actor actor) : ICurrentActor
    {
        public Actor Actor { get; set; } = actor;

        public ValueTask<Actor> GetAsync(CancellationToken ct = default) => ValueTask.FromResult(Actor);
    }

    private sealed class RelojMovil(DateTimeOffset ahora) : TimeProvider
    {
        public DateTimeOffset Ahora { get; set; } = ahora;

        public override DateTimeOffset GetUtcNow() => Ahora;
    }
}
