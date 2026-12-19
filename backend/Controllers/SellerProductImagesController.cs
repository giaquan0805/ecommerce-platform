using System.Security.Claims;
using ecommerce_platform.Features.Products.DTOs.Seller;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/seller/shops/{shopId:long}/products/{productId:long}/images")]
    [Authorize(Roles = "Seller")]
    public class SellerProductImagesController : ControllerBase
    {
        private readonly ISellerProductImageService _imageService;

        public SellerProductImagesController(
            ISellerProductImageService imageService)
        {
            _imageService = imageService;
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [ProducesResponseType(typeof(SellerProductImageResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> UploadImage(
            long shopId,
            long productId,
            [FromForm] UploadProductImageRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _imageService.UploadImageAsync(
                userId,
                shopId,
                productId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetImageById),
                new { shopId, productId, id = result.Id },
                result);
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<SellerProductImageResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetImages(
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

            var result = await _imageService.GetImagesAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(SellerProductImageResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetImageById(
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

            var result = await _imageService.GetImageByIdAsync(
                userId,
                shopId,
                productId,
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpPut("{id:long}")]
        [ProducesResponseType(typeof(SellerProductImageResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateImage(
            long shopId,
            long productId,
            long id,
            [FromBody] UpdateProductImageRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _imageService.UpdateImageAsync(
                userId,
                shopId,
                productId,
                id,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/primary")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> SetPrimaryImage(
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

            await _imageService.SetPrimaryImageAsync(
                userId,
                shopId,
                productId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpDelete("{id:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> DeleteImage(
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

            await _imageService.DeleteImageAsync(
                userId,
                shopId,
                productId,
                id,
                cancellationToken);

            return NoContent();
        }
    }
}