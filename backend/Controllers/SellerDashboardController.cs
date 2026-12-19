using ecommerce_platform.Features.Dashboard.DTOs;
using System.Security.Claims;
using ecommerce_platform.Features.Dashboard.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/seller/shops/{shopId:long}/dashboard")]
    [Authorize(Roles = "Seller")]
    public class SellerDashboardController : ControllerBase
    {
        private readonly ISellerDashboardService _dashboardService;

        public SellerDashboardController(
            ISellerDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(SellerDashboardResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDashboard(long shopId)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _dashboardService
                .GetDashboardAsync(userId, shopId);

            return Ok(result);
        }
    }
}