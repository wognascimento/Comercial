namespace Comercial.Data.Model;

public class PrazoProjetoModel
{
    public string? tipo_evento { get; set; }
    public string? grupo { get; set; }
    public string? nome { get; set; }
    public string? pre_brief { get; set; }
    public DateTime? data_visita { get; set; }
    public string? sigla { get; set; }
    public string? cadastrado_por { get; set; }
    public DateTime? data_conclusao_brief { get; set; }
    public DateTime? data_cliente { get; set; }
    public DateTime? meta_saida { get; set; }
    public string? resp_cliente { get; set; }
    public int? codbriefing { get; set; }
    public string? cancelado_briefing { get; set; }
    public DateTime? prazo_entrega_proposta { get; set; }
    public string? tema_escolhido { get; set; }
    public string? resp_tema { get; set; }
    public string? resp_rev_proj { get; set; }
    public DateTime? data_apresentacao { get; set; }
    public string? cancelado_proposta { get; set; }
    public DateTime? data_pronto { get; set; }
    public DateTime? data_entrega { get; set; }
    public DateTime? data_conclusao { get; set; }
    public DateTime? data_conclusao_tema { get; set; }
    public DateTime? data_envio_ajuste { get; set; }
    public string? obs_envio_ajuste { get; set; }
    public DateTime? data_revisao_gap { get; set; }
    public string? resp_gap { get; set; }
    public string? resp_prop_com { get; set; }
    public DateTime? intencao_data_inaugura { get; set; }
    public string? resp_atendimento { get; set; }
    public string? resp_apresentacao { get; set; }
    public DateTime? data_inicio_brief { get; set; }
    public string? resp_funcube { get; set; }

    public bool PrazoEntregaPropostaAtrasado =>
        data_conclusao_tema == null &&
        prazo_entrega_proposta.HasValue &&
        prazo_entrega_proposta.Value.Date < DateTime.Today;
}
