using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.Security;

/// <summary>Una clave de Data Protection tal como la escribe ASP.NET Core (ADR-015).</summary>
public sealed class DataProtectionKeyDocument
{
    public ObjectId Id { get; set; }
    public string FriendlyName { get; set; } = string.Empty;
    public string Xml { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Claves de Data Protection en MongoDB: todos los contenedores, también los dos que conviven durante un
/// despliegue, cifran y leen la cookie de sesión y los formularios con las mismas claves (ADR-015).
/// </summary>
/// <param name="onlyEncryptedKeys">
/// Con certificado, las claves guardadas en claro no se cargan. Una clave antigua sigue leyendo cookies, así que
/// una guardada antes de configurar el certificado permitiría falsificar sesiones con una copia de la base.
/// </param>
public sealed class MongoXmlRepository(IMongoCollection<DataProtectionKeyDocument> keys, bool onlyEncryptedKeys = false) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements() =>
        keys.Find(FilterDefinition<DataProtectionKeyDocument>.Empty)
            .SortBy(key => key.Id)
            .ToList()
            .Select(key => XElement.Parse(key.Xml))
            .Where(element => !onlyEncryptedKeys || !IsPlainKey(element))
            .ToList();

    /// <summary>Una clave cuyo secreto no va dentro de <c>encryptedSecret</c>. Las revocaciones no son claves.</summary>
    private static bool IsPlainKey(XElement element) =>
        element.Name.LocalName == "key"
        && !element.Descendants().Any(descendant => descendant.Name.LocalName == "encryptedSecret");

    public void StoreElement(XElement element, string friendlyName) =>
        keys.InsertOne(new DataProtectionKeyDocument
        {
            FriendlyName = friendlyName,
            Xml = element.ToString(SaveOptions.DisableFormatting),
            CreatedAt = DateTime.UtcNow
        });
}
