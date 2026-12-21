namespace StagePilot.Core.Common;

/// <summary>Règle métier non respectée. Le message est destiné à être affiché à l'utilisateur.</summary>
public sealed class DomainException(string message) : Exception(message);
