using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Products.DTOs.Admin;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/admin/products")]
    [Authorize(Roles = "Admin")]
    public class AdminProductsController : ControllerBase
    {
        private readonly IAdminProductService _adminProductService;

        public AdminProductsController(
            IAdminProductService adminProductService)
        {
            _adminProductService = adminProductService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<AdminProductListResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetProducts(
            [FromQuery] AdminProductQueryParameters query,
            CancellationToken cancellationToken)
        {
            var result = await _adminProductService.GetProductsAsync(
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AdminProductDetailResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetProductById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _adminProductService.GetProductByIdAsync(
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/block")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> BlockProduct(
            long id,
            [FromBody] BlockProductRequest request,
            CancellationToken cancellationToken)
        {
            await _adminProductService.BlockProductAsync(
                id,
                request,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/unblock")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> UnblockProduct(
            long id,
            CancellationToken cancellationToken)
        {
            await _adminProductService.UnblockProductAsync(
                id,
                cancellationToken);

            return NoContent();
        }
    }
}