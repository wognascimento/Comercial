using Comercial.Data;
using Comercial.Data.Model;
using Comercial.DataBase;
using Comercial.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using Dapper;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Telerik.Windows.Controls;
using Telerik.Windows.Controls.GridView;
using Telerik.Windows.Data;

namespace Comercial.Views.Consulta;

public partial class Aprovados : UserControl
{
    private readonly Dictionary<AprovadoHistoricoModel, string> snapshots = [];

    static Aprovados()
    {
        SqlMapper.AddTypeHandler(new DateOnlyToDateTimeHandler());
    }

    public Aprovados()
    {
        InitializeComponent();
        DataContext = new AprovadosViewModel();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;

        if (DataContext is not AprovadosViewModel vm)
            return;

        try
        {
            aprovadosGrid.IsBusy = true;
            await vm.CarregarAsync();

            colSigla.ItemsSource = vm.Siglas;
            colServico.ItemsSource = vm.Servicos;
            colTema.ItemsSource = vm.Temas;
            AplicarFiltroAno(vm.AnoFiltroSelecionado?.ano);

            snapshots.Clear();
            foreach (var aprovado in vm.Aprovados)
                snapshots[aprovado] = CriarSnapshot(aprovado);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível carregar os aprovados.\n\n{ex.Message}",
                "Aprovados",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            aprovadosGrid.IsBusy = false;
        }
    }

    private void AnoFiltro_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is not AprovadosViewModel vm)
            return;

        AplicarFiltroAno(vm.AnoFiltroSelecionado?.ano);
    }

    private void AplicarFiltroAno(int? ano)
    {
        RemoverFiltroAno();

        if (ano is null)
            return;

        aprovadosGrid.FilterDescriptors.Add(new FilterDescriptor
        {
            Member = nameof(AprovadoHistoricoModel.ano),
            Operator = FilterOperator.IsEqualTo,
            Value = ano
        });
    }

    private void RemoverFiltroAno()
    {
        for (var i = aprovadosGrid.FilterDescriptors.Count - 1; i >= 0; i--)
        {
            if (aprovadosGrid.FilterDescriptors[i] is FilterDescriptor filtro &&
                filtro.Member == nameof(AprovadoHistoricoModel.ano))
            {
                aprovadosGrid.FilterDescriptors.RemoveAt(i);
            }
        }
    }

    private void AprovadosGrid_AddingNewDataItem(object sender, GridViewAddingNewEventArgs e)
    {
        if (DataContext is not AprovadosViewModel vm)
            return;

        var novoAprovado = new AprovadoHistoricoModel
        {
            ano = vm.AnoFiltroSelecionado?.ano ?? vm.AnoBancoDados,
            servico = string.Empty
        };

        vm.PrepararItem(novoAprovado);
        e.NewObject = novoAprovado;
    }

    private void AprovadosGrid_CellEditEnded(object sender, GridViewCellEditEndedEventArgs e)
    {
        if (DataContext is not AprovadosViewModel vm ||
            e.Cell?.DataContext is not AprovadoHistoricoModel aprovado)
        {
            return;
        }

        var coluna = e.Cell.Column.UniqueName;
        if (coluna == "sigla")
        {
            vm.AtualizarSiglasFecha(aprovado, limparValorInvalido: true);

            if (!aprovado.siglas_fecha_disponiveis.Contains(aprovado.sigla_fecha ?? string.Empty))
            {
                aprovado.sigla_fecha = null;
                aprovado.sigla_servico = null;
            }
        }
        else if (coluna == "sigla_fecha")
        {
            aprovado.sigla_servico = aprovado.sigla_fecha;
        }
    }

    private void AprovadosGrid_RowValidating(object sender, GridViewRowValidatingEventArgs e)
    {
        if (e.Row?.Item is not AprovadoHistoricoModel aprovado || EstaLinhaVazia(aprovado))
            return;

        if (string.IsNullOrWhiteSpace(aprovado.sigla))
            AdicionarErro(e, "Informe a SIGLA.", "sigla");

        if (string.IsNullOrWhiteSpace(aprovado.sigla_servico))
            AdicionarErro(e, "Informe a SIGLA SERVIÇO.", "sigla_servico");
    }

    private async void AprovadosGrid_RowValidated(object sender, GridViewRowValidatedEventArgs e)
    {
        if (e.Row?.Item is not AprovadoHistoricoModel aprovado ||
            DataContext is not AprovadosViewModel vm)
        {
            return;
        }

        var isNovaLinha = aprovado.row_id is null;
        if (isNovaLinha && EstaLinhaVazia(aprovado))
        {
            vm.Aprovados.Remove(aprovado);
            return;
        }

        var snapshotAtual = CriarSnapshot(aprovado);
        if (!isNovaLinha &&
            snapshots.TryGetValue(aprovado, out var snapshotAnterior) &&
            snapshotAnterior == snapshotAtual)
        {
            return;
        }

        try
        {
            aprovadosGrid.IsBusy = true;
            aprovado.row_id = await vm.SalvarAsync(aprovado);
            vm.AtualizarSiglasFecha(aprovado);
            snapshots[aprovado] = CriarSnapshot(aprovado);
            aprovadosGrid.Items.Refresh();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível salvar o aprovado.\n\n{ex.Message}",
                "Aprovados",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            if (isNovaLinha)
                vm.Aprovados.Remove(aprovado);
        }
        finally
        {
            aprovadosGrid.IsBusy = false;
        }
    }

    private static void AdicionarErro(GridViewRowValidatingEventArgs e, string mensagem, string propriedade)
    {
        e.IsValid = false;
        e.ValidationResults.Add(new GridViewCellValidationResult
        {
            ErrorMessage = mensagem,
            PropertyName = propriedade
        });
    }

    private static bool EstaLinhaVazia(AprovadoHistoricoModel aprovado)
    {
        return string.IsNullOrWhiteSpace(aprovado.sigla) &&
               string.IsNullOrWhiteSpace(aprovado.sigla_fecha) &&
               string.IsNullOrWhiteSpace(aprovado.sigla_servico) &&
               string.IsNullOrWhiteSpace(aprovado.servico) &&
               aprovado.data_aprov is null &&
               string.IsNullOrWhiteSpace(aprovado.tema) &&
               string.IsNullOrWhiteSpace(aprovado.empresa) &&
               string.IsNullOrWhiteSpace(aprovado.produtos) &&
               string.IsNullOrWhiteSpace(aprovado.diretor_projeto) &&
               aprovado.nivel is null &&
               string.IsNullOrWhiteSpace(aprovado.tipo_montagem) &&
               aprovado.vip is null;
    }

    private static string CriarSnapshot(AprovadoHistoricoModel aprovado)
    {
        return string.Join("|",
            aprovado.row_id,
            aprovado.ano,
            Normalizar(aprovado.sigla),
            Normalizar(aprovado.sigla_fecha),
            Normalizar(aprovado.sigla_servico),
            Normalizar(aprovado.servico),
            aprovado.data_aprov?.ToString("O"),
            Normalizar(aprovado.tema),
            Normalizar(aprovado.empresa),
            Normalizar(aprovado.produtos),
            Normalizar(aprovado.diretor_projeto),
            aprovado.nivel,
            Normalizar(aprovado.tipo_montagem),
            aprovado.vip);
    }

    private static string Normalizar(string? valor) => valor?.Trim() ?? string.Empty;
}

