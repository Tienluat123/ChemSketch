using ChemSketch.Domain.Documents;

namespace ChemSketch.Infrastructure.Recovery;

public sealed record RecoveryEntry(ChemicalDocument Document, string? OriginalPath, DateTimeOffset SavedAt);
