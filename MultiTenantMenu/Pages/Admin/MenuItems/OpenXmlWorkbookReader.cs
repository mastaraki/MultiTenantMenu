using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace MultiTenantMenu.Pages.Admin.MenuItems;

public sealed record BulkWorkbookData(List<string[]> Categories, List<string[]> Items);

/// <summary>Reads the two supported worksheets from a small, macro-free .xlsx workbook.</summary>
public static class OpenXmlWorkbookReader
{
    private const long MaxUploadBytes = 10 * 1024 * 1024;
    private const long MaxXmlPartCharacters = 20 * 1024 * 1024;
    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace OfficeRelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    public static async Task<BulkWorkbookData> ReadAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0 || file.Length > MaxUploadBytes)
            throw new InvalidDataException("حجم فایل باید بین ۱ بایت و ۱۰ مگابایت باشد.");

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        using var archive = new ZipArchive(buffer, ZipArchiveMode.Read, leaveOpen: true);
        var workbook = LoadXml(archive, "xl/workbook.xml");
        var relationships = LoadXml(archive, "xl/_rels/workbook.xml.rels");
        var sharedStrings = TryLoadSharedStrings(archive);
        var relationTargets = relationships.Root?
            .Elements(PackageRelNs + "Relationship")
            .Where(x => x.Attribute("Id") != null && x.Attribute("Target") != null)
            .ToDictionary(x => (string)x.Attribute("Id")!, x => ResolvePartPath((string)x.Attribute("Target")!));

        if (relationTargets == null)
            throw new InvalidDataException("فایل Excel ساختار معتبر ندارد.");

        string? categoriesPart = null;
        string? itemsPart = null;
        foreach (var sheet in workbook.Root?.Element(MainNs + "sheets")?.Elements(MainNs + "sheet") ?? Enumerable.Empty<XElement>())
        {
            var name = NormalizeSheetName((string?)sheet.Attribute("name"));
            var relationshipId = (string?)sheet.Attribute(OfficeRelNs + "id");
            if (relationshipId == null || !relationTargets.TryGetValue(relationshipId, out var target))
                continue;

            if (IsCategorySheet(name))
                categoriesPart = target;
            else if (IsItemSheet(name))
                itemsPart = target;
        }

        if (categoriesPart == null && itemsPart == null)
            throw new InvalidDataException("نام یکی از شیت‌ها باید «دسته‌بندی‌ها» یا Categories و دیگری «آیتم‌ها» یا Items باشد.");

        var categories = categoriesPart == null ? new List<string[]>() : ReadRows(LoadXml(archive, categoriesPart), sharedStrings);
        var items = itemsPart == null ? new List<string[]>() : ReadRows(LoadXml(archive, itemsPart), sharedStrings);
        return new BulkWorkbookData(categories, items);
    }

    private static XDocument LoadXml(ZipArchive archive, string path)
    {
        var entry = archive.GetEntry(path) ?? throw new InvalidDataException($"بخش لازم فایل Excel پیدا نشد: {path}");
        if (entry.Length > MaxXmlPartCharacters)
            throw new InvalidDataException("یکی از بخش‌های فایل Excel بیش از حد بزرگ است.");

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxXmlPartCharacters
        });
        return XDocument.Load(reader, LoadOptions.None);
    }

    private static List<string> TryLoadSharedStrings(ZipArchive archive)
    {
        if (archive.GetEntry("xl/sharedStrings.xml") == null)
            return new List<string>();

        var document = LoadXml(archive, "xl/sharedStrings.xml");
        return document.Root?.Elements(MainNs + "si")
            .Select(si => string.Concat(si.Descendants(MainNs + "t").Select(t => t.Value)))
            .ToList() ?? new List<string>();
    }

    private static List<string[]> ReadRows(XDocument worksheet, List<string> sharedStrings)
    {
        var rows = new List<string[]>();
        foreach (var row in worksheet.Root?.Element(MainNs + "sheetData")?.Elements(MainNs + "row") ?? Enumerable.Empty<XElement>())
        {
            var cells = new SortedDictionary<int, string>();
            foreach (var cell in row.Elements(MainNs + "c"))
            {
                var reference = (string?)cell.Attribute("r");
                if (string.IsNullOrWhiteSpace(reference))
                    continue;

                var columnIndex = GetColumnIndex(reference);
                var type = (string?)cell.Attribute("t");
                var value = type == "inlineStr"
                    ? string.Concat(cell.Descendants(MainNs + "t").Select(x => x.Value))
                    : cell.Element(MainNs + "v")?.Value ?? string.Empty;

                if (type == "s" && int.TryParse(value, out var sharedIndex))
                    value = sharedIndex >= 0 && sharedIndex < sharedStrings.Count ? sharedStrings[sharedIndex] : string.Empty;

                cells[columnIndex] = value;
            }

            if (cells.Count == 0)
                continue;

            var values = new string[cells.Keys.Max() + 1];
            foreach (var cell in cells)
                values[cell.Key] = cell.Value;
            rows.Add(values);
        }

        return rows;
    }

    private static int GetColumnIndex(string cellReference)
    {
        var index = 0;
        foreach (var character in cellReference.TakeWhile(char.IsLetter))
            index = index * 26 + char.ToUpperInvariant(character) - 'A' + 1;
        return Math.Max(0, index - 1);
    }

    private static string ResolvePartPath(string target)
    {
        var normalized = target.Replace('\\', '/');
        if (!normalized.StartsWith('/'))
            normalized = normalized.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) ? normalized : $"xl/{normalized}";

        var segments = new List<string>();
        foreach (var segment in normalized.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
                continue;
            if (segment == "..")
            {
                if (segments.Count > 0)
                    segments.RemoveAt(segments.Count - 1);
                continue;
            }
            segments.Add(segment);
        }
        return string.Join('/', segments);
    }

    private static string NormalizeSheetName(string? value) =>
        string.Concat((value ?? string.Empty).Where(char.IsLetterOrDigit))
            .Replace('ي', 'ی').Replace('ى', 'ی').Replace('ك', 'ک').ToLowerInvariant();

    private static bool IsCategorySheet(string name) =>
        name is "دستهبندیها" or "دستهبندی" or "categories" or "category" or "menucategories";

    private static bool IsItemSheet(string name) =>
        name is "آیتمها" or "آیتم" or "اقلام" or "items" or "item" or "menuitems";
}
