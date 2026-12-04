using System;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Controls.Help;

public sealed record ChemistryHelpContent(string Title, string Description, Func<ChemicalDocument> CreateExample);
