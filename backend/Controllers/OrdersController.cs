using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Orders.DTOs;
using ecommerce_platform.Features.Orders.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/orders")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly ICustomerOrderService _orderService;

        public OrdersController(ICustomerOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<OrderListResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetOrders(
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
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(OrderDetailResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetOrderById(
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
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> CancelOrder(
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
                id,
                request,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/complete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> CompleteOrder(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _orderService.CompleteOrderAsync(
                userId,
                id,
                cancellationToken);

            return NoContent();
        }
    }
}