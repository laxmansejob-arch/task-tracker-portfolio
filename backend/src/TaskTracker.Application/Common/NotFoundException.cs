namespace TaskTracker.Application.Common;

/// <summary>Thrown when a requested resource doesn't exist. The API maps it to 404.</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} with id '{key}' was not found.");
