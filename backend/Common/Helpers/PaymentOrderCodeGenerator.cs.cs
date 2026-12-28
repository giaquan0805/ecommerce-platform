using System.Security.Cryptography;

namespace ecommerce_platform.Common.Helpers
{
    public static class PaymentOrderCodeGenerator
    {
        public static long Generate()
        {
            var bytes = RandomNumberGenerator.GetBytes(sizeof(long));

            var value = BitConverter.ToInt64(bytes);

            return (value & ((1L << 52) - 1)) + 1;
        }
    }
}