using Comercial.Services;
using System.IO;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using System.IO.Compression;
using System.Security.Cryptography;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

var root = Path.GetFullPath(args[0]);
var output = Path.Combine(root, "artifacts", "powerpoint-tests");
Directory.CreateDirectory(output);
foreach (var name in new[] { "BASE", "MODELO-PADRAO" })
{
    var source = Path.Combine(root, "Comercial", "Modelos", name + ".pptx");
    var hash = SHA256.HashData(File.ReadAllBytes(source));
    var path = Path.Combine(output, name + "-teste.pptx");
    using (var template = new PowerPointTemplate(source))
    {
        var title = name == "BASE" ? template.AddSlide(1) : template.AddSlide("inicio");
        PowerPointTemplate.SetText(title, 0, "Tema de teste & decoracao");
        if (name != "BASE") PowerPointTemplate.SetText(title, 1, "Cliente de teste");
        var item = name == "BASE" ? template.AddSlide(2) : template.AddSlide("item");
        PowerPointTemplate.SetText(item, 0, "Praca principal\nDescricao adicional");
        if (name == "BASE")
        {
            PowerPointTemplate.AddPng(item, Path.Combine(root, "Comercial", "imagem_1.png"), 85, 87, 400, 225);
            template.AddSlide(5);
            template.AddSlide(6);
        }
        else
        {
            template.AddSlide("informacao");
            template.AddSlide("encerramento");
        }
        template.Save(path);
    }
    if (!hash.SequenceEqual(SHA256.HashData(File.ReadAllBytes(source)))) throw new Exception("Template changed.");
    using var original = PresentationDocument.Open(source, false);
    using var result = PresentationDocument.Open(path, false);
    var validator = new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Microsoft365);
    var baseline = validator.Validate(original).Select(e => e.Description).ToHashSet();
    var errors = validator.Validate(result).Where(e => !baseline.Contains(e.Description)).ToList();
    if (errors.Count > 0) throw new Exception(string.Join("\n", errors.Select(e => e.Description + " " + e.Path?.XPath)));
    var slides = result.PresentationPart!.Presentation.SlideIdList!.Elements<P.SlideId>().ToList();
    if (slides.Count != 4) throw new Exception("Unexpected slide count.");
    var first = (SlidePart)result.PresentationPart.GetPartById(slides[0].RelationshipId!);
    if (!first.Slide.Descendants<A.Text>().Any(t => t.Text == "Tema de teste & decoracao")) throw new Exception("Text missing.");
    using var originalZip = ZipFile.OpenRead(source);
    using var resultZip = ZipFile.OpenRead(path);
    foreach (var part in originalZip.Entries.Where(e => e.FullName.StartsWith("ppt/media/") || e.FullName.StartsWith("ppt/theme/")))
    {
        using var before = part.Open();
        using var after = resultZip.GetEntry(part.FullName)!.Open();
        if (!SHA256.HashData(before).SequenceEqual(SHA256.HashData(after))) throw new Exception("Template media/theme changed.");
    }
    Console.WriteLine($"PASS {name}: slide order/count, text, package validation, media/theme preservation and unchanged template.");
}
