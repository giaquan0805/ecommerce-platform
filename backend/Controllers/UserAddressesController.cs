using System.Security.Claims;
using ecommerce_platform.Features.Users.DTOs.Addresses;
using ecommerce_platform.Features.Users.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/users/me/addresses")]
    [Authorize]
    public class UserAddressesController : ControllerBase
    {
        private readonly IUserAddressService _userAddressService;

        public UserAddressesController(
            IUserAddressService userAddressService)
        {
            _userAddressService = userAddressService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<UserAddressResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAddresses(
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var addresses = await _userAddressService
                .GetAddressesAsync(userId, cancellationToken);

            return Ok(addresses);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(UserAddressResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAddressById(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var address = await _userAddressService
                .GetAddressByIdAsync(userId, id, cancellationToken);

            return Ok(address);
        }

        [HttpPost]
        [ProducesResponseType(typeof(UserAddressResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateAddress(
            [FromBody] CreateUserAddressRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var address = await _userAddressService
                .CreateAddressAsync(userId, request, cancellationToken);

            return CreatedAtAction(
                nameof(GetAddressById),
                new { id = address.Id },
                address);
        }

        [HttpPut("{id:long}")]
        [ProducesResponseType(typeof(UserAddressResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateAddress(
            long id,
            [FromBody] UpdateUserAddressRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var address = await _userAddressService
                .UpdateAddressAsync(userId, id, request, cancellationToken);

            return Ok(address);
        }

        [HttpDelete("{id:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> DeleteAddress(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _userAddressService
                .DeleteAddressAsync(userId, id, cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/default")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> SetDefaultAddress(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _userAddressService
                .SetDefaultAddressAsync(userId, id, cancellationToken);

            return NoContent();
        }
    }
}