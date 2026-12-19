using ecommerce_platform.Common.Models;
using System.Security.Claims;
using ecommerce_platform.Features.Products.DTOs.Seller;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/seller/shops/{shopId:long}/products")]
    [Authorize(Roles = "Seller")]
    public class SellerProductsController : ControllerBase
    {
        private readonly ISellerProductService _sellerProductService;

        public SellerProductsController(
            ISellerProductService sellerProductService)
        {
            _sellerProductService = sellerProductService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(SellerProductDetailResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateProduct(
            long shopId,
            [FromBody] CreateProductRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _sellerProductService.CreateProductAsync(
                userId,
                shopId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetProductById),
                new { shopId, id = result.Id },
                result);
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<SellerProductListResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetProducts(
            long shopId,
            [FromQuery] SellerProductQueryParameters query,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _sellerProductService.GetProductsAsync(
                userId,
                shopId,
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(SellerProductDetailResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetProductById(
            long shopId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _sellerProductService.GetProductByIdAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpPut("{id:long}")]
        [ProducesResponseType(typeof(SellerProductDetailResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateProduct(
            long shopId,
            long id,
            [FromBody] UpdateProductRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _sellerProductService.UpdateProductAsync(
                userId,
                shopId,
                id,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/publish")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> PublishProduct(
            long shopId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _sellerProductService.PublishProductAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/unpublish")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> UnpublishProduct(
            long shopId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _sellerProductService.UnpublishProductAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/archive")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ArchiveProduct(
            long shopId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _sellerProductService.ArchiveProductAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/try-on/enable")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> EnableTryOn(
            long shopId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _sellerProductService.EnableTryOnAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/try-on/disable")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> DisableTryOn(
            long shopId,
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _sellerProductService.DisableTryOnAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }
    }
}