public partial class AprovadosViewModel : ObservableObject
{
    private readonly DataBaseSettings baseSettings = DataBaseSettings.Instance;
    private readonly Dictionary<string, ObservableCollection<string>> siglasFechaPorSigla = [];
    private readonly HashSet<AprovadoHistoricoModel> itensMonitorados = [];
    private Dictionary<string, string> colunasAprovados = [];

    [ObservableProperty]
    private ObservableCollection<AprovadoHistoricoModel> aprovados = [];

    [ObservableProperty]
    private ObservableCollection<string> siglas = [];

    [ObservableProperty]
    private ObservableCollection<string> temas = [];

    [ObservableProperty]
    private ObservableCollection<string> servicos = ["NATAL", "PÁSCOA", "DIVERSOS", ""];

    [ObservableProperty]
    private ObservableCollection<AnoFiltroItem> anosFiltro = [];

    [ObservableProperty]
    private AnoFiltroItem? anoFiltroSelecionado;

    public int AnoBancoDados { get; private set; }

    public async Task CarregarAsync()
    {
        using var db = DbConnectionFactory.Create();
        AnoBancoDados = ObterAnoBancoDados();
        colunasAprovados = await ObterColunasAsync(db);

        var siglas = await db.QueryAsync<string>(
            @"SELECT sigla
              FROM comercial.clientes
              WHERE sigla IS NOT NULL AND btrim(sigla) <> ''
              GROUP BY sigla
              ORDER BY sigla;");

        var temas = await db.QueryAsync<string>(
            @"SELECT temas
              FROM comercial.temas
              WHERE temas IS NOT NULL AND btrim(temas) <> ''
              ORDER BY temas;");

        var siglasFecha = await db.QueryAsync<SiglaFechaDto>(
            @"SELECT sigla, siglafecha, ano
              FROM comercial.tblfecha
              WHERE ano = @ano
              GROUP BY sigla, siglafecha, ano
              ORDER BY sigla, siglafecha;",
            new { ano = AnoBancoDados });

        siglasFechaPorSigla.Clear();
        foreach (var grupo in siglasFecha.Where(x => !string.IsNullOrWhiteSpace(x.sigla)).GroupBy(x => x.sigla!.Trim()))
        {
            siglasFechaPorSigla[grupo.Key] = new ObservableCollection<string>(
                grupo.Select(x => x.siglafecha)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct()
                    .OrderBy(x => x)!);
        }

        var aprovados = (await db.QueryAsync<AprovadoHistoricoModel>(CriarSelectAprovadosSql())).ToList();

        foreach (var aprovado in aprovados)
        {
            aprovado.ano ??= AnoBancoDados;
            PrepararItem(aprovado);
        }

        Siglas = new ObservableCollection<string>(siglas);
        Temas = new ObservableCollection<string>(temas);
        var anos = aprovados.Select(x => x.ano ?? AnoBancoDados)
                .Concat(new[] { AnoBancoDados })
                .Distinct()
                .OrderByDescending(x => x)
                .Select(x => new AnoFiltroItem(x, x.ToString()))
                .ToList();

        AnosFiltro = new ObservableCollection<AnoFiltroItem>(
            new[] { new AnoFiltroItem(null, "Todos") }.Concat(anos));
        AnoFiltroSelecionado = AnosFiltro.FirstOrDefault(x => x.ano == AnoBancoDados) ?? AnosFiltro.FirstOrDefault();
        Aprovados = new ObservableCollection<AprovadoHistoricoModel>(aprovados);
    }

    public void PrepararItem(AprovadoHistoricoModel aprovado)
    {
        AtualizarSiglasFecha(aprovado);

        if (itensMonitorados.Add(aprovado))
            aprovado.PropertyChanged += Aprovado_PropertyChanged;
    }

    public void AtualizarSiglasFecha(AprovadoHistoricoModel aprovado, bool limparValorInvalido = false)
    {
        var sigla = Texto(aprovado.sigla);
        aprovado.siglas_fecha_disponiveis = sigla is not null &&
                                            siglasFechaPorSigla.TryGetValue(sigla, out var siglasFecha)
            ? siglasFecha
            : [];

        if (limparValorInvalido &&
            !string.IsNullOrWhiteSpace(aprovado.sigla_fecha) &&
            !aprovado.siglas_fecha_disponiveis.Contains(aprovado.sigla_fecha))
        {
            aprovado.sigla_fecha = null;
            aprovado.sigla_servico = null;
        }
    }

    private void Aprovado_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not AprovadoHistoricoModel aprovado)
            return;

        if (e.PropertyName == nameof(AprovadoHistoricoModel.sigla))
        {
            AtualizarSiglasFecha(aprovado, limparValorInvalido: true);
        }
        else if (e.PropertyName == nameof(AprovadoHistoricoModel.sigla_fecha))
        {
            aprovado.sigla_servico = aprovado.sigla_fecha;
        }
    }

