using System.Security.Claims;
using ecommerce_platform.Features.Products.DTOs.Seller;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/seller/shops/{shopId:long}/products/{productId:long}/variants")]
    [Authorize(Roles = "Seller")]
    public class SellerProductVariantsController : ControllerBase
    {
        private readonly ISellerProductVariantService _variantService;

        public SellerProductVariantsController(
            ISellerProductVariantService variantService)
        {
            _variantService = variantService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(SellerProductVariantResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateVariant(
            long shopId,
            long productId,
            [FromBody] CreateProductVariantRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _variantService.CreateVariantAsync(
                userId,
                shopId,
                productId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetVariantById),
                new { shopId, productId, id = result.Id },
                result);
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<SellerProductVariantResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetVariants(
            long shopId,
            long productId,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _variantService.GetVariantsAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(SellerProductVariantResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetVariantById(
            long shopId,
            long productId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _variantService.GetVariantByIdAsync(
                userId,
                shopId,
                productId,
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpPut("{id:long}")]
        [ProducesResponseType(typeof(SellerProductVariantResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateVariant(
            long shopId,
            long productId,
            long id,
            [FromBody] UpdateProductVariantRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _variantService.UpdateVariantAsync(
                userId,
                shopId,
                productId,
                id,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/stock")]
        [ProducesResponseType(typeof(SellerProductVariantResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateStock(
            long shopId,
            long productId,
            long id,
            [FromBody] UpdateVariantStockRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _variantService.UpdateStockAsync(
                userId,
                shopId,
                productId,
                id,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/activate")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ActivateVariant(
            long shopId,
            long productId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _variantService.ActivateVariantAsync(
                userId,
                shopId,
                productId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/deactivate")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> DeactivateVariant(
            long shopId,
            long productId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _variantService.DeactivateVariantAsync(
                userId,
                shopId,
                productId,
                id,
                cancellationToken);

            return NoContent();
        }
    }
}