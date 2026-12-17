using ecommerce_platform.Features.AI.DTOs.Packages.Admin;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/admin/ai/packages")]
    [Authorize(Roles = "Admin")]
    public class AdminAIPackagesController : ControllerBase
    {
        private readonly IAdminAIPackageService _packageService;

        public AdminAIPackagesController(
            IAdminAIPackageService packageService)
        {
            _packageService = packageService;
        }

        [HttpGet]
        public async Task<IActionResult> GetPackages(
            [FromQuery] AdminAIPackageQueryParameters query)
        {
            var result = await _packageService
                .GetPackagesAsync(query);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetPackageById(long id)
        {
            var result = await _packageService
                .GetPackageByIdAsync(id);

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreatePackage(
            CreateAIPackageRequest request)
        {
            var result = await _packageService
                .CreatePackageAsync(request);

            return CreatedAtAction(
                nameof(GetPackageById),
                new { id = result.Id },
                result);
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdatePackage(
            long id,
            UpdateAIPackageRequest request)
        {
            var result = await _packageService
                .UpdatePackageAsync(id, request);

            return Ok(result);
        }

        [HttpPatch("{id:long}/activate")]
        public async Task<IActionResult> ActivatePackage(long id)
        {
            await _packageService.ActivatePackageAsync(id);

            return NoContent();
        }

        [HttpPatch("{id:long}/deactivate")]
        public async Task<IActionResult> DeactivatePackage(long id)
        {
            await _packageService.DeactivatePackageAsync(id);

            return NoContent();
        }
    }
}