namespace Distribucion.Application.Exceptions;

public sealed class ResourceConflictException : Exception
{
    public ResourceConflictException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}