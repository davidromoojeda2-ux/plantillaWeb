using Domain.Exceptions;

namespace Domain.ValueObjects;

/// <summary>
/// Punto de una imagen que debe verse cuando el sitio la recorta, en porcentaje del ancho y del alto.
/// «Sin elegir» es <c>null</c>, no un punto en el centro.
/// </summary>
public sealed record FocalPoint(int X, int Y)
{
    public static FocalPoint Create(int x, int y) =>
        x is < 0 or > 100 || y is < 0 or > 100
            ? throw new DomainValidationException("El punto focal debe estar entre 0 y 100 en horizontal y en vertical.", "Focal")
            : new FocalPoint(x, y);
}
