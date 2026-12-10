using Application.DTOs;
using Domain.Content;
using Domain.Entities;

namespace Application.Mappers;

public static class AuthorMapper
{
    public static AuthorDto ToDto(Author author) => new()
    {
        Id = author.Id,
        Name = author.Name,
        Slug = author.Slug,
        Kind = author.Kind,
        Role = author.Role,
        Bio = author.Bio,
        PhotoUrl = author.PhotoUrl,
        Credentials = [.. author.Credentials],
        ProfileUrls = [.. author.ProfileUrls],
        IsActive = author.IsActive,
        UpdatedAt = author.UpdatedAt,
        PublicPath = author.HasPublicPage ? PublicPaths.Author(author.Slug) : null
    };
}
