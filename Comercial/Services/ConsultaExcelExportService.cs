using ClosedXML.Excel;
using Comercial.DataBase;
using Npgsql;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace Comercial.Services;

public class ConsultaExcelExportService
{
    private readonly DataBaseSettings baseSettings = DataBaseSettings.Instance;

    public async Task<string> ExportarQueryAsync(string sql, string nomeArquivoBase)
    {
        await using var connection = new NpgsqlConnection(baseSettings.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(sql, connection)
        {
            CommandTimeout = 180
        };

        await using var reader = await command.ExecuteReaderAsync();
        var table = new DataTable();
        table.Load(reader);

        var nomeArquivo = $"{SanitizarNomeArquivo(nomeArquivoBase)}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var caminho = baseSettings.ResolveImpressosPath(nomeArquivo);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Consulta");
        var excelTable = worksheet.Cell(1, 1).InsertTable(table, "Dados", true);
        excelTable.ShowAutoFilter = true;

        var range = worksheet.RangeUsed();
        if (range is not null)
        {
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        }

        var header = worksheet.Row(1);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightGray;

        for (var columnIndex = 0; columnIndex < table.Columns.Count; columnIndex++)
        {
            var column = table.Columns[columnIndex];
            var excelColumn = worksheet.Column(columnIndex + 1);

            if (column.DataType == typeof(DateTime))
                excelColumn.Style.DateFormat.Format = "dd/mm/yyyy";
            else if (column.DataType == typeof(decimal) || column.DataType == typeof(double) || column.DataType == typeof(float))
                excelColumn.Style.NumberFormat.Format = "#,##0.00";
            else if (column.DataType == typeof(int) || column.DataType == typeof(long) || column.DataType == typeof(short))
                excelColumn.Style.NumberFormat.Format = "#,##0";
        }

        worksheet.Columns().AdjustToContents();
        workbook.SaveAs(caminho);

        Process.Start(new ProcessStartInfo(caminho)
        {
            UseShellExecute = true
        });

        return caminho;
    }

    private static string SanitizarNomeArquivo(string nome)
    {
        var invalido = Regex.Escape(new string(Path.GetInvalidFileNameChars()));
        return Regex.Replace(nome, $"[{invalido}]+", "_").Trim('_');
    }
}
