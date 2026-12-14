using Application.Common;
using Application.Interfaces;
using Application.Security;
using Application.Users;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Usuarios;

public class UserManagementTests
{
    private const string Password = "una clave bien larga";
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private readonly List<AdminUser> _store = [];
    private readonly Mock<IAdminUserRepository> _repo = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IAuditTrail> _audit = new();

    public UserManagementTests()
    {
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns((string p) => "hash:" + p);
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns((string p, string hash) => hash == "hash:" + p);
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _store.ToList());
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((string id) => _store.FirstOrDefault(u => u.Id == id));
        _repo.Setup(r => r.GetByUsernameAsync(It.IsAny<string>()))
            .ReturnsAsync((string name) => _store.FirstOrDefault(u => u.Username == name && u.IsActive));
        _repo.Setup(r => r.InsertAsync(It.IsAny<AdminUser>())).Callback((AdminUser u) => _store.Add(u)).Returns(Task.CompletedTask);
    }

    private AdminUser Add(string username, AdminRole role, bool temporary = false)
    {
        var user = AdminUser.Create(username, $"{username}@example.com", username, role, "hash:" + Password, Now);
        if (!temporary) user.CambiarContrasena("hash:" + Password, temporal: false);
        _store.Add(user);
        return user;
    }

    private PasswordCheck Check() => new(_repo.Object, _hasher.Object, _audit.Object, new FixedClock(Now));

    private Task<Result<AdminSession>> SignInAsync(string username, string password) =>
        new SignInHandler(_repo.Object, _hasher.Object, Check(), _audit.Object, new FixedClock(Now))
            .HandleAsync(new SignInCommand(username, password));

    private Task<Result<AdminSession>> ChangeAsync(AdminUser user, string current, string next) =>
        new ChangeOwnPasswordHandler(_repo.Object, _hasher.Object, Check(), FakeActor.User(user.Role, user.Id), _audit.Object)
            .HandleAsync(new ChangeOwnPasswordCommand(current, next));

    [Fact]
    public async Task El_alta_devuelve_una_contrasena_temporal_que_hay_que_cambiar()
    {
        var result = await new CreateAdminUserHandler(_repo.Object, _hasher.Object, _audit.Object, new FixedClock(Now))
            .HandleAsync(new CreateAdminUserCommand("Lucia", "Lucía", "lucia@example.com", AdminRole.Autor));

        Assert.Null(PasswordRules.Check(result.Value.Password, result.Value.Username));
        var session = await SignInAsync("lucia", result.Value.Password);
        Assert.True(session.Value.MustChangePassword);
        Assert.Empty(session.Value.ToActor().Permissions);
    }

    [Theory]
    [InlineData("ANA", "otra@example.com")]
    [InlineData("otra", "ANA@example.com")]
    public async Task No_se_repiten_usuario_ni_correo(string username, string email)
    {
        Add("ana", AdminRole.Administrador);

        var result = await new CreateAdminUserHandler(_repo.Object, _hasher.Object, _audit.Object, new FixedClock(Now))
            .HandleAsync(new CreateAdminUserCommand(username, "Otra", email, AdminRole.Autor));

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task No_se_puede_desactivar_la_cuenta_propia_ni_la_del_ultimo_administrador()
    {
        var admin = Add("ana", AdminRole.Administrador);

        var own = await new SetAdminUserActiveHandler(_repo.Object, FakeActor.User(AdminRole.Administrador, admin.Id), _audit.Object)
            .HandleAsync(new SetAdminUserActiveCommand(admin.Id, false));
        var last = await new UpdateAdminUserHandler(_repo.Object, FakeActor.System, _audit.Object)
            .HandleAsync(new UpdateAdminUserCommand(admin.Id, "Ana", admin.Email, AdminRole.Editor));

        Assert.True(own.IsFailure);
        Assert.True(last.IsFailure);
        Assert.True(admin is { IsActive: true, Role: AdminRole.Administrador });
    }

    [Fact]
    public async Task Cambiar_el_rol_cierra_las_sesiones()
    {
        Add("ana", AdminRole.Administrador);
        var editor = Add("eva", AdminRole.Editor);
        var session = AdminSession.From(editor);

        await new UpdateAdminUserHandler(_repo.Object, FakeActor.System, _audit.Object)
            .HandleAsync(new UpdateAdminUserCommand(editor.Id, "Eva", editor.Email, AdminRole.Autor));

        var check = await new GetAdminSessionHandler(_repo.Object)
            .HandleAsync(new GetAdminSessionQuery(session.UserId, session.SecurityStamp));
        Assert.True(check.IsFailure);
    }

    [Fact]
    public async Task Cinco_fallos_bloquean_la_cuenta()
    {
        var user = Add("ana", AdminRole.Administrador);
        _repo.Setup(r => r.IncrementFailedLoginsAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(5);

        Assert.True((await SignInAsync("ana", "mal")).IsFailure);

        _repo.Verify(r => r.LockAsync(user.Id, Now.AddMinutes(15), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task El_error_es_el_mismo_exista_o_no_la_cuenta()
    {
        Add("ana", AdminRole.Administrador);

        Assert.Equal((await SignInAsync("ana", "mal")).Error, (await SignInAsync("nadie", "mal")).Error);
    }

    [Fact]
    public async Task Quien_entra_con_la_contrasena_inicial_conocida_debe_cambiarla()
    {
        var user = Add("ana", AdminRole.Administrador);
        user.CambiarContrasena("hash:" + PasswordRules.KnownInitialPassword, temporal: false);

        Assert.True((await SignInAsync("ana", PasswordRules.KnownInitialPassword)).Value.MustChangePassword);
    }

    [Theory]
    [InlineData("otra clave", "una clave nueva larga")] // la actual no coincide
    [InlineData(Password, "corta")]
    [InlineData(Password, Password)]
    [InlineData(Password, "ana-y-su-contraseña")]
    [InlineData(Password, "aaaaaaaaaaaaaaaa")]
    public async Task Cambiar_la_contrasena_con_datos_no_validos_falla(string current, string next)
    {
        Assert.True((await ChangeAsync(Add("ana", AdminRole.Autor), current, next)).IsFailure);
    }

    [Fact]
    public async Task Cambiar_la_contrasena_quita_la_pendiente_e_invalida_el_sello()
    {
        var user = Add("ana", AdminRole.Autor, temporary: true);
        var previous = user.SecurityStamp;

        var result = await ChangeAsync(user, Password, "una clave nueva larga");

        Assert.False(result.Value.MustChangePassword);
        Assert.NotEqual(previous, result.Value.SecurityStamp);
    }

    [Fact]
    public async Task Salir_cambia_el_sello_y_ninguna_copia_de_la_sesion_sigue_valiendo()
    {
        var user = Add("ana", AdminRole.Editor);
        var session = AdminSession.From(user);

        var result = await new SignOutHandler(_repo.Object, FakeActor.User(user.Role, user.Id), _audit.Object)
            .HandleAsync(new SignOutCommand());

        Assert.True(result.IsSuccess);
        Assert.NotEqual(session.SecurityStamp, user.SecurityStamp);
        _repo.Verify(r => r.UpdateAsync(user, It.IsAny<CancellationToken>()), Times.Once);
        var check = await new GetAdminSessionHandler(_repo.Object)
            .HandleAsync(new GetAdminSessionQuery(session.UserId, session.SecurityStamp));
        Assert.True(check.IsFailure);
        _audit.Verify(a => a.RecordAsync(AuditAction.SignedOut, user.Id, user.Username, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Con_la_contrasena_pendiente_tambien_se_puede_salir()
    {
        var user = Add("ana", AdminRole.Editor, temporary: true);
        var previous = user.SecurityStamp;
        var withoutPermissions = new FakeActor(AdminSession.From(user).ToActor());

        var result = await new SignOutHandler(_repo.Object, withoutPermissions, _audit.Object).HandleAsync(new SignOutCommand());

        Assert.True(result.IsSuccess);
        Assert.NotEqual(previous, user.SecurityStamp);
    }

    [Fact]
    public async Task Salir_sin_una_cuenta_del_panel_no_cambia_nada()
    {
        var user = Add("ana", AdminRole.Editor);
        var previous = user.SecurityStamp;

        foreach (var actor in new[] { new FakeActor(Actor.Anonymous), FakeActor.System, FakeActor.User(AdminRole.Editor, "b00000000000000000000099") })
        {
            var result = await new SignOutHandler(_repo.Object, actor, _audit.Object).HandleAsync(new SignOutCommand());
            Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
        }

        Assert.Equal(previous, user.SecurityStamp);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<AdminUser>(), It.IsAny<CancellationToken>()), Times.Never);
        _audit.VerifyNoOtherCalls();
    }
}
