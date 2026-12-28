
using CloudinaryDotNet;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Configurations;
using ecommerce_platform.Data;
using ecommerce_platform.Data.Seed;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.AI.BackgroundServices;
using ecommerce_platform.Features.AI.Interfaces;
using ecommerce_platform.Features.AI.Services;
using ecommerce_platform.Features.Auth.Interfaces;
using ecommerce_platform.Features.Auth.Services;
using ecommerce_platform.Features.Cart.Interfaces;
using ecommerce_platform.Features.Cart.Services;
using ecommerce_platform.Features.Categories.Interfaces;
using ecommerce_platform.Features.Categories.Services;
using ecommerce_platform.Features.Checkout.Interfaces;
using ecommerce_platform.Features.Checkout.Services;
using ecommerce_platform.Features.Dashboard.Interfaces;
using ecommerce_platform.Features.Dashboard.Services;
using ecommerce_platform.Features.MixMatch.Interfaces;
using ecommerce_platform.Features.MixMatch.Services;
using ecommerce_platform.Features.Orders.Interfaces;
using ecommerce_platform.Features.Orders.Services;
using ecommerce_platform.Features.Payments.Interfaces;
using ecommerce_platform.Features.Payments.Services;
using ecommerce_platform.Features.Products.Interfaces;
using ecommerce_platform.Features.Products.Services;
using ecommerce_platform.Features.Reviews.Interfaces;
using ecommerce_platform.Features.Reviews.Services;
using ecommerce_platform.Features.Shops.Interfaces;
using ecommerce_platform.Features.Shops.Services;
using ecommerce_platform.Features.Users.Interfaces;
using ecommerce_platform.Features.Users.Services;
using ecommerce_platform.Infrastructure.AI.Interfaces;
using ecommerce_platform.Infrastructure.AI.Services;
using ecommerce_platform.Infrastructure.Payments.Interfaces;
using ecommerce_platform.Infrastructure.Payments.Services;
using ecommerce_platform.Infrastructure.Storage.Interfaces;
using ecommerce_platform.Infrastructure.Storage.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PayOS;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace ecommerce_platform
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // PostgreSQL
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            // Data Protection
            builder.Services.AddDataProtection();

            // ASP.NET Core Identity    
            builder.Services.AddIdentityCore<ApplicationUser>(options =>
            {
                // Password settings
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;

                // User settings
                options.User.RequireUniqueEmail = true;

                // Lockout settings
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

                // Sign-in settings
                options.SignIn.RequireConfirmedEmail = false;
            })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders()
                .AddSignInManager();

            // ========== start: JWT Settings ==========
            var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
            builder.Services.Configure<JwtSettings>(jwtSection);
            var jwtSettings = jwtSection.Get<JwtSettings>()
                ?? throw new InvalidOperationException("JWT settings are missing.");

            var keyBytes = Convert.FromBase64String(jwtSettings.SecretKey);
            if (keyBytes.Length < 32)
            {
                throw new InvalidOperationException("JWT Secret Key must be at least 256 bits.");
            }

            // JWT Authentication
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,

                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,

                    ValidateLifetime = true,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes),

                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },

                    ClockSkew = TimeSpan.Zero
                };
            });
            builder.Services.AddAuthorization();
            // ========== end: JWT Authentication ==========

            // Cloudinary configuration
            var cloudinarySection = builder.Configuration.GetSection(CloudinarySettings.SectionName);

            builder.Services.Configure<CloudinarySettings>(cloudinarySection);

            var cloudinarySettings = cloudinarySection.Get<CloudinarySettings>()
                ?? throw new InvalidOperationException("Cloudinary settings are missing.");

            if (string.IsNullOrWhiteSpace(cloudinarySettings.CloudName) ||
                string.IsNullOrWhiteSpace(cloudinarySettings.ApiKey) ||
                string.IsNullOrWhiteSpace(cloudinarySettings.ApiSecret))
            {
                throw new InvalidOperationException("Cloudinary credentials are missing.");
            }

            var cloudinaryAccount = new Account(
                cloudinarySettings.CloudName,
                cloudinarySettings.ApiKey,
                cloudinarySettings.ApiSecret);

            var cloudinary = new Cloudinary(cloudinaryAccount);
            cloudinary.Api.Secure = true;

            // Add services to the container.
            builder.Services.AddSingleton(cloudinary);
            builder.Services.AddScoped<IImageStorageService, CloudinaryStorageService>();
            builder.Services.AddControllers();
            builder.Services.AddOpenApi(options =>
            {
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Components ??= new OpenApiComponents();

                    document.Components.SecuritySchemes ??=
                        new Dictionary<string, IOpenApiSecurityScheme>();

                    document.Components.SecuritySchemes["Bearer"] =
                        new OpenApiSecurityScheme
                        {
                            Type = SecuritySchemeType.Http,
                            Scheme = "bearer",
                            BearerFormat = "JWT",
                            Description = "Enter your JWT access token."
                        };

                    return Task.CompletedTask;
                });
                options.AddOperationTransformer((operation, context, cancellationToken) =>
                {
                    var metadata = context.Description.ActionDescriptor.EndpointMetadata;

                    var requiresAuthorization = metadata.OfType<IAuthorizeData>().Any();
                    var allowsAnonymous = metadata.OfType<IAllowAnonymous>().Any();

                    if (requiresAuthorization && !allowsAnonymous)
                    {
                        operation.Security ??= new List<OpenApiSecurityRequirement>();

                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
                        });
                    }

                    return Task.CompletedTask;
                });
            });
            builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();
            builder.Services.Configure<OpenRouterOptions>(
                builder.Configuration.GetSection(OpenRouterOptions.SectionName));
            builder.Services.AddHttpClient<
                IVirtualTryOnService,
                OpenRouterAiService>(client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(150);
                });
            builder.Services.AddScoped<IProductService, ProductService>();
            builder.Services.AddScoped<ISellerProductService, SellerProductService>();
            builder.Services.AddScoped<ISellerProductVariantService, SellerProductVariantService>();
            builder.Services.AddScoped<ISellerProductImageService, SellerProductImageService>();
            builder.Services.AddScoped<IAdminProductService, AdminProductService>();
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<IAdminCategoryService, AdminCategoryService>();
            builder.Services.AddScoped<IShopService, ShopService>();
            builder.Services.AddScoped<IShopOwnerService, ShopOwnerService>();
            builder.Services.AddScoped<IAdminShopService, AdminShopService>();
            builder.Services.AddScoped<IPrivateImageStorageService, CloudinaryPrivateStorageService>();
            builder.Services.AddScoped<IAIQuotaService, AIQuotaService>();
            builder.Services.AddScoped<ITryOnService, TryOnService>();
            builder.Services.AddScoped<IUserAddressService, UserAddressService>();
            builder.Services.AddScoped<ICartService, CartService>();
            builder.Services.AddScoped<ICheckoutService, CheckoutService>();
            builder.Services.AddScoped<ICustomerOrderService, CustomerOrderService>();
            builder.Services.AddScoped<ISellerOrderService, SellerOrderService>();
            builder.Services.AddScoped<ICustomerPaymentService, CustomerPaymentService>();
            builder.Services.AddScoped<ISellerPaymentService, SellerPaymentService>();
            builder.Services.AddScoped<IAdminPaymentService, AdminPaymentService>();
            builder.Services.AddScoped<IProductReviewService, ProductReviewService>();
            builder.Services.AddScoped<ICustomerReviewService, CustomerReviewService>();
            builder.Services.AddScoped<ISellerReviewService, SellerReviewService>();
            builder.Services.AddScoped<IAdminReviewService, AdminReviewService>();
            builder.Services.AddScoped<IAIPackageService, AIPackageService>();
            builder.Services.AddScoped<IAdminAIPackageService, AdminAIPackageService>();
            builder.Services.AddScoped<ISellerAISubscriptionService, SellerAISubscriptionService>();
            builder.Services.AddScoped<IAdminAISubscriptionService, AdminAISubscriptionService>();
            builder.Services.AddScoped<IAdminAIModelService, AdminAIModelService>();
            builder.Services.AddScoped<TryOnImageCleanupService>();
            builder.Services.AddScoped<IMixMatchService, MixMatchService>();
            builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            builder.Services.AddScoped<ISellerDashboardService, SellerDashboardService>();

            // PayOS Integration
            var payOSSettings = builder.Configuration
                .GetSection(PayOSSettings.SectionName)
                .Get<PayOSSettings>()
                ?? throw new InvalidOperationException(
                    "PayOS configuration is missing.");

            if (string.IsNullOrWhiteSpace(payOSSettings.ClientId) ||
                string.IsNullOrWhiteSpace(payOSSettings.ApiKey) ||
                string.IsNullOrWhiteSpace(payOSSettings.ChecksumKey))
            {
                throw new InvalidOperationException(
                    "PayOS credentials are missing.");
            }

            builder.Services.AddSingleton<PayOSClient>(_ =>
                new PayOSClient(
                    payOSSettings.ClientId,
                    payOSSettings.ApiKey,
                    payOSSettings.ChecksumKey));
            builder.Services.AddScoped<IPayOSService, PayOSService>();
            builder.Services.AddScoped<IPaymentWebhookService, PaymentWebhookService>();

            builder.Services.AddHostedService<TryOnMaintenanceBackgroundService>();
            builder.Services.AddHttpClient("TryOnImages", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .ConfigurePrimaryHttpMessageHandler(() =>
                new HttpClientHandler
                {
                    AllowAutoRedirect = false
                });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy.WithOrigins(
                            "http://localhost:3000",
                            "http://localhost:5173")
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });

            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode =
                    StatusCodes.Status429TooManyRequests;

                options.AddPolicy("TryOnPolicy", context =>
                {
                    var userId = context.User.FindFirstValue(
                        ClaimTypes.NameIdentifier);

                    var partitionKey = userId
                        ?? context.Connection.RemoteIpAddress?.ToString()
                        ?? "anonymous";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });

                options.OnRejected = async (context, cancellationToken) =>
                {
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new
                        {
                            message = "Too many try-on requests. Please try again later."
                        },
                        cancellationToken);
                };
            });

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var canConnect = dbContext.Database.CanConnect();
                Console.WriteLine($"PostgreSQL connection: {canConnect}");

                // Seed Roles
                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

                await IdentitySeeder.SeedRolesAsync(roleManager);

                // Seed Admin
                if (app.Environment.IsDevelopment())
                {
                    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

                    var adminSettings = builder.Configuration
                        .GetSection(AdminSettings.SectionName)
                        .Get<AdminSettings>()
                        ?? throw new InvalidOperationException("Admin settings are missing.");

                    await using var transaction = await dbContext.Database.BeginTransactionAsync();

                    try
                    {
                        await IdentitySeeder.SeedAdminAsync(userManager, adminSettings);
                        await transaction.CommitAsync();
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint(
                        "/openapi/v1.json",
                        "ECommerce API v1"
                    );
                });
            }

            app.UseExceptionHandler();

            app.UseHttpsRedirection();

            app.UseCors("AllowFrontend");

            app.UseAuthentication();

            app.UseAuthorization();

            app.UseRateLimiter();

            app.MapControllers();

            app.Run();
        }
    }
}
