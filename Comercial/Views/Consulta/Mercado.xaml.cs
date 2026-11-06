using Comercial.DataBase;
using Npgsql;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace Comercial.Views.Consulta;

public partial class Mercado : UserControl
{
    private bool carregado;
    private bool carregando;

    public Mercado()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (carregado || carregando)
            return;

        carregando = true;
        mercadoGrid.IsBusy = true;
        try
        {
            if (!int.TryParse(DataBaseSettings.Instance.Database, out var ano) || ano < 1 || ano > 9999)
                throw new InvalidOperationException("O banco configurado deve informar um ano válido.");

            await using var connection = new NpgsqlConnection(DataBaseSettings.Instance.ConnectionString);
            await connection.OpenAsync();
            await PrepararMercadoAsync(connection, ano);
            await using var command = new NpgsqlCommand(
                "SELECT * FROM comercial.view_mercado_dinamico;", connection)
            {
                CommandTimeout = 180
            };
            await using var reader = await command.ExecuteReaderAsync();
            var dados = new DataTable();
            dados.Load(reader);
            mercadoGrid.ItemsSource = dados.DefaultView;
            carregado = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível carregar o mercado.\n\n{ex.Message}",
                "Mercado", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            mercadoGrid.IsBusy = false;
            carregando = false;
        }
    }

    private static async Task PrepararMercadoAsync(NpgsqlConnection connection, int ano)
    {
        await using var transaction = await connection.BeginTransactionAsync();
        const string sql = """
            LOCK TABLE comercial.tbl_mercado IN SHARE ROW EXCLUSIVE MODE;

            INSERT INTO comercial.tbl_mercado (sigla)
            SELECT DISTINCT c.sigla
            FROM comercial.clientes AS c
            LEFT JOIN comercial.tbl_mercado AS m ON c.sigla = m.sigla
            WHERE c.tipo = 'SHOPPING'
              AND c.inativo = '0'
              AND m.sigla IS NULL;

            UPDATE comercial.tbl_mercado AS m
            SET verba_interna_briefing = v."int",
                verba_externa_briefing = v."ext"
            FROM comercial.qry_verba_real AS v
            WHERE v.sigla = m.sigla AND v.verba > 0;

            UPDATE comercial.tbl_mercado AS m
            SET ultimo_ano = @ano,
                ultima_empresa = 'CIPOLATTI',
                fecha_atual = v.somadevalorliquido,
                chance = 1,
                obs_chance = 'APROVADO'
            FROM comercial.view_valor_liq_fecha_atual AS v
            WHERE v.sigla = m.sigla;
            """;
        await using var command = new NpgsqlCommand(sql, connection, transaction)
        {
            CommandTimeout = 180
        };
        command.Parameters.AddWithValue("ano", ano);
        await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
    }
}
