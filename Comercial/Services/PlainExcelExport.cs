using ClosedXML.Excel;

namespace Comercial.Services;

internal static class PlainExcelExport
{
    public static void Save(XLWorkbook source, string path)
    {
        using var output = new XLWorkbook();
        foreach (var sheet in source.Worksheets)
        {
            var target = output.Worksheets.Add(sheet.Name);
            foreach (var cell in sheet.CellsUsed(XLCellsUsedOptions.Contents))
            {
                var destination = target.Cell(cell.Address.RowNumber, cell.Address.ColumnNumber);
                if (cell.HasFormula)
                    destination.FormulaA1 = cell.FormulaA1;
                else
                    destination.Value = cell.Value;

                if (!cell.HasFormula && cell.DataType == XLDataType.DateTime)
                    destination.Style.DateFormat.Format = "dd/mm/yyyy";
                else if (!cell.HasFormula && cell.DataType == XLDataType.TimeSpan)
                    destination.Style.NumberFormat.Format = "[h]:mm:ss";
            }
        }
        output.SaveAs(path);
    }
}
