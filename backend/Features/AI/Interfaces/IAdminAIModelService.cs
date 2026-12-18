using ecommerce_platform.Features.AI.DTOs.Models.Admin;

namespace ecommerce_platform.Features.AI.Interfaces
{
    public interface IAdminAIModelService
    {
        Task<List<AdminAIModelResponse>> GetModelsAsync();

        Task<AdminAIModelResponse> GetModelByIdAsync(long id);

        Task<AdminAIModelResponse> CreateModelAsync(
            CreateAIModelRequest request);

        Task<AdminAIModelResponse> UpdateModelAsync(
            long id,
            UpdateAIModelRequest request);

        Task ActivateModelAsync(long id);

        Task DeactivateModelAsync(long id);
    }
}