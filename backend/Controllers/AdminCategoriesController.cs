using ecommerce_platform.Features.Categories.DTOs.Admin;
using ecommerce_platform.Features.Categories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/admin/categories")]
    [Authorize(Roles = "Admin")]
    public class AdminCategoriesController : ControllerBase
    {
        private readonly IAdminCategoryService _adminCategoryService;

        public AdminCategoriesController(
            IAdminCategoryService adminCategoryService)
        {
            _adminCategoryService = adminCategoryService;
        }

        [HttpGet]
        public async Task<IActionResult> GetCategories(
            [FromQuery] AdminCategoryQueryParameters query,
            CancellationToken cancellationToken)
        {
            var categories = await _adminCategoryService
                .GetCategoriesAsync(query, cancellationToken);

            return Ok(categories);
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetCategoryById(
            long id,
            CancellationToken cancellationToken)
        {
            var category = await _adminCategoryService
                .GetCategoryByIdAsync(id, cancellationToken);

            return Ok(category);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory(
            [FromBody] CreateCategoryRequest request,
            CancellationToken cancellationToken)
        {
            var category = await _adminCategoryService
                .CreateCategoryAsync(request, cancellationToken);

            return CreatedAtAction(
                nameof(GetCategoryById),
                new { id = category.Id },
                category);
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateCategory(
            long id,
            [FromBody] UpdateCategoryRequest request,
            CancellationToken cancellationToken)
        {
            var category = await _adminCategoryService
                .UpdateCategoryAsync(id, request, cancellationToken);

            return Ok(category);
        }

        [HttpPatch("{id:long}/activate")]
        public async Task<IActionResult> ActivateCategory(
            long id,
            CancellationToken cancellationToken)
        {
            await _adminCategoryService.ActivateCategoryAsync(
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/deactivate")]
        public async Task<IActionResult> DeactivateCategory(
            long id,
            CancellationToken cancellationToken)
        {
            await _adminCategoryService.DeactivateCategoryAsync(
                id,
                cancellationToken);

            return NoContent();
        }
    }
}