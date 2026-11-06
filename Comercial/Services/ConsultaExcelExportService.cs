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
        for (var columnIndex = 0; columnIndex < table.Columns.Count; columnIndex++)
        {
            worksheet.Cell(1, columnIndex + 1).Value = table.Columns[columnIndex].ColumnName;
        }
        if (table.Rows.Count > 0)
            worksheet.Cell(2, 1).InsertData(table);
        PlainExcelExport.Save(workbook, caminho);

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
