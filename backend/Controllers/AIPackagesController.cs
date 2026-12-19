using ecommerce_platform.Features.AI.DTOs.Packages;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/ai/packages")]
    [Authorize(Roles = "Seller")]
    public class AIPackagesController : ControllerBase
    {
        private readonly IAIPackageService _packageService;

        public AIPackagesController(
            IAIPackageService packageService)
        {
            _packageService = packageService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<AIPackageResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPackages()
        {
            var result = await _packageService.GetPackagesAsync();

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AIPackageResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPackageById(long id)
        {
            var result = await _packageService
                .GetPackageByIdAsync(id);

            return Ok(result);
        }
    }
}