    public async Task<string?> SalvarAsync(AprovadoHistoricoModel aprovado)
    {
        using var db = DbConnectionFactory.Create();
        colunasAprovados = colunasAprovados.Count == 0
            ? await ObterColunasAsync(db)
            : colunasAprovados;

        var valores = CriarValoresPersistencia(aprovado);
        if (valores.Count == 0)
            return aprovado.row_id;

        if (aprovado.row_id is null)
        {
            var colunas = valores.Keys.ToArray();
            var sql = $@"INSERT INTO comercial.aprovados
                            ({string.Join(", ", colunas)})
                         VALUES
                            ({string.Join(", ", colunas.Select(c => "@" + c))})
                         RETURNING ctid::text;";

            return await db.ExecuteScalarAsync<string?>(sql, CriarParametros(valores));
        }
        else
        {
            var colunas = valores.Keys.ToArray();
            var sql = $@"UPDATE comercial.aprovados
                         SET {string.Join(", ", colunas.Select(c => $"{c} = @{c}"))}
                         WHERE ctid = CAST(@row_id AS tid)
                         RETURNING ctid::text;";

            var parametros = CriarParametros(valores);
            parametros.Add("row_id", aprovado.row_id);
            return await db.ExecuteScalarAsync<string?>(sql, parametros);
        }
    }

