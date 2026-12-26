namespace FacetDesigner.Domain;

/// <summary>A value, or a message for the user. <see cref="Error"/> is null on success.</summary>
public readonly record struct Result<T>(T? Value, string? Error);
