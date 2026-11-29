namespace ecommerce_platform.Common.Exceptions
{
    public class ConflictException : Exception
    {
        public ConflictException(string message): base(message)
        {
        }
    }
}