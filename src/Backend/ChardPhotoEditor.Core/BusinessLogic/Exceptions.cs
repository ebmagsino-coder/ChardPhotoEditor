namespace ChardPhotoEditor.Core.BusinessLogic;

/// <summary>Thrown when input fails business-rule validation (maps to HTTP 400 in the API layer).</summary>
public sealed class ValidationException(string message) : Exception(message);

/// <summary>Thrown when a referenced entity does not exist (maps to HTTP 404 in the API layer).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Thrown when the caller does not own/have permission for the referenced resource (maps to HTTP 403).</summary>
public sealed class AuthorizationException(string message) : Exception(message);
