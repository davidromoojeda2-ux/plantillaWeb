using Application.Common;

namespace CasosDeUso.Tests.Comun;

public sealed class ResultTests
{
    [Fact]
    public void Un_resultado_correcto_tiene_valor_y_no_tiene_error()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Un_error_no_tiene_valor()
    {
        Result<int> result = Error.NotFound("No existe.");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Los_errores_de_validacion_conservan_el_campo()
    {
        var error = Error.Validation("El título es obligatorio.", "Title");

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal("Title", error.Field);
    }
}
