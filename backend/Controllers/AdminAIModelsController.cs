using ecommerce_platform.Features.AI.DTOs.Models.Admin;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/admin/ai/models")]
    [Authorize(Roles = "Admin")]
    public class AdminAIModelsController : ControllerBase
    {
        private readonly IAdminAIModelService _modelService;

        public AdminAIModelsController(
            IAdminAIModelService modelService)
        {
            _modelService = modelService;
        }

        [HttpGet]
        public async Task<IActionResult> GetModels()
        {
            var result = await _modelService.GetModelsAsync();

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetModelById(long id)
        {
            var result = await _modelService.GetModelByIdAsync(id);

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateModel(
            CreateAIModelRequest request)
        {
            var result = await _modelService.CreateModelAsync(request);

            return CreatedAtAction(
                nameof(GetModelById),
                new { id = result.Id },
                result);
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateModel(
            long id,
            UpdateAIModelRequest request)
        {
            var result = await _modelService
                .UpdateModelAsync(id, request);

            return Ok(result);
        }

        [HttpPatch("{id:long}/activate")]
        public async Task<IActionResult> ActivateModel(long id)
        {
            await _modelService.ActivateModelAsync(id);

            return NoContent();
        }

        [HttpPatch("{id:long}/deactivate")]
        public async Task<IActionResult> DeactivateModel(long id)
        {
            await _modelService.DeactivateModelAsync(id);

            return NoContent();
        }
    }
}