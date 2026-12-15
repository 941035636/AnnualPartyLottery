using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace AnnualPartyLottery
{
    internal static class ResultWorkbook
    {
        private static readonly XNamespace Sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string Document = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string Package = "http://schemas.openxmlformats.org/package/2006/relationships";
        private const string Types = "http://schemas.openxmlformats.org/package/2006/content-types";

        internal static void Write(string path, IReadOnlyList<WinningRecord> records)
        {
            var rows = new[] { new[] { "工号", "姓名", "部门", "奖项", "奖品", "中奖时间（UTC）" } }
                .Concat(records.Select(record => new[] { record.ParticipantId, record.ParticipantName, record.Department,
                    record.AwardName, record.PrizeName, record.DrawTime }));
            AtomicFile.Write(path, stream =>
            {
                using (var workbook = new ZipArchive(stream, ZipArchiveMode.Create, true))
                {
                    Put(workbook, "[Content_Types].xml", new XElement((XNamespace)Types + "Types",
                        new XElement((XNamespace)Types + "Default", new XAttribute("Extension", "rels"),
                            new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                        Part("/xl/workbook.xml", "sheet.main"), Part("/xl/worksheets/sheet1.xml", "worksheet")));
                    Put(workbook, "_rels/.rels", Link("officeDocument", "xl/workbook.xml"));
                    Put(workbook, "xl/_rels/workbook.xml.rels", Link("worksheet", "worksheets/sheet1.xml"));
                    Put(workbook, "xl/workbook.xml", new XElement(Sheet + "workbook", new XElement(Sheet + "sheets",
                        new XElement(Sheet + "sheet", new XAttribute("name", "中奖汇总"), new XAttribute("sheetId", 1),
                            new XAttribute((XNamespace)Document + "id", "rId1")))));
                    var widths = new[] { 20, 30, 26, 15, 30, 42 };
                    Put(workbook, "xl/worksheets/sheet1.xml", new XElement(Sheet + "worksheet",
                        new XElement(Sheet + "cols", widths.Select((width, i) => new XElement(Sheet + "col",
                            new XAttribute("min", i + 1), new XAttribute("max", i + 1),
                            new XAttribute("width", width), new XAttribute("customWidth", 1)))),
                        new XElement(Sheet + "sheetData", rows.Select((cells, row) => new XElement(Sheet + "row",
                            new XAttribute("r", row + 1), cells.Select((value, col) => new XElement(Sheet + "c",
                                new XAttribute("r", ((char)('A' + col)).ToString() + (row + 1)),
                                new XAttribute("t", "inlineStr"), new XElement(Sheet + "is",
                                    new XElement(Sheet + "t", new XAttribute(XNamespace.Xml + "space", "preserve"),
                                        value ?? "")))))))));
                }
            });
        }

        private static XElement Part(string name, string type) => new XElement((XNamespace)Types + "Override",
            new XAttribute("PartName", name),
            new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml." + type + "+xml"));

        private static XElement Link(string type, string target) => new XElement((XNamespace)Package + "Relationships",
            new XElement((XNamespace)Package + "Relationship", new XAttribute("Id", "rId1"),
                new XAttribute("Type", Document + "/" + type), new XAttribute("Target", target)));

        private static void Put(ZipArchive workbook, string path, XElement content)
        {
            using (var part = workbook.CreateEntry(path).Open())
                new XDocument(content).Save(part);
        }
    }
}
