using System.Globalization;
using System.Text;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.MixMatch.DTOs;
using ecommerce_platform.Features.MixMatch.Interfaces;
using ecommerce_platform.Features.Products.DTOs;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.MixMatch.Services
{
    public class MixMatchService : IMixMatchService
    {
        private readonly AppDbContext _context;

        private const int MaxProductsPerGroup = 3;
        private const int MaxCandidatesPerGroup = 100;

        public MixMatchService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<MixMatchResponse> GetRecommendationsAsync(
            long productId,
            long? variantId)
        {
            // 1. Get source product
            var source = await GetAvailableProductsQuery()
                .Where(p => p.Id == productId)
                .Select(p => new
                {
                    p.Id,
                    p.CategoryId,
                    p.Gender,

                    Variants = p.Variants
                        .Where(v =>
                            v.Status == ProductVariantStatus.Active &&
                            v.StockQuantity > 0)
                        .Select(v => new
                        {
                            v.Id,
                            v.Color
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (source == null)
            {
                throw new NotFoundException(
                    "Product not found or unavailable.");
            }

            // 2. Get selected color
            string? sourceColor = null;

            if (variantId.HasValue)
            {
                var variant = source.Variants
                    .FirstOrDefault(v => v.Id == variantId.Value);

                if (variant == null)
                {
                    throw new BadRequestException(
                        "Selected variant is unavailable.");
                }

                sourceColor = variant.Color;
            }

            // 3. Resolve category group
            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .ToDictionaryAsync(c => c.Id);

            var sourceGroup = ResolveGroup(
                source.CategoryId,
                categories);

            var response = new MixMatchResponse
            {
                SourceProductId = source.Id,
                SourceVariantId = variantId,
                SourceColor = sourceColor,
                SourceGroup = sourceGroup
            };

            // 4. Get complementary groups
            var targetGroups = GetTargetGroups(sourceGroup);

            // 5. Get recommendations for each group
            foreach (var group in targetGroups)
            {
                var categoryIds = categories.Values
                    .Where(c =>
                        ResolveGroup(c.Id, categories) == group)
                    .Select(c => c.Id)
                    .ToList();

                if (categoryIds.Count == 0)
                {
                    continue;
                }

                var candidates = await GetCandidatesAsync(
                    source.Id,
                    categoryIds);

                var recommendations =
                    new List<MixMatchProductResponse>();

                foreach (var candidate in candidates)
                {
                    if (candidate.Variants.Count == 0)
                    {
                        continue;
                    }

                    var genderScore = GetGenderScore(
                        source.Gender,
                        candidate.Gender);

                    if (genderScore < 0)
                    {
                        continue;
                    }

                    var bestColor = candidate.Variants
                        .Select(v => new
                        {
                            v.Color,
                            Score = GetColorScore(
                                sourceColor,
                                v.Color)
                        })
                        .OrderByDescending(v => v.Score)
                        .ThenBy(v => v.Color)
                        .First();

                    candidate.Score =
                        genderScore + bestColor.Score;

                    candidate.RecommendedColor =
                        bestColor.Score > 0
                            ? bestColor.Color
                            : null;

                    candidate.MinPrice = candidate.Variants
                        .Min(v => v.Price);

                    candidate.MaxPrice = candidate.Variants
                        .Max(v => v.Price);

                    recommendations.Add(candidate);
                }

                var products = recommendations
                    .OrderByDescending(p => p.Score)
                    .ThenBy(p => p.MinPrice)
                    .ThenBy(p => p.Id)
                    .Take(MaxProductsPerGroup)
                    .ToList();

                if (products.Count > 0)
                {
                    response.Groups.Add(
                        new MixMatchGroupResponse
                        {
                            Group = group,
                            Products = products
                        });
                }
            }

            return response;
        }

        // PRIVATE HELPERS

        private IQueryable<Product> GetAvailableProductsQuery()
        {
            return _context.Products
                .AsNoTracking()
                .Where(p =>
                    p.Status == ProductStatus.Active &&
                    !p.IsBlockedByAdmin &&
                    p.Shop!.Status == ShopStatus.Active &&
                    p.Category!.IsActive &&
                    p.Variants.Any(v =>
                        v.Status == ProductVariantStatus.Active &&
                        v.StockQuantity > 0));
        }

        private async Task<List<MixMatchProductResponse>>
            GetCandidatesAsync(
                long sourceProductId,
                List<long> categoryIds)
        {
            return await GetAvailableProductsQuery()
                .Where(p =>
                    p.Id != sourceProductId &&
                    categoryIds.Contains(p.CategoryId))
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(MaxCandidatesPerGroup)
                .Select(p => new MixMatchProductResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Slug = p.Slug,
                    Gender = p.Gender,

                    ShopId = p.ShopId,
                    ShopName = p.Shop!.Name,

                    PrimaryImageUrl = p.Images
                        .Where(i =>
                            i.ImageType == ProductImageType.Gallery)
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.SortOrder)
                        .ThenBy(i => i.Id)
                        .Select(i => i.ImageUrl)
                        .FirstOrDefault(),

                    Variants = p.Variants
                        .Where(v =>
                            v.Status == ProductVariantStatus.Active &&
                            v.StockQuantity > 0)
                        .OrderBy(v => v.Id)
                        .Select(v => new ProductVariantResponse
                        {
                            Id = v.Id,
                            Sku = v.Sku,
                            Size = v.Size,
                            Color = v.Color,
                            Price = v.Price,
                            StockQuantity = v.StockQuantity
                        })
                        .ToList()
                })
                .ToListAsync();
        }

        private static MixMatchGroup ResolveGroup(
            long categoryId,
            Dictionary<long, Category> categories)
        {
            var visited = new HashSet<long>();

            long? currentId = categoryId;

            while (currentId.HasValue &&
                   visited.Add(currentId.Value) &&
                   categories.TryGetValue(
                       currentId.Value,
                       out var category))
            {
                if (category.MixMatchGroup !=
                    MixMatchGroup.Unspecified)
                {
                    return category.MixMatchGroup;
                }

                currentId = category.ParentId;
            }

            return MixMatchGroup.Unspecified;
        }

        private static MixMatchGroup[] GetTargetGroups(
            MixMatchGroup sourceGroup)
        {
            return sourceGroup switch
            {
                MixMatchGroup.Top =>
                [
                    MixMatchGroup.Bottom,
                    MixMatchGroup.Footwear,
                    MixMatchGroup.Bag
                ],

                MixMatchGroup.Bottom =>
                [
                    MixMatchGroup.Top,
                    MixMatchGroup.Footwear,
                    MixMatchGroup.Bag
                ],

                MixMatchGroup.Dress =>
                [
                    MixMatchGroup.Outerwear,
                    MixMatchGroup.Footwear,
                    MixMatchGroup.Bag
                ],

                MixMatchGroup.Outerwear =>
                [
                    MixMatchGroup.Top,
                    MixMatchGroup.Bottom,
                    MixMatchGroup.Footwear
                ],

                MixMatchGroup.Footwear =>
                [
                    MixMatchGroup.Top,
                    MixMatchGroup.Bottom,
                    MixMatchGroup.Bag
                ],

                MixMatchGroup.Bag or MixMatchGroup.Accessory =>
                [
                    MixMatchGroup.Top,
                    MixMatchGroup.Bottom,
                    MixMatchGroup.Footwear
                ],

                _ => []
            };
        }

        private static int GetGenderScore(
            string? sourceGender,
            string? candidateGender)
        {
            var source = NormalizeGender(sourceGender);
            var candidate = NormalizeGender(candidateGender);

            if ((source == "male" && candidate == "female") ||
                (source == "female" && candidate == "male"))
            {
                return -1;
            }

            if (source.Length > 0 && source == candidate)
            {
                return 3;
            }

            if (candidate == "unisex")
            {
                return 2;
            }

            return 0;
        }

        private static int GetColorScore(
            string? sourceColor,
            string? candidateColor)
        {
            var source = NormalizeColor(sourceColor);
            var candidate = NormalizeColor(candidateColor);

            if (source.Length == 0 || candidate.Length == 0)
            {
                return 0;
            }

            if (source == candidate)
            {
                return 4;
            }

            if (IsNeutralColor(source) ||
                IsNeutralColor(candidate))
            {
                return 3;
            }

            return 0;
        }

        private static bool IsNeutralColor(string color)
        {
            return color is
                "white" or "black" or "gray" or
                "beige" or "cream" or "navy";
        }

        private static string NormalizeGender(string? value)
        {
            return NormalizeText(value) switch
            {
                "nam" or "male" or "men" or "man" =>
                    "male",

                "nu" or "female" or "women" or "woman" =>
                    "female",

                "unisex" or "nam nu" =>
                    "unisex",

                _ => string.Empty
            };
        }

        private static string NormalizeColor(string? value)
        {
            var normalized = NormalizeText(value);

            return normalized switch
            {
                "trang" or "white" => "white",
                "den" or "black" => "black",
                "xam" or "ghi" or "gray" or "grey" => "gray",
                "be" or "beige" => "beige",
                "kem" or "cream" => "cream",
                "xanh navy" or "navy" => "navy",
                "xanh duong" or "blue" => "blue",
                "do" or "red" => "red",
                "hong" or "pink" => "pink",
                "vang" or "yellow" => "yellow",
                "xanh la" or "green" => "green",
                "nau" or "brown" => "brown",
                "tim" or "purple" => "purple",
                "cam" or "orange" => "orange",
                _ => normalized
            };
        }

        private static string NormalizeText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var normalized = value
                .Trim()
                .ToLowerInvariant()
                .Normalize(NormalizationForm.FormD);

            var characters = normalized
                .Where(c =>
                    CharUnicodeInfo.GetUnicodeCategory(c) !=
                    UnicodeCategory.NonSpacingMark)
                .ToArray();

            return new string(characters)
                .Replace('đ', 'd')
                .Normalize(NormalizationForm.FormC);
        }
    }
}