namespace NetNotion.Application.Common;

public sealed class ForbiddenException(string message) : Exception(message);
