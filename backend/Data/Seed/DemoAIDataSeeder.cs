using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Data.Seed
{
    public static class DemoAIDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<AppDbContext>();

            await using var transaction =
                await context.Database.BeginTransactionAsync();

            // 1. Seed AI Model
            await SeedAIModelAsync(context);

            // 2. Seed AI Packages
            var basic = await SeedAIPackageAsync(
                context,
                "Basic",
                "100 AI virtual try-on credits.",
                99000,
                100,
                30);

            var pro = await SeedAIPackageAsync(
                context,
                "Pro",
                "1000 AI virtual try-on credits.",
                799000,
                1000,
                30);

            // 3. Get demo shops
            var shop1 = await context.Shops
                .SingleAsync(s => s.Slug == "urban-style");

            var shop2 = await context.Shops
                .SingleAsync(s => s.Slug == "modern-fashion");

            // 4. Seed subscriptions and usages
            await SeedSubscriptionAsync(context, shop1, basic);
            await SeedSubscriptionAsync(context, shop2, pro);

            await transaction.CommitAsync();
        }

        private static async Task SeedAIModelAsync(
            AppDbContext context)
        {
            const string provider = "OpenRouter";
            const string modelCode = "google/gemini-2.5-flash-image";

            var exists = await context.AIModels.AnyAsync(m =>
                m.Provider == provider &&
                m.ModelCode == modelCode);

            if (exists)
            {
                return;
            }

            context.AIModels.Add(new AIModel
            {
                Name = "Gemini 2.5 Flash Image",
                Provider = provider,
                ModelCode = modelCode,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();
        }

        private static async Task<AIPackage> SeedAIPackageAsync(
            AppDbContext context,
            string name,
            string description,
            decimal price,
            int totalCredits,
            int durationDays)
        {
            var package = await context.AIPackages
                .FirstOrDefaultAsync(p => p.Name == name);

            if (package != null)
            {
                return package;
            }

            package = new AIPackage
            {
                Name = name,
                Description = description,
                Price = price,
                TotalCredits = totalCredits,
                DurationDays = durationDays,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.AIPackages.Add(package);
            await context.SaveChangesAsync();

            return package;
        }

        private static async Task SeedSubscriptionAsync(
            AppDbContext context,
            Shop shop,
            AIPackage package)
        {
            var exists = await context.ShopAISubscriptions
                .AnyAsync(s => s.ShopId == shop.Id);

            if (exists)
            {
                return;
            }

            var now = DateTime.UtcNow;

            var subscription = new ShopAISubscription
            {
                ShopId = shop.Id,
                AIPackageId = package.Id,

                PackageName = package.Name,
                Price = package.Price,
                TotalCredits = package.TotalCredits,
                DurationDays = package.DurationDays,

                Status = ShopAISubscriptionStatus.Active,
                StartDate = now,
                EndDate = now.AddDays(package.DurationDays),
                CreatedAt = now
            };

            context.ShopAISubscriptions.Add(subscription);
            await context.SaveChangesAsync();

            var usage = new ShopAIUsage
            {
                ShopAISubscriptionId = subscription.Id,
                UsedCount = 0,
                ReservedCount = 0,
                CreatedAt = now
            };

            context.ShopAIUsages.Add(usage);
            await context.SaveChangesAsync();
        }
    }
}