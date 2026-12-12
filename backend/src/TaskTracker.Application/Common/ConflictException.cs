namespace TaskTracker.Application.Common;

/// <summary>Thrown when a request clashes with existing data (e.g. a duplicate name). The API maps it to 409.</summary>
public sealed class ConflictException(string message) : Exception(message);
