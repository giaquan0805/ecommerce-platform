using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Orders.DTOs;
using ecommerce_platform.Features.Orders.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/seller/shops/{shopId:long}/orders")]
    [Authorize(Roles = "Seller")]
    public class SellerOrdersController : ControllerBase
    {
        private readonly ISellerOrderService _orderService;

        public SellerOrdersController(ISellerOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<OrderListResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetOrders(
            long shopId,
            [FromQuery] OrderQueryParameters query,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _orderService.GetOrdersAsync(
                userId,
                shopId,
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(OrderDetailResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetOrderById(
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

            var result = await _orderService.GetOrderByIdAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/confirm")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ConfirmOrder(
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

            await _orderService.ConfirmOrderAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/ship")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ShipOrder(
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

            await _orderService.ShipOrderAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/deliver")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> DeliverOrder(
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

            await _orderService.DeliverOrderAsync(
                userId,
                shopId,
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> CancelOrder(
            long shopId,
            long id,
            [FromBody] CancelOrderRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _orderService.CancelOrderAsync(
                userId,
                shopId,
                id,
                request,
                cancellationToken);

            return NoContent();
        }
    }
}