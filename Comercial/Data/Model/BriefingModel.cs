namespace Comercial.Data.Model;

public sealed class BriefingModel
{
    public string versao { get; set; } = "";
    public int codbriefing { get; set; }
    public string? sigla { get; set; }
    public short? ano { get; set; }
    public string? tipo_evento { get; set; }
    public string? nome { get; set; }
    public string? grupo { get; set; }
    public string? praca { get; set; }
    public DateTime? data_cadastro { get; set; }
    public DateTime? data_visita { get; set; }
    public DateTime? data_inicio_brief { get; set; }
    public DateTime? data_conclusao_brief { get; set; }
    public string? cancelado { get; set; }
    public string? motivocancela { get; set; }
    public string? cadastrado_por { get; set; }
    public string? responsavelprojeto { get; set; }
    public string? resp_atendimento { get; set; }
    public string? diretorcliente { get; set; }
    public string? resp_funcube { get; set; }
    public float? verbaminint { get; set; }
    public float? verbamaxint { get; set; }
    public string? verbaintdefinidapor { get; set; }
    public float? verbaminext { get; set; }
    public float? verbamaxext { get; set; }
    public string? verbaextdefinidapor { get; set; }
    public float? verbaunica { get; set; }
    public string? verbaunicadefinidapor { get; set; }
    public string? verba_nao_definida { get; set; }
    public string? moeda { get; set; }
    public string? informacoesproposta { get; set; }
    public DateTime? data_cliente { get; set; }
    public string? forma_apresenta { get; set; }
    public string? local_apresenta { get; set; }
    public string? motivo_apresentacao { get; set; }
    public string? forma_ilustra { get; set; }
    public string? decisao { get; set; }
    public DateTime? datadecisao { get; set; }
    public DateTime? intencao_data_inaugura { get; set; }
    public DateTime? intencao_data_desmonta { get; set; }
    public string? transporte_por_conta { get; set; }
    public string? obs_gerais_briefing { get; set; }
    public string? obs_resp_cliente { get; set; }
    public string? apoio { get; set; }
    public string? plantaatualizada { get; set; }
    public string? fotoatualizada { get; set; }
    public string? pedir_modelo { get; set; }
    public string? cadastrosistema { get; set; }
    public string? alteradopor { get; set; }
    public DateTime? dataaltera { get; set; }
    public BriefingModel Clone() => (BriefingModel)MemberwiseClone();
}

public sealed class BriefingCliente
{
    public string sigla { get; set; } = "";
    public string? nome { get; set; }
    public string Descricao => $"{sigla} - {nome}";
}

public sealed class BriefingResumo
{
    public int codbriefing { get; set; }
    public string? tipo_evento { get; set; }
    public short? ano { get; set; }
    public string Descricao => $"{codbriefing} - {tipo_evento} - {ano}";
}

public sealed record BriefingCampo(string Grupo, string Nome, string Rotulo, bool SomenteLeitura = false, string? Opcoes = null)
{
    public static readonly BriefingCampo[] Todos =
    [
        new("Identificação", "codbriefing", "Cód. briefing", true),
        new("Identificação", "sigla", "Sigla", true),
        new("Identificação", "ano", "Ano", true),
        new("Identificação", "tipo_evento", "Tipo de evento", true),
        new("Identificação", "nome", "Cliente", true),
        new("Identificação", "grupo", "Rede", true),
        new("Identificação", "praca", "Praça", true),
        new("Atendimento", "data_cadastro", "Data de cadastro", true),
        new("Atendimento", "data_visita", "Data de atendimento", true),
        new("Atendimento", "data_inicio_brief", "Início do briefing", false),
        new("Atendimento", "data_conclusao_brief", "Conclusão do briefing", false),
        new("Atendimento", "cancelado", "Cancelado", false, "flag"),
        new("Atendimento", "motivocancela", "Motivo do cancelamento", false),
        new("Atendimento", "cadastrado_por", "Responsável pelo briefing", false),
        new("Atendimento", "responsavelprojeto", "Responsável pelo projeto", false),
        new("Atendimento", "resp_atendimento", "Responsável pelo atendimento", true),
        new("Atendimento", "diretorcliente", "Responsável pelo cliente", true),
        new("Atendimento", "resp_funcube", "Responsável FUNCUBE", false),
        new("Verbas", "verbaminint", "Mínima interna", false),
        new("Verbas", "verbamaxint", "Máxima interna", false),
        new("Verbas", "verbaintdefinidapor", "Interna definida por", false, "CLIENTE;ESTIMADA CLIENTE;CIPOLATTI;ESTIMADA CIPOLATTI"),
        new("Verbas", "verbaminext", "Mínima externa", false),
        new("Verbas", "verbamaxext", "Máxima externa", false),
        new("Verbas", "verbaextdefinidapor", "Externa definida por", false, "CLIENTE;ESTIMADA CLIENTE;CIPOLATTI;ESTIMADA CIPOLATTI"),
        new("Verbas", "verbaunica", "Verba única", false),
        new("Verbas", "verbaunicadefinidapor", "Única definida por", false, "CLIENTE;ESTIMADA CLIENTE;CIPOLATTI;ESTIMADA CIPOLATTI"),
        new("Verbas", "verba_nao_definida", "Verba não definida", false, "flag"),
        new("Verbas", "moeda", "Moeda", false, "REAL;DOLLAR AMERICANO;PESO ARGENTINO;PESO CHILENO;PESO URUGUAIO;EURO"),
        new("Verbas", "informacoesproposta", "Informações da proposta", false, "Exclusivamente na Verba;Indepentente da Verba;Até a Verba + Complemento;Integral Decupada"),
        new("Apresentação", "data_cliente", "Data solicitada", false),
        new("Apresentação", "forma_apresenta", "Forma", false, "ENVIO;PESSOALMENTE;A DEFINIR"),
        new("Apresentação", "local_apresenta", "Local", false, "CLIENTE;CIPOLATTI"),
        new("Apresentação", "motivo_apresentacao", "Motivo", false),
        new("Apresentação", "forma_ilustra", "Forma da ilustração", false, "people"),
        new("Apresentação", "decisao", "Poder de decisão", false),
        new("Apresentação", "datadecisao", "Data da decisão", false),
        new("Logística", "intencao_data_inaugura", "Intenção de inauguração", false),
        new("Logística", "intencao_data_desmonta", "Intenção de desmontagem", false),
        new("Logística", "transporte_por_conta", "Transporte por conta", false, "CLIENTE;CIPOLATTI"),
        new("Observações", "obs_gerais_briefing", "Observações gerais do briefing", false, "multiline"),
        new("Observações", "obs_resp_cliente", "Observações do responsável cliente", false, "multiline"),
        new("Observações", "apoio", "Apoio", false, "multiline"),
        new("Solicitações", "plantaatualizada", "Pedir planta atualizada", true, "flag"),
        new("Solicitações", "fotoatualizada", "Pedir foto atualizada", true, "flag"),
        new("Solicitações", "pedir_modelo", "Pedir modelo", true, "flag"),
        new("Auditoria", "cadastrosistema", "Cadastrado no sistema por", true),
        new("Auditoria", "alteradopor", "Alterado por", true),
        new("Auditoria", "dataaltera", "Alterado em", true),
    ];
}

