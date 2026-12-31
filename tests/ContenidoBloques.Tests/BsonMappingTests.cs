using Domain.Common;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace ContenidoBloques.Tests;

/// <summary>
/// Verifica que el mapeo BSON definido en <c>Infrastructure</c> conserve exactamente
/// el formato de almacenamiento que producían los antiguos atributos del dominio.
/// Protege contra migraciones de datos accidentales durante el desacoplamiento.
/// </summary>
public class BsonMappingTests
{
    [Fact]
    public void Article_IdIsObjectId_AndStatusIsString()
    {
        var article = new Article { Title = "t", Slug = "s" };

        var bson = article.ToBsonDocument();

        Assert.Equal(BsonType.ObjectId, bson["_id"].BsonType);
        Assert.Equal(article.Id, bson["_id"].AsObjectId.ToString());
        Assert.Equal(BsonType.String, bson["Status"].BsonType);
    }

    [Fact]
    public void Article_ForeignKeyIsObjectId()
    {
        var categoryId = EntityId.New();
        var article = new Article { CategoryId = categoryId };

        var bson = article.ToBsonDocument();

        Assert.Equal(BsonType.ObjectId, bson["CategoryId"].BsonType);
        Assert.Equal(categoryId, bson["CategoryId"].AsObjectId.ToString());
    }

    [Fact]
    public void Category_MenuGroupIsString_AndOldDocumentsHaveNone()
    {
        var bson = new Category { Name = "n", Slug = "s", MenuGroup = CategoryMenuGroup.Ahorro, MenuText = "t" }.ToBsonDocument();
        Assert.Equal("Ahorro", bson["MenuGroup"].AsString);

        bson.Remove("MenuGroup");
        bson.Remove("MenuText");
        var old = BsonSerializer.Deserialize<Category>(bson);
        Assert.Null(old.MenuGroup);
        Assert.Null(old.MenuText);
    }

    [Fact]
    public void Article_NullForeignKeyIsNull()
    {
        var bson = new Article().ToBsonDocument();

        Assert.Equal(BsonType.Null, bson["CategoryId"].BsonType);
        Assert.Equal(BsonType.Null, bson["SubcategoryId"].BsonType);
        Assert.Equal(BsonType.Null, bson["CoverImageId"].BsonType);
    }

    [Fact]
    public void Article_IdListsAreObjectIdArrays()
    {
        var imageId = EntityId.New();
        var documentId = EntityId.New();
        var article = new Article
        {
            ImageIds = [imageId],
            DocumentIds = [documentId]
        };

        var bson = article.ToBsonDocument();

        Assert.Equal(BsonType.ObjectId, bson["ImageIds"].AsBsonArray[0].BsonType);
        Assert.Equal(BsonType.ObjectId, bson["DocumentIds"].AsBsonArray[0].BsonType);
    }

    [Fact]
    public void Article_IdListsRoundTrip()
    {
        var imageId = EntityId.New();
        var documentId = EntityId.New();
        var article = new Article
        {
            Title = "t",
            Slug = "s",
            ImageIds = [imageId],
            DocumentIds = [documentId]
        };

        var restored = BsonSerializer.Deserialize<Article>(article.ToBsonDocument());

        Assert.Equal([imageId], restored.ImageIds);
        Assert.Equal([documentId], restored.DocumentIds);
    }

    [Fact]
    public void DocumentMetadata_IdIsObjectId()
    {
        var bson = new DocumentMetadata().ToBsonDocument();
        Assert.Equal(BsonType.ObjectId, bson["_id"].BsonType);
    }

    [Fact]
    public void Comment_StatusIsString()
    {
        var comment = new Comment { ArticleId = EntityId.New() };
        var bson = comment.ToBsonDocument();
        Assert.Equal(BsonType.String, bson["Status"].BsonType);
    }

    [Fact]
    public void SiteSettings_IdIsFixedString()
    {
        var bson = new SiteSettings().ToBsonDocument();

        Assert.Equal(BsonType.String, bson["_id"].BsonType);
        Assert.Equal(SiteSettings.SingletonId, bson["_id"].AsString);
    }

    [Fact]
    public void ContentBlock_WritesTypeDiscriminator()
    {
        var article = new Article
        {
            Blocks =
            [
                new ContentParagraphBlock { Text = RichText.Create("hola", "hola") }
            ]
        };

        var bson = article.ToBsonDocument();
        var block = bson["Blocks"].AsBsonArray[0].AsBsonDocument;

        // Con la clase raíz, el discriminador se serializa como la cadena de tipos.
        var discriminator = block["_t"];
        Assert.Equal(BsonType.Array, discriminator.BsonType);
        Assert.Equal(["ContentBlock", "paragraph"], discriminator.AsBsonArray.Select(v => v.AsString));
    }

