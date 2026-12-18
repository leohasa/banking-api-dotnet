namespace Banking.Shared.Errors;

/// <summary>Application error: describes the problem without knowing HTTP.</summary>
public abstract class AppException(string message) : Exception(message);

/// <summary>The operation clashes with the current state of the data (409).</summary>
public abstract class ConflictException(string message) : AppException(message);

/// <summary>The requested resource does not exist (404).</summary>
public abstract class NotFoundException(string message) : AppException(message);

/// <summary>A business rule was broken (422).</summary>
public abstract class BusinessRuleException(string message) : AppException(message);

/// <summary>The input is well formed but not acceptable (400).</summary>
public abstract class InvalidInputException(string message) : AppException(message);

/// <summary>The caller could not be authenticated (401).</summary>
public abstract class UnauthorizedException(string message) : AppException(message);
