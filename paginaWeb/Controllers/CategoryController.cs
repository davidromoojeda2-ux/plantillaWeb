using Application.DTOs;
using Application.Mappers;
using Application.Services;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Models.Category;

namespace paginaWeb.Controllers;

public class CategoryController : Controller
{
    // 10 = 1 destacada (en el hero) + 9 en la rejilla de 3 columnas, que queda completa.
    private const int PageSize = 10;

    private readonly ICategoryService _categoryService;
    private readonly IArticleService _articleService;
    private readonly IImageService _imageService;

    public CategoryController(
        ICategoryService categoryService,
        IArticleService articleService,
        IImageService imageService)
    {
        _categoryService = categoryService;
        _articleService = articleService;
        _imageService = imageService;
    }

    [HttpGet("categoria/{slug}")]
    public async Task<IActionResult> Categoria(string slug, int page = 1)
    {
        var category = await _categoryService.GetBySlugAsync(slug);
        if (category is null) return NotFound();

        var allCategories = await _categoryService.GetAllAsync();
        CategoryResponseDto? parentCategory = null;
        List<CategoryResponseDto> subcategories = [];

        if (!string.IsNullOrEmpty(category.ParentId))
        {
            // La entidad consultada por slug es una subcategoría
            parentCategory = allCategories.FirstOrDefault(c => c.Id == category.ParentId)
                             ?? await _categoryService.GetByIdAsync(category.ParentId);
            // Subcategorías hermanas del mismo padre
            subcategories = allCategories
                .Where(c => c.ParentId == category.ParentId && c.IsActive)
                .OrderBy(c => c.Order)
                .ToList();
        }
        else
        {
            // La entidad es una categoría principal (raíz)
            subcategories = allCategories
                .Where(c => c.ParentId == category.Id && c.IsActive)
                .OrderBy(c => c.Order)
                .ToList();
        }

        subcategories = subcategories.Where(c => c.IsActive).ToList();

        var (articles, total) = await _articleService.GetByCategoryAsync(category.Id, page, PageSize);
        var images = await _imageService.GetVariantsDictAsync(
            articles.Select(a => a.CoverImageId).Where(id => !string.IsNullOrEmpty(id))!);

        var cardItems = articles.Select(art =>
        {
            var artCover = art.CoverImageId != null && images.TryGetValue(art.CoverImageId, out var img) ? img : null;
            var artImgUrl = ImageMapper.GetCardUrl(art, artCover);
            var artImgSrcSet = ImageMapper.GetSrcSetForUrl(artCover, artImgUrl);

            var catName = parentCategory != null
                ? $"{parentCategory.Name} • {category.Name}"
                : category.Name;

            return new ArticleCardViewModel(art, artImgUrl, catName, artImgSrcSet);
        }).ToList();

        var totalPages = (int)Math.Ceiling((double)total / PageSize);

        var viewModel = new CategoryPageViewModel(
            Category: category,
            CurrentPage: page,
            TotalPages: totalPages,
            TotalCount: total,
            Articles: cardItems,
            ParentCategory: parentCategory,
            Subcategories: subcategories);

        return View(viewModel);
    }
}
