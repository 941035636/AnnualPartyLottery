using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace AnnualPartyLottery
{
    public static class ExcelService
    {
        private static readonly XNamespace Spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace DocumentLinks = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private static readonly XNamespace PackageLinks = "http://schemas.openxmlformats.org/package/2006/relationships";

        public static IReadOnlyList<Participant> ReadParticipants(string path) => ReadParticipants(path, out _);

        internal static IReadOnlyList<Participant> ReadParticipants(string path, out string digest)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    using (var hash = System.Security.Cryptography.SHA256.Create())
                        digest = Convert.ToBase64String(hash.ComputeHash(stream));
                    stream.Position = 0;
                    using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                        return ReadWorkbook(archive);
                }
            }
            catch (FileNotFoundException e) { throw MissingRoster(e); }
            catch (DirectoryNotFoundException e) { throw MissingRoster(e); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                e is XmlException || e is InvalidDataException || e is FormatException || e is OverflowException)
            {
                throw new ConfigurationException("无法读取人员名单，请检查 Participants.xlsx 是否有效且可读。", e);
            }
        }

        private static ConfigurationException MissingRoster(Exception cause) =>
            new ConfigurationException("缺少当前运行模式的 Participants.xlsx 人员名单。", cause);

        private static IReadOnlyList<Participant> ReadWorkbook(ZipArchive archive)
        {
            var workbook = ReadXml(archive, "xl/workbook.xml");
            var links = ReadXml(archive, "xl/_rels/workbook.xml.rels").Root.Elements(PackageLinks + "Relationship").ToArray();
            var firstSheet = workbook.Root.Element(Spreadsheet + "sheets")?.Elements(Spreadsheet + "sheet").FirstOrDefault();
            string sheetId = (string)firstSheet?.Attribute(DocumentLinks + "id");
            var sheetLink = links.FirstOrDefault(link => (string)link.Attribute("Id") == sheetId);
            if (sheetLink == null || !HasType(sheetLink, "worksheet"))
                throw new ConfigurationException("人员名单的第一个工作表无效。");

            var sharedLink = links.FirstOrDefault(link => HasType(link, "sharedStrings"));
            var shared = sharedLink == null ? Array.Empty<string>() : ReadXml(archive, PartName(sharedLink)).Root
                .Elements(Spreadsheet + "si").Select(TextRuns).ToArray();
            var stylesLink = links.FirstOrDefault(link => HasType(link, "styles"));
            var styles = stylesLink == null ? null : ReadXml(archive, PartName(stylesLink)).Root;
            var formats = ReadNumberFormats(styles);
            var rows = ReadXml(archive, PartName(sheetLink)).Root.Element(Spreadsheet + "sheetData")?.Elements(Spreadsheet + "row");
            if (rows == null)
                throw new ConfigurationException("人员名单没有工作表数据。");

            var participants = new List<Participant>();
            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            var headers = new Dictionary<string, string>(StringComparer.Ordinal);
            var lastRow = 0;
            foreach (var row in rows)
            {
                var number = (int?)row.Attribute("r") ?? lastRow + 1;
                if (number <= lastRow)
                    throw new ConfigurationException("人员名单的行编号无效。");
                lastRow = number;
                var cells = ReadCells(row, number);
                if (number == 1)
                {
                    foreach (var cell in cells)
                    {
                        var value = CellText(cell.Value, shared, formats, false, number);
                        if (value != "工号" && value != "姓名" && value != "部门")
                            continue;
                        if (headers.ContainsKey(value))
                            throw new ConfigurationException($"人员名单第一行有重复的“{value}”表头。");
                        headers.Add(value, cell.Key);
                    }
                    RequireHeaders(headers);
                    continue;
                }

                RequireHeaders(headers);
                if (!cells.Values.Any(cell => HasContent(cell, shared, formats, number)))
                    continue;
                var id = ReadField(cells, headers, "工号", shared, formats, number);
                var name = ReadField(cells, headers, "姓名", shared, formats, number);
                var department = ReadField(cells, headers, "部门", shared, formats, number);
                if (id.Length == 0 || name.Length == 0)
                    throw new ConfigurationException($"人员名单第 {number} 行缺少工号或姓名。");
                if (ids.TryGetValue(id, out var originalRow))
                    throw new ConfigurationException($"人员名单第 {number} 行与第 {originalRow} 行工号重复。");
                ids.Add(id, number);
                participants.Add(new Participant(id, name, department));
            }

            RequireHeaders(headers);
            if (participants.Count == 0)
                throw new ConfigurationException("人员名单没有有效的参与人员。");
            return participants.AsReadOnly();
        }

        private static void RequireHeaders(Dictionary<string, string> headers)
        {
            if (!headers.ContainsKey("工号") || !headers.ContainsKey("姓名"))
                throw new ConfigurationException("人员名单第一行必须包含“工号”和“姓名”表头。");
        }

        private static Dictionary<string, XElement> ReadCells(XElement row, int number)
        {
            var result = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (var cell in row.Elements(Spreadsheet + "c"))
            {
                var address = (string)cell.Attribute("r") ?? "";
                var column = new string(address.TakeWhile(ch => ch >= 'A' && ch <= 'Z').ToArray());
                if (column.Length == 0 || address.Substring(column.Length) != number.ToString(CultureInfo.InvariantCulture)
                    || result.ContainsKey(column))
                    throw new ConfigurationException($"人员名单第 {number} 行的单元格地址无效。");
                result.Add(column, cell);
            }
            return result;
        }

        private static string ReadField(Dictionary<string, XElement> cells, Dictionary<string, string> headers,
            string field, string[] shared, string[] formats, int row)
        {
            return headers.TryGetValue(field, out var column) && cells.TryGetValue(column, out var cell)
                ? CellText(cell, shared, formats, field == "工号", row)
                : "";
        }

        private static bool HasContent(XElement cell, string[] shared, string[] formats, int row)
        {
            if ((string)cell.Attribute("t") == "s")
                return CellText(cell, shared, formats, false, row).Length > 0;
            return cell.Element(Spreadsheet + "f") != null || (string)cell.Attribute("t") == "e" ||
                !string.IsNullOrWhiteSpace((string)cell.Element(Spreadsheet + "v")) ||
                !string.IsNullOrWhiteSpace(TextRuns(cell.Element(Spreadsheet + "is")));
        }

        private static string CellText(XElement cell, string[] shared, string[] formats, bool isId, int row)
        {
            var type = (string)cell.Attribute("t");
            if (cell.Element(Spreadsheet + "f") != null || type == "e")
                throw new ConfigurationException($"人员名单第 {row} 行含公式或错误值，请改为固定文本。");
            if (type == "inlineStr")
                return TextRuns(cell.Element(Spreadsheet + "is")).Trim();
            var value = ((string)cell.Element(Spreadsheet + "v") ?? "").Trim();
            if (value.Length == 0)
                return "";
            if (type == "s")
            {
                if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var i) && i < shared.Length)
                    return shared[i].Trim();
                throw new ConfigurationException($"人员名单第 {row} 行的文本引用无效。");
            }
            if (type == "str")
                return value;
            if (isId && (type == "n" || type == null))
                return NumericId(value, (int?)cell.Attribute("s") ?? 0, formats, row);
            throw new ConfigurationException($"人员名单第 {row} 行包含非文本字段。");
        }

        private static string NumericId(string value, int style, string[] formats, int row)
        {
            var format = style >= 0 && style < formats.Length ? formats[style] : null;
            if (format == null || !decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var id) ||
                id < 0 || id != decimal.Truncate(id) || id >= 1_000_000_000_000_000m)
                throw new ConfigurationException($"人员名单第 {row} 行工号格式不明确，请将工号保存为文本。");
            if (format == "General" || format == "@")
                return id.ToString("0", CultureInfo.InvariantCulture);
            if (format.Length > 0 && format.All(ch => ch == '0'))
                return id.ToString("0", CultureInfo.InvariantCulture).PadLeft(format.Length, '0');
            throw new ConfigurationException($"人员名单第 {row} 行工号使用了无法保留的数字格式，请改为文本。");
        }

        private static string[] ReadNumberFormats(XElement styles)
        {
            var formats = new Dictionary<int, string> { { 0, "General" }, { 1, "0" }, { 49, "@" } };
            var custom = styles?.Element(Spreadsheet + "numFmts")?.Elements(Spreadsheet + "numFmt");
            if (custom != null)
                foreach (var entry in custom)
                    formats[(int)entry.Attribute("numFmtId")] = (string)entry.Attribute("formatCode");
            return styles?.Element(Spreadsheet + "cellXfs")?.Elements(Spreadsheet + "xf")
                .Select(xf => formats.TryGetValue((int?)xf.Attribute("numFmtId") ?? 0, out var code) ? code : null)
                .ToArray() ?? new[] { "General" };
        }

        private static string TextRuns(XElement element) => element == null ? "" : string.Concat(
            element.Elements().Where(child => child.Name == Spreadsheet + "t" || child.Name == Spreadsheet + "r")
                .Select(child => child.Name == Spreadsheet + "t" ? child.Value : (string)child.Element(Spreadsheet + "t")));

        private static bool HasType(XElement link, string type) =>
            (string)link.Attribute("Type") == DocumentLinks.NamespaceName + "/" + type;

        private static string PartName(XElement relationship)
        {
            string target = (string)relationship.Attribute("Target");
            if (string.IsNullOrWhiteSpace(target) || (string)relationship.Attribute("TargetMode") == "External" ||
                target.Contains(":") || target.Contains("\\") || target.Split('/').Contains(".."))
                throw new ConfigurationException("人员名单包含无效的工作簿引用。");
            return target.StartsWith("/", StringComparison.Ordinal) ? target.Substring(1) : "xl/" + target;
        }

        private static XDocument ReadXml(ZipArchive archive, string name)
        {
            var entry = archive.GetEntry(name) ?? throw new InvalidDataException("Missing XLSX part.");
            using (var stream = entry.Open())
            using (var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                MaxCharactersInDocument = 32_000_000
            }))
                return XDocument.Load(reader);
        }
    }
}
