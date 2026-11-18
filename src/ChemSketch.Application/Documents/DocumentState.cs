using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Documents;

internal sealed record DocumentState(ChemicalDocument Document, long Revision);
