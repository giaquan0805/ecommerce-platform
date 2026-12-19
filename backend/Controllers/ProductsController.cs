using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Products.DTOs;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<ProductListResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<ProductListResponse>>>
            GetProducts([FromQuery] ProductQueryParameters query)
        {
            var result = await _productService.GetProductsAsync(query);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(ProductDetailResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<ProductDetailResponse>> GetProductById(long id)
        {
            var result = await _productService.GetProductByIdAsync(id);

            return Ok(result);
        }
    }
}