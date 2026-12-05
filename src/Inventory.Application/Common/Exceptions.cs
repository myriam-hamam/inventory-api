namespace Inventory.Application.Common;

public class NotFoundException(string resource, object id)
    : Exception($"{resource} with id {id} was not found.");

public class ConflictException(string message) : Exception(message);

public class BadRequestException(string message) : Exception(message);

public class AuthenticationFailedException(string message) : Exception(message);
