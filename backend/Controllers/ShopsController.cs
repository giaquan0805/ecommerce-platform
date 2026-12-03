using ecommerce_platform.Features.Shops.DTOs;
using ecommerce_platform.Features.Shops.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ShopsController : ControllerBase
    {
        private readonly IShopService _shopService;

        public ShopsController(IShopService shopService)
        {
            _shopService = shopService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<ShopListResponse>>> GetShops()
        {
            var result = await _shopService.GetShopsAsync();

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [AllowAnonymous]
        public async Task<ActionResult<ShopDetailResponse>> GetShopById(long id)
        {
            var result = await _shopService.GetShopByIdAsync(id);

            return Ok(result);
        }
    }
}