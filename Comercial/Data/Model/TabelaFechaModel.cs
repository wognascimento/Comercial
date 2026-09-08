using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Comercial.Data.Model;

public class TabelaFechaModel : ObservableObject
{
    public TabelaFechaOpcoes Opcoes { get; set; } = new();
    private string? _sigla;
    public string? sigla
    {
        get => _sigla;
        set
        {
            if (SetProperty(ref _sigla, value))
                grupo = Opcoes.Clientes.FirstOrDefault(x => x.sigla == value)?.grupo;
        }
    }
    private string? _grupo;
    public string? grupo { get => _grupo; set => SetProperty(ref _grupo, value); }
    public string? siglafecha { get; set; }
    public int? ano { get; set; }
    public int? codfecha { get; set; }
    public string? tipo_fecha { get; set; }
    public string? tipo_negociacao { get; set; }
    public string? tipo_remessa { get; set; }
    public string? tipo_de_servico { get; set; }
    public double? valorliquido { get; set; }
    public string? prazo_entrega { get; set; }
    public string? transporte { get; set; }
    public string? periodomanut { get; set; }
    public string? obs { get; set; }
    public DateTime? datafecha { get; set; }
    public int? classif { get; set; }
    public string? diretorfecha { get; set; }
    public string? tiponegocio { get; set; }
    public double? valor_bruto { get; set; }
    public double? descontoespecial { get; set; }
    public double? descontocomprometimento { get; set; }
    public string? anosdecontrato { get; set; }
    public double? descontorede { get; set; }
    public double? descontocondpagto { get; set; }
    public string? formapagto { get; set; }
    public string? robo { get; set; }
    public string? trem { get; set; }
    public string? showanimado { get; set; }
    public string? operadorrobo { get; set; }
    public string? pistagelo { get; set; }
    public string? arborismo { get; set; }
    public string? led_opcional { get; set; }
    public string? tipooutrosequip { get; set; }
    public string? respoutrosequiptos { get; set; }
    public double? valortransporte { get; set; }
    public string? coordenacao { get; set; }
    public string? equipetecnica { get; set; }
    public string? equipeapoio { get; set; }
    public string? passagem { get; set; }
    public string? hospedagem { get; set; }
    public string? estadias { get; set; }
    public string? alimentacao { get; set; }
    public string? traslados { get; set; }
    public string? manutpreventiva { get; set; }
    public string? manutcorretiva { get; set; }
    public string? limpeza { get; set; }
    public string? munck { get; set; }
    public string? plataforma { get; set; }
    public string? alpinista { get; set; }
    public string? apoiooutros { get; set; }
    public string? respoutrosapoio { get; set; }
    public string? tema { get; set; }
    public string? siglacontrato { get; set; }
    public DateTime? datamontagem { get; set; }
    public DateTime? datadesmontagem { get; set; }
    public string? moeda { get; set; }
    public string? supervisao { get; set; }
    public DateTime? datainiciopagto { get; set; }
    public string? prazomediopagto { get; set; }
    public double? royalts { get; set; }
    public double? descontoregressivo { get; set; }
    public string? alterado_por { get; set; }
    public DateTime? data_altera { get; set; }
    public string? sigla_custo { get; set; }
    public DateTime? data_mont_desejada { get; set; }
    public DateTime? data_mont_definida { get; set; }
    public double? valor_transp_incl_est { get; set; }
    public double? valor_verba_externa { get; set; }
    public double? valor_munck { get; set; }
    public double? valo_plataforma { get; set; }
    public double? valor_alpinista { get; set; }
    public DateTime? data_inauguracao { get; set; }
    public DateTime? data_chegada_papai_noel { get; set; }
    public string? cadastrado_por { get; set; }
    public DateTime? cadastrado_em { get; set; }
    public string? responsavel { get; set; }
    public double? issret2x { get; set; }
    public string? resp_cortesia { get; set; }
    public string? cancelado { get; set; }
    public double? valor_transporte_incluido { get; set; }
    public double? complemento_sem_fecha { get; set; }
    public double? valor_contrato { get; set; }
    public string? tipo_tema { get; set; }

    public ObservableCollection<TabelaFechaDetalheModel> Detalhes { get; set; } = [];
}

public class TabelaFechaDetalheModel : ObservableObject
{
    public TabelaFechaOpcoes Opcoes { get; set; } = new();
    public IEnumerable<string?> DescricoesDisponiveis => Opcoes.Detalhes.Where(x => x.tipo == tipo_detalhe).Select(x => x.detalhe).Distinct().OrderBy(x => x);
    public int? codfecha { get; set; }
    public int? cod_detalhe_fecha { get; set; }
    private string? _tipoDetalhe;
    public string? tipo_detalhe
    {
        get => _tipoDetalhe;
        set
        {
            if (SetProperty(ref _tipoDetalhe, value))
            {
                OnPropertyChanged(nameof(DescricoesDisponiveis));
                if (Opcoes.Detalhes.Count > 0 && !DescricoesDisponiveis.Contains(descricao_detalhe_fecha))
                    descricao_detalhe_fecha = null;
            }
        }
    }
    private string? _descricao;
    public string? descricao_detalhe_fecha { get => _descricao; set => SetProperty(ref _descricao, value); }
    public string? por_conta { get; set; }
    public string? obs_descricao { get; set; }
    public double? valor_bruto { get; set; }
    public string? tipo_negocio { get; set; }
    public string? tipo_remessa { get; set; }
    public string? tipo_servico { get; set; }
    public string? tipo_manutencao { get; set; }
    public string? moeda { get; set; }
    public double? desconto { get; set; }
    public double? valor_liquido { get; set; }
    public string? condicao_pagamento { get; set; }
    public string? sigla_custo { get; set; }
    public string? inserido_por { get; set; }
    public DateTime? inserido_em { get; set; }
    public string? tipo_contrato { get; set; }
    public string? obs_1 { get; set; }
    public string? obs_2 { get; set; }
    public double? desconto_especial { get; set; }
    public double? desconto_rede { get; set; }
    public double? desconto_cond_pagamento { get; set; }
    public double? desconto_comprometimento { get; set; }
    public string? anosdecontrato { get; set; }

    public ObservableCollection<TabelaFechaValorModel> Valores { get; set; } = [];
}

public class TabelaFechaValorModel
{
    public TabelaFechaOpcoes Opcoes { get; set; } = new();
    public string? bloco { get; set; }
    public double? valor { get; set; }
    public int? cod_detalhe_fecha { get; set; }
    public int? cod_linha_valor_fecha { get; set; }
}

public class TabelaFechaOpcoes
{
    public List<TabelaFechaClienteOpcao> Clientes { get; set; } = [];
    public List<string> TiposFecha { get; set; } = [];
    public List<string> Temas { get; set; } = [];
    public List<TabelaFechaDetalheOpcao> Detalhes { get; set; } = [];
    public IEnumerable<string?> TiposDetalhe => Detalhes.Select(x => x.tipo).Distinct().OrderBy(x => x);
    public List<string> Blocos { get; set; } = [];
    public string[] TiposNegocio { get; } = ["N20 AA A >400K", "N20 B C  200A400K", "N20 D E F M <200k", "N20 EXTERNO >25k", "N20 EMPRESA>50MIL", "N20 EMPRESA<50MIL"];
}

public class TabelaFechaClienteOpcao
{
    public string? sigla { get; set; }
    public string? grupo { get; set; }
}

public class TabelaFechaDetalheOpcao
{
    public string? tipo { get; set; }
    public string? detalhe { get; set; }
}
