namespace Maskhur.Api.Common;

public class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public AppException(string message, int statusCode = 400, string code = "error") : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }
}

public class BadRequestException : AppException
{
    public BadRequestException(string message) : base(message, 400, "bad_request") { }
}

public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message = "Authentication required.") : base(message, 401, "unauthorized") { }
}

public class ForbiddenException : AppException
{
    public ForbiddenException(string message = "You do not have access to this resource.") : base(message, 403, "forbidden") { }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message = "Resource not found.") : base(message, 404, "not_found") { }
}

public class ConflictException : AppException
{
    public ConflictException(string message) : base(message, 409, "conflict") { }
}
