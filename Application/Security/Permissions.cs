using Domain.Entities;

namespace Application.Security;

public enum Permission
{
    ArticlesWrite,
    ArticlesEditAll,
    ArticlesApprove,
    ArticlesPublish,
    ArticlesDelete,
    CategoriesManage,
    AuthorsManage,
    PagesManage,
    MediaUpload,
    MediaManage,
    CommentsModerate,
    RedirectsManage,
    SettingsManage,
    AdvertisingManage,
    AutomationRun,
    AutomationConfigure,
    ApiKeysManage,
    UsersManage,
    AuditView
}

/// <summary>Permisos de cada rol y de cada ámbito de las claves de API.</summary>
public static class RolePermissions
{
    private static readonly IReadOnlySet<Permission> Everything = Enum.GetValues<Permission>().ToHashSet();

    private static readonly IReadOnlySet<Permission> Editor = Everything.Except(
        [Permission.AdvertisingManage, Permission.AutomationConfigure, Permission.ApiKeysManage, Permission.UsersManage, Permission.AuditView]).ToHashSet();

    private static readonly IReadOnlySet<Permission> Author =
        new HashSet<Permission> { Permission.ArticlesWrite, Permission.MediaUpload };

    private static readonly IReadOnlySet<Permission> Reviewer =
        new HashSet<Permission> { Permission.ArticlesApprove, Permission.CommentsModerate };

    public static IReadOnlySet<Permission> All => Everything;

    public static IReadOnlySet<Permission> For(AdminRole role) => role switch
    {
        AdminRole.Administrador => Everything,
        AdminRole.Editor => Editor,
        AdminRole.Autor => Author,
        AdminRole.Revisor => Reviewer,
        _ => new HashSet<Permission>()
    };

    /// <summary>Un agente solo crea borradores e importa imágenes; sus herramientas ya limitan el resto (ADR-008).</summary>
    public static IReadOnlySet<Permission> ForScopes(IEnumerable<string> scopes)
    {
        var granted = new HashSet<Permission>();
        foreach (var scope in scopes)
        {
            if (scope == ApiScopes.ContentWrite) granted.UnionWith([Permission.ArticlesWrite, Permission.MediaUpload]);
            if (scope == ApiScopes.AutomationRun) granted.Add(Permission.AutomationRun);
        }

        return granted;
    }
}

/// <summary>Permiso que exige un comando o una consulta. Lo comprueba un decorador antes de ejecutar el handler.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RequiresPermissionAttribute(Permission permission) : Attribute
{
    public Permission Permission { get; } = permission;
}

/// <summary>Deja escrito por qué un comando no exige un permiso concreto. Una prueba exige uno de los dos atributos.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class NoPermissionRequiredAttribute(string reason) : Attribute
{
    public string Reason { get; } = reason;
}
