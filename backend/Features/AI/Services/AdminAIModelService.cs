using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Configurations;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.AI.DTOs.Models.Admin;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ecommerce_platform.Features.AI.Services
{
    public class AdminAIModelService : IAdminAIModelService
    {
        private readonly AppDbContext _context;
        private readonly OpenRouterOptions _openRouterOptions;

        private const string ProviderName = "OpenRouter";

        public AdminAIModelService(
            AppDbContext context,
            IOptions<OpenRouterOptions> openRouterOptions)
        {
            _context = context;
            _openRouterOptions = openRouterOptions.Value;
        }

        // GET ALL MODELS
        public async Task<List<AdminAIModelResponse>> GetModelsAsync()
        {
            var models = await _context.AIModels
                .AsNoTracking()
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.Id)
                .ToListAsync();

            return models.Select(MapToResponse).ToList();
        }

        // GET MODEL BY ID
        public async Task<AdminAIModelResponse> GetModelByIdAsync(long id)
        {
            var model = await _context.AIModels
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (model == null)
            {
                throw new NotFoundException("AI model not found.");
            }

            return MapToResponse(model);
        }

        // CREATE MODEL
        public async Task<AdminAIModelResponse> CreateModelAsync(
            CreateAIModelRequest request)
        {
            var name = request.Name.Trim();
            var modelCode = request.ModelCode.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(modelCode))
            {
                throw new BadRequestException(
                    "Name and model code are required.");
            }

            var exists = await _context.AIModels
                .AnyAsync(m =>
                    m.Provider == ProviderName &&
                    m.ModelCode == modelCode);

            if (exists)
            {
                throw new ConflictException(
                    "AI model already exists.");
            }

            var model = new AIModel
            {
                Name = name,
                Provider = ProviderName,
                ModelCode = modelCode,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.AIModels.Add(model);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_AIModels_Provider_ModelCode"
                })
            {
                throw new ConflictException(
                    "AI model already exists.");
            }

            return MapToResponse(model);
        }

        // UPDATE MODEL
        public async Task<AdminAIModelResponse> UpdateModelAsync(
            long id,
            UpdateAIModelRequest request)
        {
            var model = await GetModelEntityAsync(id);

            var name = request.Name.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new BadRequestException(
                    "Model name is required.");
            }

            model.Name = name;

            await _context.SaveChangesAsync();

            return MapToResponse(model);
        }

        // ACTIVATE MODEL
        public async Task ActivateModelAsync(long id)
        {
            var model = await GetModelEntityAsync(id);

            if (model.IsActive)
            {
                return;
            }

            model.IsActive = true;

            await _context.SaveChangesAsync();
        }

        // DEACTIVATE MODEL
        public async Task DeactivateModelAsync(long id)
        {
            var model = await GetModelEntityAsync(id);

            if (!model.IsActive)
            {
                return;
            }

            model.IsActive = false;

            await _context.SaveChangesAsync();
        }

        // PRIVATE HELPERS
        private async Task<AIModel> GetModelEntityAsync(long id)
        {
            var model = await _context.AIModels
                .FirstOrDefaultAsync(m => m.Id == id);

            if (model == null)
            {
                throw new NotFoundException("AI model not found.");
            }

            return model;
        }

        private AdminAIModelResponse MapToResponse(AIModel model)
        {
            return new AdminAIModelResponse
            {
                Id = model.Id,
                Name = model.Name,
                Provider = model.Provider,
                ModelCode = model.ModelCode,
                IsActive = model.IsActive,

                IsConfiguredForTryOn =
                    model.Provider == ProviderName &&
                    model.ModelCode == _openRouterOptions.Model,

                CreatedAt = model.CreatedAt
            };
        }
    }
}