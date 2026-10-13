using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using System.IO;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Comercial.Services;

// Edits a copy in memory; layouts, masters and their resources remain in the package.
public sealed class PowerPointTemplate : IDisposable
{
    private readonly MemoryStream stream = new();
    private readonly PresentationDocument document;
    private readonly PresentationPart presentation;

    public PowerPointTemplate(string path)
    {
        using var source = File.OpenRead(path);
        source.CopyTo(stream);
        stream.Position = 0;
        document = PresentationDocument.Open(stream, true);
        presentation = document.PresentationPart
            ?? throw new InvalidDataException("Modelo sem apresentacao.");
    }

    private SlideMasterPart Master => (SlideMasterPart)presentation.GetPartById(
        presentation.Presentation.SlideMasterIdList!.Elements<P.SlideMasterId>().First().RelationshipId!);

    private IEnumerable<SlideLayoutPart> Layouts => Master.SlideMaster.SlideLayoutIdList!
        .Elements<P.SlideLayoutId>().Select(id => (SlideLayoutPart)Master.GetPartById(id.RelationshipId!));

    public SlidePart AddSlide(int layoutIndex) => AddSlide(Layouts.ElementAt(layoutIndex));

    public SlidePart AddSlide(string layoutName) => AddSlide(Layouts.SingleOrDefault(
        p => string.Equals(p.SlideLayout.CommonSlideData?.Name?.Value, layoutName, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidDataException($"Layout '{layoutName}' nao encontrado no modelo."));

    private SlidePart AddSlide(SlideLayoutPart layout)
    {
        var slide = presentation.AddNewPart<SlidePart>();
        // Preserve relationship IDs used by copied placeholders (images, links, etc.).
        foreach (var part in layout.Parts.Where(p => p.OpenXmlPart is not SlideMasterPart))
            slide.AddPart(part.OpenXmlPart, part.RelationshipId);
        foreach (var link in layout.HyperlinkRelationships)
            slide.AddHyperlinkRelationship(link.Uri, link.IsExternal, link.Id);
        foreach (var link in layout.ExternalRelationships)
            slide.AddExternalRelationship(link.RelationshipType, link.Uri, link.Id);
        slide.AddPart(layout);
        var tree = new P.ShapeTree(
            new P.NonVisualGroupShapeProperties(new P.NonVisualDrawingProperties { Id = 1, Name = "" },
                new P.NonVisualGroupShapeDrawingProperties(), new P.ApplicationNonVisualDrawingProperties()),
            new P.GroupShapeProperties());
        // Decorative shapes are inherited from the layout, not duplicated on top of it.
        foreach (var shape in layout.SlideLayout.CommonSlideData!.ShapeTree!.Elements<P.Shape>()
            .Where(s => s.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.GetFirstChild<P.PlaceholderShape>() != null))
            tree.Append(shape.CloneNode(true));
        slide.Slide = new P.Slide(new P.CommonSlideData(tree),
            new P.ColorMapOverride(new A.MasterColorMapping()));
        presentation.Presentation.SlideIdList ??= new P.SlideIdList();
        var ids = presentation.Presentation.SlideIdList;
        var nextId = ids.Elements<P.SlideId>().Select(id => id.Id!.Value).DefaultIfEmpty(255U).Max() + 1;
        ids.Append(new P.SlideId { Id = nextId, RelationshipId = presentation.GetIdOfPart(slide) });
        return slide;
    }

    public static void SetText(SlidePart slide, int placeholderIndex, string? text)
    {
        var shape = slide.Slide.CommonSlideData!.ShapeTree!.Elements<P.Shape>().ElementAt(placeholderIndex);
        var body = shape.TextBody ?? throw new InvalidDataException("Campo do modelo sem corpo de texto.");
        var paragraph = body.Elements<A.Paragraph>().FirstOrDefault();
        var properties = paragraph?.ParagraphProperties?.CloneNode(true);
        var runProperties = paragraph?.Elements<A.Run>().FirstOrDefault()?.RunProperties?.CloneNode(true);
        var endProperties = paragraph?.GetFirstChild<A.EndParagraphRunProperties>()?.CloneNode(true);
        body.RemoveAllChildren<A.Paragraph>();
        foreach (var line in (text ?? "").Replace("\r\n", "\n").Split('\n'))
        {
            var replacement = new A.Paragraph();
            if (properties != null) replacement.Append(properties.CloneNode(true));
            var run = new A.Run();
            if (runProperties != null) run.Append(runProperties.CloneNode(true));
            run.Append(new A.Text(line));
            replacement.Append(run);
            if (endProperties != null) replacement.Append(endProperties.CloneNode(true));
            body.Append(replacement);
        }
    }

    public static void AddPng(SlidePart slide, string path, double x, double y, double width, double height)
    {
        var image = slide.AddImagePart(ImagePartType.Png);
        using (var input = File.OpenRead(path)) image.FeedData(input);
        var tree = slide.Slide.CommonSlideData!.ShapeTree!;
        var id = tree.Descendants<P.NonVisualDrawingProperties>().Select(p => p.Id!.Value).DefaultIfEmpty(1U).Max() + 1;
        static long Emu(double points) => checked((long)Math.Round(points * 12700));
        tree.Append(new P.Picture(
            new P.NonVisualPictureProperties(new P.NonVisualDrawingProperties { Id = id, Name = Path.GetFileName(path) },
                new P.NonVisualPictureDrawingProperties(new A.PictureLocks { NoChangeAspect = true }),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.BlipFill(new A.Blip { Embed = slide.GetIdOfPart(image) }, new A.Stretch(new A.FillRectangle())),
            new P.ShapeProperties(new A.Transform2D(new A.Offset { X = Emu(x), Y = Emu(y) },
                new A.Extents { Cx = Emu(width), Cy = Emu(height) }),
                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })));
    }

    public void Save(string path)
    {
        document.Save();
        using var output = File.Create(path);
        stream.Position = 0;
        stream.CopyTo(output);
    }

    public void Dispose()
    {
        document.Dispose();
        stream.Dispose();
    }
}