    private Dictionary<string, object?> CriarValoresPersistencia(AprovadoHistoricoModel aprovado)
    {
        var valores = new Dictionary<string, object?>();

        AdicionarValor(valores, "ano", aprovado.ano ?? AnoBancoDados);
        AdicionarValor(valores, "sigla", Texto(aprovado.sigla));
        AdicionarValor(valores, "sigla_fecha", Texto(aprovado.sigla_fecha));
        AdicionarValor(valores, "sigla_servico", Texto(aprovado.sigla_servico));
        AdicionarValor(valores, "servico", Texto(aprovado.servico));
        AdicionarValor(valores, "data_aprov", ParaUtc(aprovado.data_aprov));
        AdicionarValor(valores, "tema", Texto(aprovado.tema));
        AdicionarValor(valores, "empresa", Texto(aprovado.empresa));
        AdicionarValor(valores, "produtos", Texto(aprovado.produtos));
        AdicionarValor(valores, "diretor_projeto", Texto(aprovado.diretor_projeto));
        AdicionarValor(valores, "nivel", aprovado.nivel);
        AdicionarValor(valores, "tipo_montagem", Texto(aprovado.tipo_montagem));
        AdicionarValor(valores, "vip", ValorBooleano("vip", aprovado.vip));
        AdicionarValor(valores, "alterado_por", baseSettings.Username);
        AdicionarValor(valores, "data_altera", DateTime.UtcNow);

        return valores;
    }

    private void AdicionarValor(Dictionary<string, object?> valores, string coluna, object? valor)
    {
        if (colunasAprovados.ContainsKey(coluna))
            valores[coluna] = valor;
    }

    private object? ValorBooleano(string coluna, bool? valor)
    {
        if (valor is null)
            return null;

        return colunasAprovados.TryGetValue(coluna, out var tipo) &&
               (tipo.Contains("char", StringComparison.OrdinalIgnoreCase) ||
                tipo.Contains("text", StringComparison.OrdinalIgnoreCase))
            ? valor.Value ? "1" : "0"
            : valor;
    }

    private string CriarSelectAprovadosSql()
    {
        return $@"SELECT {SelecionarColuna("ano", $"{AnoBancoDados}::integer")} AS ano,
                         ctid::text AS row_id,
                         {SelecionarColuna("sigla", "NULL::text")} AS sigla,
                         {SelecionarColuna("sigla_fecha", "NULL::text")} AS sigla_fecha,
                         {SelecionarColuna("sigla_servico", "NULL::text")} AS sigla_servico,
                         {SelecionarColuna("servico", "NULL::text")} AS servico,
                         {SelecionarColuna("data_aprov", "NULL::timestamp")} AS data_aprov,
                         {SelecionarColuna("tema", "NULL::text")} AS tema,
                         {SelecionarColuna("empresa", "NULL::text")} AS empresa,
                         {SelecionarColuna("produtos", "NULL::text")} AS produtos,
                         {SelecionarColuna("diretor_projeto", "NULL::text")} AS diretor_projeto,
                         {SelecionarColuna("nivel", "NULL::integer")} AS nivel,
                         {SelecionarColuna("tipo_montagem", "NULL::text")} AS tipo_montagem,
                         {SelecionarVip()} AS vip
                  FROM comercial.aprovados
                  ORDER BY sigla, sigla_servico;";
    }

    private string SelecionarVip()
    {
        return colunasAprovados.ContainsKey("vip")
            ? "CASE WHEN COALESCE(vip, '') IN ('1', 'S', 's', 'T', 't', 'Y', 'y', 'true', 'TRUE') THEN true ELSE false END"
            : "NULL::boolean";
    }

    private string SelecionarColuna(string coluna, string fallback)
    {
        return colunasAprovados.ContainsKey(coluna)
            ? coluna
            : fallback;
    }

    private static DynamicParameters CriarParametros(Dictionary<string, object?> valores)
    {
        var parametros = new DynamicParameters();
        foreach (var valor in valores)
            parametros.Add(valor.Key, valor.Value);

        return parametros;
    }

    private static string? Texto(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    private static DateTime? ParaUtc(DateTime? valor)
    {
        if (valor is null)
            return null;

        return valor.Value.Kind switch
        {
            DateTimeKind.Utc => valor.Value,
            DateTimeKind.Local => valor.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(valor.Value, DateTimeKind.Local).ToUniversalTime()
        };
    }

    private static async Task<Dictionary<string, string>> ObterColunasAsync(IDbConnection db)
    {
        var colunas = await db.QueryAsync<ColunaTabelaDto>(
            @"SELECT column_name, data_type
              FROM information_schema.columns
              WHERE table_schema = 'comercial'
                AND table_name = 'aprovados';");

        return colunas.ToDictionary(x => x.column_name, x => x.data_type, StringComparer.OrdinalIgnoreCase);
    }

    private int ObterAnoBancoDados()
    {
        return int.TryParse(baseSettings.Database, out var ano)
            ? ano
            : DateTime.Today.Year;
    }

    private sealed class SiglaFechaDto
    {
        public string? sigla { get; set; }
        public string? siglafecha { get; set; }
        public int? ano { get; set; }
    }

    private sealed class ColunaTabelaDto
    {
        public string column_name { get; set; } = string.Empty;
        public string data_type { get; set; } = string.Empty;
    }

    public sealed class AnoFiltroItem(int? ano, string descricao)
    {
        public int? ano { get; } = ano;
        public string descricao { get; } = descricao;
    }
}
