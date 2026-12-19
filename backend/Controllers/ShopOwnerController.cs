using System.Security.Claims;
using ecommerce_platform.Features.Shops.DTOs.Owner;
using ecommerce_platform.Features.Shops.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/shops")]
    [Authorize(Roles = "Customer,Seller")]
    public class ShopOwnerController : ControllerBase
    {
        private readonly IShopOwnerService _shopOwnerService;

        public ShopOwnerController(
            IShopOwnerService shopOwnerService)
        {
            _shopOwnerService = shopOwnerService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(ShopOwnerResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateShop(
            [FromBody] CreateShopRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var shop = await _shopOwnerService.CreateShopAsync(
                userId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetMyShopById),
                new { id = shop.Id },
                shop);
        }

        [HttpGet("me")]
        [ProducesResponseType(typeof(List<ShopOwnerResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMyShops(
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var shops = await _shopOwnerService.GetMyShopsAsync(
                userId,
                cancellationToken);

            return Ok(shops);
        }

        [HttpGet("me/{id:long}")]
        [ProducesResponseType(typeof(ShopOwnerResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMyShopById(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var shop = await _shopOwnerService.GetMyShopByIdAsync(
                userId,
                id,
                cancellationToken);

            return Ok(shop);
        }

        [HttpPut("me/{id:long}")]
        [ProducesResponseType(typeof(ShopOwnerResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateShop(
            long id,
            [FromBody] UpdateShopRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var shop = await _shopOwnerService.UpdateShopAsync(
                userId,
                id,
                request,
                cancellationToken);

            return Ok(shop);
        }

        [HttpPut("me/{id:long}/logo")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(3 * 1024 * 1024)]
        [ProducesResponseType(typeof(ShopOwnerResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateLogo(
            long id,
            IFormFile file,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var shop = await _shopOwnerService.UpdateLogoAsync(
                userId,
                id,
                file,
                cancellationToken);

            return Ok(shop);
        }

        [HttpPut("me/{id:long}/banner")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [ProducesResponseType(typeof(ShopOwnerResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateBanner(
            long id,
            IFormFile file,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var shop = await _shopOwnerService.UpdateBannerAsync(
                userId,
                id,
                file,
                cancellationToken);

            return Ok(shop);
        }

        [HttpPatch("me/{id:long}/resubmit")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ResubmitShop(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _shopOwnerService.ResubmitShopAsync(
                userId,
                id,
                cancellationToken);

            return NoContent();
        }
    }
}