    [Fact]
    public void ContentBlock_RoundTripsDiscriminatorsAndValues()
    {
        var article = new Article
        {
            Title = "t",
            Slug = "s",
            Blocks =
            [
                new ContentParagraphBlock { Text = RichText.Create("<p>Hola</p>", "Hola") },
                new ContentHeadingBlock { Level = 3, Text = PlainText.Create("Sección") }
            ]
        };

        var restored = BsonSerializer.Deserialize<Article>(article.ToBsonDocument());

        var paragraph = Assert.IsType<ContentParagraphBlock>(restored.Blocks[0]);
        Assert.Equal("Hola", paragraph.Text.Text);
        var heading = Assert.IsType<ContentHeadingBlock>(restored.Blocks[1]);
        Assert.Equal(3, heading.Level);
        Assert.Equal("Sección", heading.Text.Value);
    }

    [Fact]
    public void ImageMetadata_GuardaEtiquetasYPuntoFocalYLeeLasAnterioresSinEllos()
    {
        var image = new ImageMetadata { OriginalFileName = "a.jpg", Tags = ["solar"], Focal = new FocalPoint(30, 20) };

        var restored = BsonSerializer.Deserialize<ImageMetadata>(image.ToBsonDocument());

        Assert.Equal(["solar"], restored.Tags);
        Assert.Equal(new FocalPoint(30, 20), restored.Focal);

        var legacy = new BsonDocument { { "_id", ObjectId.GenerateNewId() }, { "OriginalFileName", "b.jpg" }, { "Alt", "x" } };
        var old = BsonSerializer.Deserialize<ImageMetadata>(legacy);
        Assert.Empty(old.Tags);
        Assert.Null(old.Focal);
        Assert.Null(old.UpdatedAt);
    }

    [Fact]
    public void DocumentMetadata_LeeLosAnterioresSinEtiquetas()
    {
        var legacy = new BsonDocument { { "_id", ObjectId.GenerateNewId() }, { "DisplayName", "Guía" } };

        var document = BsonSerializer.Deserialize<DocumentMetadata>(legacy);

        Assert.Empty(document.Tags);
        Assert.Null(document.UpdatedAt);
    }

    [Fact]
    public void AutomationRun_GuardaLaRevisionDeDatosYLeeLasAnterioresSinElla()
    {
        var run = new AutomationRun
        {
            GeneratedArticles =
            [
                new GeneratedArticleInfo
                {
                    LinkPlacementNotes = ["nota"],
                    DataReview = new() { Completed = true, Findings = [new() { Kind = "lugar", Quote = "Jalisco", Reason = "Es de México." }] }
                }
            ]
        };

        var article = Assert.Single(BsonSerializer.Deserialize<AutomationRun>(run.ToBsonDocument()).GeneratedArticles);
        Assert.Equal(["nota"], article.LinkPlacementNotes);
        Assert.Equal("Jalisco", Assert.Single(article.DataReview!.Findings).Quote);

        var old = BsonSerializer.Deserialize<GeneratedArticleInfo>(new BsonDocument { { "ArticleId", "a1" }, { "Title", "t" } });
        Assert.Null(old.DataReview);
        Assert.Empty(old.LinkPlacementNotes);
        Assert.Empty(old.Warnings);
    }

    [Fact]
    public void AutomationSettings_guardada_conserva_su_tono_y_su_pais_y_exige_experiencia_si_no_dice_nada()
    {
        var stored = new AutomationSettings { Tone = "informativo", Country = "us" }.ToBsonDocument();
        stored.Remove(nameof(AutomationSettings.RequireExperience));

        var settings = BsonSerializer.Deserialize<AutomationSettings>(stored);

        Assert.Equal(("informativo", "us", true), (settings.Tone, settings.Country, settings.RequireExperience));
    }

    [Fact]
    public void AutomationDecision_guarda_los_avisos_y_lee_las_anteriores_sin_ellos()
    {
        var saved = new AutomationDecision { ValidationWarnings = ["Cifras sin fuente"] }.ToBsonDocument();
        Assert.Equal(["Cifras sin fuente"], BsonSerializer.Deserialize<AutomationDecision>(saved).ValidationWarnings);

        saved.Remove(nameof(AutomationDecision.ValidationWarnings));
        Assert.Empty(BsonSerializer.Deserialize<AutomationDecision>(saved).ValidationWarnings);
    }
}
