using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ChemSketch.Domain.Documents;
using ChemSketch.Rendering;
using ChemSketch.Rendering.Documents;

namespace ChemSketch.Controls.Help;

/// <summary>The example is created only when the tooltip is actually drawn.</summary>
public sealed class ChemistryHelpCard : StackPanel
{
    public ChemistryHelpCard(ChemistryHelpContent help)
    {
        Classes.Add("helpCard");
        Spacing = 8;
        var title = new TextBlock { Text = help.Title, TextWrapping = TextWrapping.Wrap };
        title.Classes.Add("sectionTitle");
        Children.Add(title);
        var preview = new Border { Child = new HelpIllustration(help.CreateExample) };
        preview.Classes.Add("helpPreview");
        Children.Add(preview);
        Children.Add(new TextBlock { Text = help.Description, TextWrapping = TextWrapping.Wrap });
    }

    private sealed class HelpIllustration(Func<ChemicalDocument> createExample) : Control
    {
        private ChemicalDocument? document;
        private Rect bounds;
        private readonly MoleculeRenderer renderer = new();

        protected override Size MeasureOverride(Size availableSize) => new(256, 112);

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (Bounds.Width < 16 || Bounds.Height < 16)
                return;
            if (document is null)
            {
                document = createExample();
                bounds = DocumentDrawingBounds.Measure(document) ?? new Rect(0, 0, 1, 1);
            }
            var scale = Math.Min((Bounds.Width - 16) / Math.Max(1, bounds.Width), (Bounds.Height - 16) / Math.Max(1, bounds.Height));
            // Keep atom labels readable for very small examples instead of magnifying them excessively.
            scale = Math.Min(scale, 1.1);
            var transform = new Matrix(scale, 0, 0, scale,
                (Bounds.Width - bounds.Width * scale) / 2 - bounds.X * scale,
                (Bounds.Height - bounds.Height * scale) / 2 - bounds.Y * scale);
            using (context.PushTransform(transform))
            {
                renderer.Render(context, document, atom => atom.Position, null, null, null);
                foreach (var item in document.DiagramItems)
                    new DiagramRenderer().Render(context, item, document: document);
            }
        }
    }
}
