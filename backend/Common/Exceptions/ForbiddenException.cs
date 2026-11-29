namespace ecommerce_platform.Common.Exceptions
{
    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message): base(message)
        {
        }
    }
}