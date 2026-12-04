using ecommerce_platform.Infrastructure.AI.Models;

namespace ecommerce_platform.Infrastructure.AI.Interfaces
{
    public interface IVirtualTryOnService
    {
        Task<VirtualTryOnResult> GenerateTryOnAsync(
            string userImageDataUrl,
            string productImageDataUrl,
            string productName,
            string categoryName,
            CancellationToken cancellationToken = default);
    }
}