using ecommerce_platform.Features.Shops.DTOs.Admin;
using ecommerce_platform.Features.Shops.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/admin/shops")]
    [Authorize(Roles = "Admin")]
    public class AdminShopsController : ControllerBase
    {
        private readonly IAdminShopService _adminShopService;

        public AdminShopsController(
            IAdminShopService adminShopService)
        {
            _adminShopService = adminShopService;
        }

        [HttpGet]
        public async Task<IActionResult> GetShops(
            [FromQuery] AdminShopQueryParameters query,
            CancellationToken cancellationToken)
        {
            var shops = await _adminShopService.GetShopsAsync(
                query,
                cancellationToken);

            return Ok(shops);
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetShopById(
            long id,
            CancellationToken cancellationToken)
        {
            var shop = await _adminShopService.GetShopByIdAsync(
                id,
                cancellationToken);

            return Ok(shop);
        }

        [HttpPatch("{id:long}/approve")]
        public async Task<IActionResult> ApproveShop(
            long id,
            CancellationToken cancellationToken)
        {
            await _adminShopService.ApproveShopAsync(
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/reject")]
        public async Task<IActionResult> RejectShop(
            long id,
            [FromBody] RejectShopRequest request,
            CancellationToken cancellationToken)
        {
            await _adminShopService.RejectShopAsync(
                id,
                request,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/suspend")]
        public async Task<IActionResult> SuspendShop(
            long id,
            CancellationToken cancellationToken)
        {
            await _adminShopService.SuspendShopAsync(
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/restore")]
        public async Task<IActionResult> RestoreShop(
            long id,
            CancellationToken cancellationToken)
        {
            await _adminShopService.RestoreShopAsync(
                id,
                cancellationToken);

            return NoContent();
        }
    }
}