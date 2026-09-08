using Comercial.Data;
using Comercial.Data.Model;
using Comercial.DataBase;
using Comercial.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using Dapper;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Telerik.Windows.Controls;
using Telerik.Windows.Controls.GridView;
using Telerik.Windows.Data;

namespace Comercial.Views.Consulta;

public partial class TabelaFecha : UserControl
{
    private readonly Dictionary<object, string> snapshots = [];

    static TabelaFecha()
    {
        SqlMapper.AddTypeHandler(new DateOnlyToDateTimeHandler());
    }

    public TabelaFecha()
    {
        InitializeComponent();
        DataContext = new TabelaFechaViewModel();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;

        if (DataContext is not TabelaFechaViewModel vm)
            return;

        try
        {
            fechaGrid.IsBusy = true;
            await vm.CarregarAsync();
            AplicarFiltroAno(vm.AnoFiltroSelecionado?.ano);
            RecriarSnapshots(vm.Fechas);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível carregar a Tabela Fecha.\n\n{ex.Message}",
                "Tabela Fecha",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            fechaGrid.IsBusy = false;
        }
    }

    private void AnoFiltro_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is not TabelaFechaViewModel vm)
            return;

        AplicarFiltroAno(vm.AnoFiltroSelecionado?.ano);
    }

    private void TabelaFecha_AddingNewDataItem(object sender, GridViewAddingNewEventArgs e)
    {
        if (DataContext is not TabelaFechaViewModel vm ||
            sender is not RadGridView grid)
        {
            return;
        }

        if (grid.DataContext is TabelaFechaModel fecha)
        {
            e.NewObject = new TabelaFechaDetalheModel
            {
                Opcoes = vm.Opcoes,
                codfecha = fecha.codfecha
            };
            return;
        }

        if (grid.DataContext is TabelaFechaDetalheModel detalhe)
        {
            e.NewObject = new TabelaFechaValorModel
            {
                Opcoes = vm.Opcoes,
                cod_detalhe_fecha = detalhe.cod_detalhe_fecha
            };
            return;
        }

        e.NewObject = new TabelaFechaModel
        {
            Opcoes = vm.Opcoes,
            ano = vm.AnoFiltroSelecionado?.ano ?? vm.AnoBancoDados,
            datafecha = DateTime.Today,
            cadastrado_por = vm.Usuario,
            cadastrado_em = DateTime.UtcNow
        };
    }

    private async void TabelaFecha_RowValidated(object sender, GridViewRowValidatedEventArgs e)
    {
        if (DataContext is not TabelaFechaViewModel vm ||
            sender is not RadGridView grid ||
            e.Row?.Item is null)
        {
            return;
        }

        var item = e.Row.Item;
        if (LinhaVazia(item))
        {
            RemoverLinhaVazia(grid, item);
            return;
        }

        if (snapshots.TryGetValue(item, out var snapshot) && snapshot == CriarSnapshot(item))
            return;

        try
        {
            grid.IsBusy = true;

            switch (item)
            {
                case TabelaFechaModel fecha:
                    await vm.SalvarFechaAsync(fecha);
                    if (!vm.Fechas.Contains(fecha))
                        vm.Fechas.Add(fecha);
                    break;

                case TabelaFechaDetalheModel detalhe:
                    if (grid.DataContext is TabelaFechaModel fechaPai)
                        detalhe.codfecha = fechaPai.codfecha;

                    await vm.SalvarDetalheAsync(detalhe);
                    break;

                case TabelaFechaValorModel valor:
                    if (grid.DataContext is TabelaFechaDetalheModel detalhePai)
                        valor.cod_detalhe_fecha = detalhePai.cod_detalhe_fecha;

                    await vm.SalvarValorAsync(valor);
                    break;
            }

            snapshots[item] = CriarSnapshot(item);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível salvar a Tabela Fecha.\n\n{ex.Message}",
                "Tabela Fecha",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            grid.IsBusy = false;
        }
    }

    private void AplicarFiltroAno(int? ano)
    {
        RemoverFiltroAno();

        if (ano is null)
            return;

        fechaGrid.FilterDescriptors.Add(new FilterDescriptor
        {
            Member = nameof(TabelaFechaModel.ano),
            Operator = FilterOperator.IsEqualTo,
            Value = ano
        });
    }

    private void RemoverFiltroAno()
    {
        for (var i = fechaGrid.FilterDescriptors.Count - 1; i >= 0; i--)
        {
            if (fechaGrid.FilterDescriptors[i] is FilterDescriptor filtro &&
                filtro.Member == nameof(TabelaFechaModel.ano))
            {
                fechaGrid.FilterDescriptors.RemoveAt(i);
            }
        }
    }

    private void RecriarSnapshots(IEnumerable<TabelaFechaModel> fechas)
    {
        snapshots.Clear();
        foreach (var fecha in fechas)
        {
            snapshots[fecha] = CriarSnapshot(fecha);

            foreach (var detalhe in fecha.Detalhes)
            {
                snapshots[detalhe] = CriarSnapshot(detalhe);

                foreach (var valor in detalhe.Valores)
                    snapshots[valor] = CriarSnapshot(valor);
            }
        }
    }

    private static void RemoverLinhaVazia(RadGridView grid, object item)
    {
        switch (item)
        {
            case TabelaFechaModel fecha when grid.ItemsSource is ObservableCollection<TabelaFechaModel> fechas:
                fechas.Remove(fecha);
                break;

            case TabelaFechaDetalheModel detalhe when grid.DataContext is TabelaFechaModel fechaPai:
                fechaPai.Detalhes.Remove(detalhe);
                break;

            case TabelaFechaValorModel valor when grid.DataContext is TabelaFechaDetalheModel detalhePai:
                detalhePai.Valores.Remove(valor);
                break;
        }
    }

    private static bool LinhaVazia(object item)
    {
        return item switch
        {
            TabelaFechaModel fecha => string.IsNullOrWhiteSpace(fecha.sigla) &&
                                      string.IsNullOrWhiteSpace(fecha.siglafecha) &&
                                      string.IsNullOrWhiteSpace(fecha.tipo_fecha) &&
                                      string.IsNullOrWhiteSpace(fecha.tema),
            TabelaFechaDetalheModel detalhe => string.IsNullOrWhiteSpace(detalhe.tipo_detalhe) &&
                                                string.IsNullOrWhiteSpace(detalhe.descricao_detalhe_fecha) &&
                                                string.IsNullOrWhiteSpace(detalhe.tipo_negocio),
            TabelaFechaValorModel valor => string.IsNullOrWhiteSpace(valor.bloco) && valor.valor is null,
            _ => false
        };
    }

    private static string CriarSnapshot(object item)
    {
        return item switch
        {
            TabelaFechaModel fecha => string.Join("|", fecha.codfecha, T(fecha.sigla), T(fecha.siglafecha), fecha.ano,
                T(fecha.tipo_fecha), T(fecha.tipo_negociacao), T(fecha.tipo_remessa), T(fecha.tipo_de_servico),
                fecha.valorliquido, T(fecha.prazo_entrega), T(fecha.transporte), T(fecha.periodomanut), T(fecha.obs),
                fecha.datafecha?.ToString("O"), fecha.classif, T(fecha.diretorfecha), T(fecha.tiponegocio),
                fecha.valor_bruto, fecha.descontoespecial, fecha.descontocomprometimento, T(fecha.anosdecontrato),
                fecha.descontorede, fecha.descontocondpagto, T(fecha.formapagto), T(fecha.tema),
                fecha.data_inauguracao?.ToString("O"), T(fecha.responsavel), fecha.complemento_sem_fecha,
                fecha.valor_contrato, fecha.valor_transporte_incluido, T(fecha.tipo_tema), T(fecha.cancelado)),

            TabelaFechaDetalheModel detalhe => string.Join("|", detalhe.codfecha, detalhe.cod_detalhe_fecha,
                T(detalhe.tipo_detalhe), T(detalhe.descricao_detalhe_fecha), T(detalhe.por_conta),
                T(detalhe.obs_descricao), detalhe.valor_bruto, T(detalhe.tipo_negocio), T(detalhe.tipo_remessa),
                T(detalhe.tipo_servico), T(detalhe.tipo_manutencao), T(detalhe.moeda), detalhe.desconto,
                detalhe.valor_liquido, T(detalhe.condicao_pagamento), T(detalhe.sigla_custo), T(detalhe.tipo_contrato),
                T(detalhe.obs_1), T(detalhe.obs_2), detalhe.desconto_especial, detalhe.desconto_rede,
                detalhe.desconto_cond_pagamento, detalhe.desconto_comprometimento, T(detalhe.anosdecontrato)),

            TabelaFechaValorModel valor => string.Join("|", valor.cod_linha_valor_fecha, valor.cod_detalhe_fecha,
                T(valor.bloco), valor.valor),

            _ => string.Empty
        };

        static string T(string? valor) => valor?.Trim() ?? string.Empty;
    }
}

