using ecommerce_platform.Features.MixMatch.DTOs;
using ecommerce_platform.Features.MixMatch.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/ai/mix-match")]
    public class MixMatchController : ControllerBase
    {
        private readonly IMixMatchService _mixMatchService;

        public MixMatchController(
            IMixMatchService mixMatchService)
        {
            _mixMatchService = mixMatchService;
        }

        [HttpGet("{productId:long}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(MixMatchResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetRecommendations(
            long productId,
            [FromQuery] long? variantId)
        {
            var result = await _mixMatchService
                .GetRecommendationsAsync(productId, variantId);

            return Ok(result);
        }
    }
}