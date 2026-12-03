using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Data.Seed
{
    public static class DemoDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<AppDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();

            var password = configuration["DemoData:SellerPassword"];

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Demo seller password is missing.");
            }

            await using var transaction =
                await context.Database.BeginTransactionAsync();

            // 1. Seed Sellers
            var seller1 = await SeedSellerAsync(
                userManager,
                "seller01",
                "seller01@demo.com",
                "Urban Style Owner",
                password);

            var seller2 = await SeedSellerAsync(
                userManager,
                "seller02",
                "seller02@demo.com",
                "Modern Fashion Owner",
                password);

            // 2. Seed Shops
            var shop1 = await SeedShopAsync(
                context,
                seller1.Id,
                "Urban Style",
                "urban-style",
                25000);

            var shop2 = await SeedShopAsync(
                context,
                seller2.Id,
                "Modern Fashion",
                "modern-fashion",
                30000);

            // 3. Seed Categories
            var shirts = await SeedCategoryAsync(
                context, "Áo", "ao");

            var pants = await SeedCategoryAsync(
                context, "Quần", "quan");

            var sets = await SeedCategoryAsync(
                context, "Đồ bộ", "do-bo");

            // 4. Seed Products
            await SeedProductsAsync(
                context,
                shop1.Id,
                shop2.Id,
                shirts.Id,
                pants.Id,
                sets.Id);

            await transaction.CommitAsync();
        }

        private static async Task<ApplicationUser> SeedSellerAsync(
            UserManager<ApplicationUser> userManager,
            string username,
            string email,
            string fullName,
            string password)
        {
            var user = await userManager.FindByNameAsync(username);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = username,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(
                    user, password);

                EnsureIdentitySuccess(result);
            }

            if (!string.Equals(
                user.Email, email,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Demo username {username} is already in use.");
            }

            if (!await userManager.IsInRoleAsync(user, "Seller"))
            {
                var result = await userManager.AddToRoleAsync(
                    user, "Seller");

                EnsureIdentitySuccess(result);
            }

            if (!await userManager.IsInRoleAsync(user, "Customer"))
            {
                var result = await userManager.AddToRoleAsync(
                    user, "Customer");

                EnsureIdentitySuccess(result);
            }

            return user;
        }

        private static async Task<Shop> SeedShopAsync(
            AppDbContext context,
            string ownerId,
            string name,
            string slug,
            decimal shippingFee)
        {
            var shop = await context.Shops
                .FirstOrDefaultAsync(x => x.Slug == slug);

            if (shop != null)
            {
                if (shop.OwnerId != ownerId)
                {
                    throw new InvalidOperationException(
                        $"Demo shop slug {slug} is already in use.");
                }

                return shop;
            }

            shop = new Shop
            {
                OwnerId = ownerId,
                Name = name,
                Slug = slug,
                Description = $"Welcome to {name}.",
                Status = ShopStatus.Active,
                DefaultShippingFee = shippingFee,
                CreatedAt = DateTime.UtcNow,
                ApprovedAt = DateTime.UtcNow
            };

            context.Shops.Add(shop);
            await context.SaveChangesAsync();

            return shop;
        }

        private static async Task<Category> SeedCategoryAsync(
            AppDbContext context,
            string name,
            string slug)
        {
            var category = await context.Categories
                .FirstOrDefaultAsync(x => x.Slug == slug);

            if (category != null)
            {
                return category;
            }

            category = new Category
            {
                Name = name,
                Slug = slug,
                IsActive = true
            };

            context.Categories.Add(category);
            await context.SaveChangesAsync();

            return category;
        }

        private static void EnsureIdentitySuccess(
            IdentityResult result)
        {
            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(x => x.Description));

                throw new InvalidOperationException(errors);
            }
        }

        private static async Task SeedProductAsync(
            AppDbContext context,
            long shopId,
            long categoryId,
            string code,
            string name,
            string slug,
            string color,
            decimal price,
            string[] imageUrls)
        {
            var exists = await context.Products.AnyAsync(x =>
                x.ShopId == shopId &&
                x.Slug == slug);

            if (exists)
            {
                return;
            }

            var product = new Product
            {
                ShopId = shopId,
                CategoryId = categoryId,
                Name = name,
                Slug = slug,
                Description = name,
                Status = ProductStatus.Active,
                IsTryOnEnabled = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Products.Add(product);
            await context.SaveChangesAsync();

            // Seed Product Variants
            string[] sizes = ["S", "M", "L", "XL"];
            int[] stocks = [20, 30, 25, 15];

            for (int i = 0; i < sizes.Length; i++)
            {
                context.ProductVariants.Add(new ProductVariant
                {
                    ProductId = product.Id,
                    Sku = $"{code}-{color.ToUpperInvariant()}-{sizes[i]}",
                    Size = sizes[i],
                    Color = color,
                    Price = price,
                    StockQuantity = stocks[i],
                    Status = ProductVariantStatus.Active,
                    CreatedAt = DateTime.UtcNow
                });
            }

            // Seed Gallery Images
            for (int i = 0; i < imageUrls.Length; i++)
            {
                context.ProductImages.Add(new ProductImage
                {
                    ProductId = product.Id,
                    Color = color,
                    ImageUrl = imageUrls[i],
                    ImageType = ProductImageType.Gallery,
                    IsPrimary = i == 0,
                    SortOrder = i,
                    AltText = name
                });
            }

            // Reuse main image for AI Try-On
            context.ProductImages.Add(new ProductImage
            {
                ProductId = product.Id,
                Color = color,
                ImageUrl = imageUrls[0],
                ImageType = ProductImageType.TryOnFront,
                IsPrimary = false,
                SortOrder = 0,
                AltText = $"{name} - AI Try-On"
            });

            await context.SaveChangesAsync();
        }

        private static async Task SeedProductsAsync(
            AppDbContext context,
            long shop1Id,
            long shop2Id,
            long shirtsId,
            long pantsId,
            long setsId)
        {
            const string baseUrl =
                "https://res.cloudinary.com/c9tztxfh/image/upload/";

            // SP-1: Quần short nam basic
            await SeedProductAsync(
                context,
                shop1Id,
                pantsId,
                "SP01",
                "Quần short nam basic",
                "quan-short-nam-basic",
                "White",
                199000,
                [
                    baseUrl + "v1796190804/sp-1-main.jpg",
                    baseUrl + "v1796190799/sp-1-back.jpg",
                    baseUrl + "v1796190807/sp-1-side.jpg",
                    baseUrl + "v1796190801/sp-1-detail.jpg"
                ]);

            // SP-2: Áo thun nữ
            await SeedProductAsync(
                context,
                shop1Id,
                shirtsId,
                "SP02",
                "Áo thun nữ",
                "ao-thun-nu",
                "Black",
                159000,
                [
                    baseUrl + "v1796190837/sp-2-main.jpg",
                    baseUrl + "v1796190827/sp-2-back.jpg",
                    baseUrl + "v1796190831/sp-2-detail.jpg",
                    baseUrl + "v1796190834/sp-2-detail2.jpg"
                ]);

            // SP-3: Áo sơ mi nữ
            await SeedProductAsync(
                context,
                shop1Id,
                shirtsId,
                "SP03",
                "Áo sơ mi nữ",
                "ao-so-mi-nu",
                "White",
                299000,
                [
                    baseUrl + "v1796190873/sp-3-main.jpg",
                    baseUrl + "v1796190876/sp-3-side.jpg",
                    baseUrl + "v1796190863/sp-3-detail.jpg",
                    baseUrl + "v1796190866/sp-3-detail2.jpg",
                    baseUrl + "v1796190869/sp-3-detail3.jpg"
                ]);

            // SP-4: Áo khoác nữ
            await SeedProductAsync(
                context,
                shop2Id,
                shirtsId,
                "SP04",
                "Áo khoác nữ",
                "ao-khoac-nu",
                "White",
                459000,
                [
                    baseUrl + "v1796190905/sp-4-main.jpg",
                    baseUrl + "v1796190909/sp-4-main2.jpg",
                    baseUrl + "v1796190912/sp-4-main3.jpg",
                    baseUrl + "v1796190898/sp-4-back.jpg",
                    baseUrl + "v1796190902/sp-4-back2.jpg"
                ]);

            // SP-5: Đồ tập yoga nữ
            await SeedProductAsync(
                context,
                shop2Id,
                setsId,
                "SP05",
                "Đồ tập yoga nữ",
                "do-tap-yoga-nu",
                "Black",
                349000,
                [
                    baseUrl + "v1796190934/sp-5-main.jpg",
                    baseUrl + "v1796190931/sp-5-back.jpg",
                    baseUrl + "v1796190938/sp-5-side.jpg"
                ]);

            // SP-6: Áo sơ mi công sở nam
            await SeedProductAsync(
                context,
                shop2Id,
                shirtsId,
                "SP06",
                "Áo sơ mi công sở nam",
                "ao-so-mi-cong-so-nam",
                "Blue",
                329000,
                [
                    baseUrl + "v1796190960/sp-6-main.jpg",
                    baseUrl + "v1796190963/sp-6-main2.jpg",
                    baseUrl + "v1796190967/sp-6-side.jpg",
                    baseUrl + "v1796190971/sp-6-side2.jpg"
                ]);
        }
    }
}