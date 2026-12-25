using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace DataAnalysis.Infrastructure.Excel;

/// <summary>
/// ClosedXML formülleri hesaplayabilir ama hesapladığı değeri dosyaya yazmaz;
/// formül hücreleri değersiz kaydedilir. Excel indirilen dosyayı Korumalı
/// Görünüm'de açar ve orada yeniden hesaplamaz: rapor "Düzenlemeyi Etkinleştir"e
/// basılana kadar boş görünür; önizlemeler ve mobil görüntüleyiciler de hiç
/// hesaplamaz. Bu sınıf ClosedXML'in hesapladığı değerleri formüllerin yanına
/// yazar ve Excel'e dosyayı açarken yine de baştan hesaplamasını söyler.
/// </summary>
public static class ExcelFormulaCache
{
    /// <summary>Formül hücrelerinin değerini toplar; <see cref="XLWorkbook.RecalculateAllFormulas"/> sonrası çağrılır.</summary>
    public static Dictionary<(string Sheet, string Cell), XLCellValue> Collect(XLWorkbook workbook)
    {
        var values = new Dictionary<(string, string), XLCellValue>();
        foreach (var ws in workbook.Worksheets)
        foreach (var cell in ws.CellsUsed(c => c.HasFormula))
            values[(ws.Name, cell.Address.ToStringRelative())] = cell.Value;
        return values;
    }

    public static byte[] Write(byte[] workbook, IReadOnlyDictionary<(string Sheet, string Cell), XLCellValue> values)
    {
        using var stream = new MemoryStream();
        stream.Write(workbook, 0, workbook.Length);
        stream.Position = 0;

        using (var doc = SpreadsheetDocument.Open(stream, isEditable: true))
        {
            var workbookPart = doc.WorkbookPart!;

            foreach (var sheet in workbookPart.Workbook.Sheets!.Elements<Sheet>())
            {
                var part = (WorksheetPart)workbookPart.GetPartById(sheet.Id!.Value!);
                var name = sheet.Name!.Value!;

                foreach (var cell in part.Worksheet.Descendants<Cell>())
                {
                    if (cell.CellFormula is null || cell.CellReference?.Value is not { } address) continue;
                    if (!values.TryGetValue((name, address), out var value)) continue;

                    if (value.IsNumber)
                    {
                        cell.CellValue = new CellValue(value.GetNumber());
                        cell.DataType = null;
                    }
                    else if (value.IsText)
                    {
                        cell.CellValue = new CellValue(value.GetText());
                        cell.DataType = CellValues.String;
                    }
                    else if (value.IsBoolean)
                    {
                        cell.CellValue = new CellValue(value.GetBoolean() ? "1" : "0");
                        cell.DataType = CellValues.Boolean;
                    }
                }

                part.Worksheet.Save();
            }

            // Değerler önizleme içindir; Excel açınca yine kendisi hesaplasın.
            var calc = workbookPart.Workbook.CalculationProperties
                       ?? workbookPart.Workbook.AppendChild(new CalculationProperties());
            calc.FullCalculationOnLoad = true;
            workbookPart.Workbook.Save();
        }

        return stream.ToArray();
    }
}