public partial class TabelaFechaViewModel : ObservableObject
{
    private readonly DataBaseSettings baseSettings = DataBaseSettings.Instance;

    [ObservableProperty]
    private ObservableCollection<TabelaFechaModel> fechas = [];

    [ObservableProperty]
    private ObservableCollection<AnoFiltroItem> anosFiltro = [];

    [ObservableProperty]
    private AnoFiltroItem? anoFiltroSelecionado;

    public int AnoBancoDados { get; private set; }
    public TabelaFechaOpcoes Opcoes { get; } = new();
    public string Usuario => baseSettings.Username;

    public async Task CarregarAsync()
    {
        using var db = DbConnectionFactory.Create();
        AnoBancoDados = ObterAnoBancoDados();
        Opcoes.Clientes = (await db.QueryAsync<TabelaFechaClienteOpcao>("SELECT sigla, grupo FROM comercial.clientes ORDER BY sigla;")).ToList();
        Opcoes.TiposFecha = (await db.QueryAsync<string>("SELECT tipo_fecha FROM comercial.tblfechatipos WHERE ano = @ano ORDER BY tipo_fecha;", new { ano = AnoBancoDados })).ToList();
        Opcoes.Temas = (await db.QueryAsync<string>("SELECT temas FROM comercial.temas ORDER BY temas;")).ToList();
        Opcoes.Detalhes = (await db.QueryAsync<TabelaFechaDetalheOpcao>("SELECT tipo, detalhe FROM comercial.tbl_tipo_detalhe_fecha GROUP BY tipo, detalhe ORDER BY tipo, detalhe;")).ToList();
        Opcoes.Blocos = (await db.QueryAsync<string>("SELECT bloco FROM comercial.proposta_blocos;")).ToList();

        var fechas = (await db.QueryAsync<TabelaFechaModel>(
            @"SELECT f.sigla, c.grupo, f.siglafecha, f.ano::integer AS ano, f.codfecha,
                     f.tipo_fecha, f.tipo_negociacao, f.tipo_remessa, f.tipo_de_servico,
                     f.valorliquido::double precision AS valorliquido, f.prazo_entrega,
                     f.transporte, f.periodomanut, f.obs, f.datafecha::timestamp AS datafecha,
                     f.classif::integer AS classif, f.diretorfecha, f.tiponegocio,
                     f.valor_bruto::double precision AS valor_bruto,
                     f.descontoespecial::double precision AS descontoespecial,
                     f.descontocomprometimento::double precision AS descontocomprometimento,
                     f.anosdecontrato, f.descontorede::double precision AS descontorede,
                     f.descontocondpagto::double precision AS descontocondpagto,
                     f.formapagto, f.robo, f.trem::text AS trem, f.showanimado, f.operadorrobo,
                     f.pistagelo, f.arborismo, f.led_opcional, f.tipooutrosequip,
                     f.respoutrosequiptos, f.valortransporte::double precision AS valortransporte,
                     f.coordenacao, f.equipetecnica, f.equipeapoio, f.passagem, f.hospedagem,
                     f.estadias, f.alimentacao, f.traslados, f.manutpreventiva, f.manutcorretiva,
                     f.limpeza, f.munck, f.plataforma, f.alpinista, f.apoiooutros, f.respoutrosapoio,
                     f.tema, f.siglacontrato, f.datamontagem::timestamp AS datamontagem,
                     f.datadesmontagem::timestamp AS datadesmontagem, f.moeda, f.supervisao,
                     f.datainiciopagto, f.prazomediopagto,
                     f.royalts::double precision AS royalts,
                     f.descontoregressivo::double precision AS descontoregressivo,
                     f.alterado_por, f.data_altera, f.sigla_custo,
                     f.data_mont_desejada::timestamp AS data_mont_desejada,
                     f.data_mont_definida::timestamp AS data_mont_definida,
                     f.valor_transp_incl_est::double precision AS valor_transp_incl_est,
                     f.valor_verba_externa::double precision AS valor_verba_externa,
                     f.valor_munck, f.valo_plataforma, f.valor_alpinista,
                     f.data_inauguracao::timestamp AS data_inauguracao,
                     f.data_chegada_papai_noel::timestamp AS data_chegada_papai_noel,
                     f.cadastrado_por, f.cadastrado_em, f.responsavel, f.issret2x, f.resp_cortesia,
                     f.cancelado::text AS cancelado, f.valor_transporte_incluido, f.complemento_sem_fecha,
                     f.valor_contrato, f.tipo_tema
              FROM comercial.tblfecha f
              LEFT JOIN (
                  SELECT sigla, MAX(grupo) AS grupo
                  FROM comercial.clientes
                  GROUP BY sigla
              ) c ON c.sigla = f.sigla
              ORDER BY f.ano DESC, f.sigla, f.siglafecha, f.codfecha;")).ToList();

        var detalhes = (await db.QueryAsync<TabelaFechaDetalheModel>(
            @"SELECT codfecha, cod_detalhe_fecha, tipo_detalhe, descricao_detalhe_fecha,
                     por_conta, obs_descricao, valor_bruto, tipo_negocio, tipo_remessa,
                     tipo_servico, tipo_manutencao, moeda, desconto, valor_liquido,
                     condicao_pagamento, sigla_custo, inserido_por, inserido_em,
                     tipo_contrato, obs_1, obs_2, desconto_especial, desconto_rede,
                     desconto_cond_pagamento, desconto_comprometimento, anosdecontrato
              FROM comercial.tbl_fecha_detalhes
              ORDER BY codfecha, cod_detalhe_fecha;")).ToList();

        var valores = (await db.QueryAsync<TabelaFechaValorModel>(
            @"SELECT bloco, valor, cod_detalhe_fecha, cod_linha_valor_fecha
              FROM comercial.tbl_detalhes_valor_fecha
              ORDER BY cod_detalhe_fecha, cod_linha_valor_fecha;")).ToList();

        var valoresPorDetalhe = valores
            .Where(x => x.cod_detalhe_fecha.HasValue)
            .GroupBy(x => x.cod_detalhe_fecha!.Value)
            .ToDictionary(x => x.Key, x => new ObservableCollection<TabelaFechaValorModel>(x));

        foreach (var detalhe in detalhes)
        {
            detalhe.Opcoes = Opcoes;
            if (detalhe.cod_detalhe_fecha.HasValue &&
                valoresPorDetalhe.TryGetValue(detalhe.cod_detalhe_fecha.Value, out var valoresDoDetalhe))
            {
                detalhe.Valores = valoresDoDetalhe;
            }
        }

        var detalhesPorFecha = detalhes
            .Where(x => x.codfecha.HasValue)
            .GroupBy(x => x.codfecha!.Value)
            .ToDictionary(x => x.Key, x => new ObservableCollection<TabelaFechaDetalheModel>(x));

        foreach (var fecha in fechas)
        {
            fecha.Opcoes = Opcoes;
            if (fecha.codfecha.HasValue &&
                detalhesPorFecha.TryGetValue(fecha.codfecha.Value, out var detalhesDaFecha))
            {
                fecha.Detalhes = detalhesDaFecha;
            }
        }

        foreach (var valor in valores)
            valor.Opcoes = Opcoes;

        AnosFiltro = new ObservableCollection<AnoFiltroItem>(
            new[] { new AnoFiltroItem(null, "Todos") }
                .Concat(fechas.Select(x => x.ano ?? AnoBancoDados)
                    .Concat(new[] { AnoBancoDados })
                    .Distinct()
                    .OrderByDescending(x => x)
                    .Select(x => new AnoFiltroItem(x, x.ToString()))));
        AnoFiltroSelecionado = AnosFiltro.FirstOrDefault(x => x.ano == AnoBancoDados) ?? AnosFiltro.FirstOrDefault();
        Fechas = new ObservableCollection<TabelaFechaModel>(fechas);
    }

    public async Task SalvarFechaAsync(TabelaFechaModel fecha)
    {
        using var db = DbConnectionFactory.Create();
        fecha.alterado_por = baseSettings.Username;
        fecha.data_altera = DateTime.UtcNow;

        if (fecha.codfecha is null)
        {
            fecha.cadastrado_por = baseSettings.Username;
            fecha.cadastrado_em = DateTime.UtcNow;
            fecha.codfecha = await db.ExecuteScalarAsync<int>(SqlInsertFecha, CriarParametrosFecha(fecha));
            return;
        }

        await db.ExecuteAsync(SqlUpdateFecha, CriarParametrosFecha(fecha));
    }

    public async Task SalvarDetalheAsync(TabelaFechaDetalheModel detalhe)
    {
        if (detalhe.codfecha is null)
            throw new InvalidOperationException("Salve a Tabela Fecha antes de inserir detalhes.");

        using var db = DbConnectionFactory.Create();
        if (detalhe.cod_detalhe_fecha is null)
        {
            detalhe.inserido_por = baseSettings.Username;
            detalhe.inserido_em = DateTime.UtcNow;
            detalhe.cod_detalhe_fecha = await db.ExecuteScalarAsync<int>(SqlInsertDetalhe, detalhe);
            return;
        }

        await db.ExecuteAsync(SqlUpdateDetalhe, detalhe);
    }

    public async Task SalvarValorAsync(TabelaFechaValorModel valor)
    {
        if (valor.cod_detalhe_fecha is null)
            throw new InvalidOperationException("Salve o detalhe antes de inserir valores.");

        using var db = DbConnectionFactory.Create();
        if (valor.cod_linha_valor_fecha is null)
        {
            valor.cod_linha_valor_fecha = await db.ExecuteScalarAsync<int>(SqlInsertValor, valor);
            return;
        }

        await db.ExecuteAsync(SqlUpdateValor, valor);
    }

    private DynamicParameters CriarParametrosFecha(TabelaFechaModel fecha)
    {
        var p = new DynamicParameters(fecha);
        p.Add("datainiciopagto", ParaUtc(fecha.datainiciopagto));
        p.Add("cadastrado_em", ParaUtc(fecha.cadastrado_em));
        p.Add("data_altera", ParaUtc(fecha.data_altera));
        return p;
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

    private int ObterAnoBancoDados()
    {
        return int.TryParse(baseSettings.Database, out var ano)
            ? ano
            : DateTime.Today.Year;
    }

    public sealed class AnoFiltroItem(int? ano, string descricao)
    {
        public int? ano { get; } = ano;
        public string descricao { get; } = descricao;
    }

    private const string CamposFecha = """
        sigla, siglafecha, ano, tipo_fecha, tipo_negociacao, tipo_remessa, tipo_de_servico,
        valorliquido, prazo_entrega, transporte, periodomanut, obs, datafecha, classif,
        diretorfecha, tiponegocio, valor_bruto, descontoespecial, descontocomprometimento,
        anosdecontrato, descontorede, descontocondpagto, formapagto, robo, trem, showanimado,
        operadorrobo, pistagelo, arborismo, led_opcional, tipooutrosequip, respoutrosequiptos,
        valortransporte, coordenacao, equipetecnica, equipeapoio, passagem, hospedagem, estadias,
        alimentacao, traslados, manutpreventiva, manutcorretiva, limpeza, munck, plataforma,
        alpinista, apoiooutros, respoutrosapoio, tema, siglacontrato, datamontagem, datadesmontagem,
        moeda, supervisao, datainiciopagto, prazomediopagto, royalts, descontoregressivo,
        alterado_por, data_altera, sigla_custo, data_mont_desejada, data_mont_definida,
        valor_transp_incl_est, valor_verba_externa, valor_munck, valo_plataforma, valor_alpinista,
        data_inauguracao, data_chegada_papai_noel, cadastrado_por, cadastrado_em, responsavel,
        issret2x, resp_cortesia, cancelado, complemento_sem_fecha, valor_contrato,
        valor_transporte_incluido, tipo_tema
        """;

    private const string ValoresFecha = """
        @sigla, @siglafecha, @ano, @tipo_fecha, @tipo_negociacao, @tipo_remessa, @tipo_de_servico,
        @valorliquido, @prazo_entrega, @transporte, @periodomanut, @obs, @datafecha, @classif,
        @diretorfecha, @tiponegocio, @valor_bruto, @descontoespecial, @descontocomprometimento,
        @anosdecontrato, @descontorede, @descontocondpagto, @formapagto, @robo, @trem, @showanimado,
        @operadorrobo, @pistagelo, @arborismo, @led_opcional, @tipooutrosequip, @respoutrosequiptos,
        @valortransporte, @coordenacao, @equipetecnica, @equipeapoio, @passagem, @hospedagem, @estadias,
        @alimentacao, @traslados, @manutpreventiva, @manutcorretiva, @limpeza, @munck, @plataforma,
        @alpinista, @apoiooutros, @respoutrosapoio, @tema, @siglacontrato, @datamontagem, @datadesmontagem,
        @moeda, @supervisao, @datainiciopagto, @prazomediopagto, @royalts, @descontoregressivo,
        @alterado_por, @data_altera, @sigla_custo, @data_mont_desejada, @data_mont_definida,
        @valor_transp_incl_est, @valor_verba_externa, @valor_munck, @valo_plataforma, @valor_alpinista,
        @data_inauguracao, @data_chegada_papai_noel, @cadastrado_por, @cadastrado_em, @responsavel,
        @issret2x, @resp_cortesia, @cancelado, @complemento_sem_fecha, @valor_contrato,
        @valor_transporte_incluido, @tipo_tema
        """;

    private const string SetFecha = """
        sigla = @sigla, siglafecha = @siglafecha, ano = @ano, tipo_fecha = @tipo_fecha,
        tipo_negociacao = @tipo_negociacao, tipo_remessa = @tipo_remessa,
        tipo_de_servico = @tipo_de_servico, valorliquido = @valorliquido,
        prazo_entrega = @prazo_entrega, transporte = @transporte, periodomanut = @periodomanut,
        obs = @obs, datafecha = @datafecha, classif = @classif, diretorfecha = @diretorfecha,
        tiponegocio = @tiponegocio, valor_bruto = @valor_bruto, descontoespecial = @descontoespecial,
        descontocomprometimento = @descontocomprometimento, anosdecontrato = @anosdecontrato,
        descontorede = @descontorede, descontocondpagto = @descontocondpagto, formapagto = @formapagto,
        robo = @robo, trem = @trem, showanimado = @showanimado, operadorrobo = @operadorrobo,
        pistagelo = @pistagelo, arborismo = @arborismo, led_opcional = @led_opcional,
        tipooutrosequip = @tipooutrosequip, respoutrosequiptos = @respoutrosequiptos,
        valortransporte = @valortransporte, coordenacao = @coordenacao, equipetecnica = @equipetecnica,
        equipeapoio = @equipeapoio, passagem = @passagem, hospedagem = @hospedagem, estadias = @estadias,
        alimentacao = @alimentacao, traslados = @traslados, manutpreventiva = @manutpreventiva,
        manutcorretiva = @manutcorretiva, limpeza = @limpeza, munck = @munck, plataforma = @plataforma,
        alpinista = @alpinista, apoiooutros = @apoiooutros, respoutrosapoio = @respoutrosapoio,
        tema = @tema, siglacontrato = @siglacontrato, datamontagem = @datamontagem,
        datadesmontagem = @datadesmontagem, moeda = @moeda, supervisao = @supervisao,
        datainiciopagto = @datainiciopagto, prazomediopagto = @prazomediopagto, royalts = @royalts,
        descontoregressivo = @descontoregressivo, alterado_por = @alterado_por,
        data_altera = @data_altera, sigla_custo = @sigla_custo,
        data_mont_desejada = @data_mont_desejada, data_mont_definida = @data_mont_definida,
        valor_transp_incl_est = @valor_transp_incl_est, valor_verba_externa = @valor_verba_externa,
        valor_munck = @valor_munck, valo_plataforma = @valo_plataforma, valor_alpinista = @valor_alpinista,
        data_inauguracao = @data_inauguracao, data_chegada_papai_noel = @data_chegada_papai_noel,
        responsavel = @responsavel, issret2x = @issret2x, resp_cortesia = @resp_cortesia,
        cancelado = @cancelado, complemento_sem_fecha = @complemento_sem_fecha,
        valor_contrato = @valor_contrato, valor_transporte_incluido = @valor_transporte_incluido,
        tipo_tema = @tipo_tema
        """;

    private static readonly string SqlInsertFecha =
        $"""
         INSERT INTO comercial.tblfecha ({CamposFecha})
         VALUES ({ValoresFecha})
         RETURNING codfecha;
         """;

    private static readonly string SqlUpdateFecha =
        $"""
         UPDATE comercial.tblfecha
         SET {SetFecha}
         WHERE codfecha = @codfecha;
         """;

    private const string SqlInsertDetalhe = """
        INSERT INTO comercial.tbl_fecha_detalhes
            (codfecha, tipo_detalhe, descricao_detalhe_fecha, por_conta, obs_descricao,
             valor_bruto, tipo_negocio, tipo_remessa, tipo_servico, tipo_manutencao, moeda,
             desconto, valor_liquido, condicao_pagamento, sigla_custo, inserido_por, inserido_em,
             tipo_contrato, obs_1, obs_2, desconto_especial, desconto_rede,
             desconto_cond_pagamento, desconto_comprometimento, anosdecontrato)
        VALUES
            (@codfecha, @tipo_detalhe, @descricao_detalhe_fecha, @por_conta, @obs_descricao,
             @valor_bruto, @tipo_negocio, @tipo_remessa, @tipo_servico, @tipo_manutencao, @moeda,
             @desconto, @valor_liquido, @condicao_pagamento, @sigla_custo, @inserido_por, @inserido_em,
             @tipo_contrato, @obs_1, @obs_2, @desconto_especial, @desconto_rede,
             @desconto_cond_pagamento, @desconto_comprometimento, @anosdecontrato)
        RETURNING cod_detalhe_fecha;
        """;

    private const string SqlUpdateDetalhe = """
        UPDATE comercial.tbl_fecha_detalhes
        SET tipo_detalhe = @tipo_detalhe,
            descricao_detalhe_fecha = @descricao_detalhe_fecha,
            por_conta = @por_conta,
            obs_descricao = @obs_descricao,
            valor_bruto = @valor_bruto,
            tipo_negocio = @tipo_negocio,
            tipo_remessa = @tipo_remessa,
            tipo_servico = @tipo_servico,
            tipo_manutencao = @tipo_manutencao,
            moeda = @moeda,
            desconto = @desconto,
            valor_liquido = @valor_liquido,
            condicao_pagamento = @condicao_pagamento,
            sigla_custo = @sigla_custo,
            tipo_contrato = @tipo_contrato,
            obs_1 = @obs_1,
            obs_2 = @obs_2,
            desconto_especial = @desconto_especial,
            desconto_rede = @desconto_rede,
            desconto_cond_pagamento = @desconto_cond_pagamento,
            desconto_comprometimento = @desconto_comprometimento,
            anosdecontrato = @anosdecontrato
        WHERE cod_detalhe_fecha = @cod_detalhe_fecha;
        """;

    private const string SqlInsertValor = """
        INSERT INTO comercial.tbl_detalhes_valor_fecha
            (bloco, valor, cod_detalhe_fecha)
        VALUES
            (@bloco, @valor, @cod_detalhe_fecha)
        RETURNING cod_linha_valor_fecha;
        """;

    private const string SqlUpdateValor = """
        UPDATE comercial.tbl_detalhes_valor_fecha
        SET bloco = @bloco,
            valor = @valor,
            cod_detalhe_fecha = @cod_detalhe_fecha
        WHERE cod_linha_valor_fecha = @cod_linha_valor_fecha;
        """;
}
