using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace Comercial.Data.Model;

public class AprovadoHistoricoModel : ObservableObject
{
    private string? rowId;
    private string? siglaValor;
    private string? siglaServicoValor;
    private int? anoValor;
    private string? tipoMontagemValor;
    private string? servicoValor;
    private string? temaValor;
    private string? empresaValor;
    private DateTime? dataAprovValor;
    private string? produtosValor;
    private string? diretorProjetoValor;
    private int? nivelValor;
    private bool? vipValor;
    private string? siglaFechaValor;
    private string? temaENValor;
    private string? alteradoPorValor;
    private DateTime? dataAlteraValor;
    private ObservableCollection<string> siglasFechaDisponiveisValor = [];

    public string? row_id
    {
        get => rowId;
        set => SetProperty(ref rowId, value);
    }

    public string? sigla
    {
        get => siglaValor;
        set => SetProperty(ref siglaValor, value);
    }

    public string? sigla_servico
    {
        get => siglaServicoValor;
        set => SetProperty(ref siglaServicoValor, value);
    }

    public int? ano
    {
        get => anoValor;
        set => SetProperty(ref anoValor, value);
    }

    public string? tipo_montagem
    {
        get => tipoMontagemValor;
        set => SetProperty(ref tipoMontagemValor, value);
    }

    public string? servico
    {
        get => servicoValor;
        set => SetProperty(ref servicoValor, value);
    }

    public string? tema
    {
        get => temaValor;
        set => SetProperty(ref temaValor, value);
    }

    public string? empresa
    {
        get => empresaValor;
        set => SetProperty(ref empresaValor, value);
    }

    public DateTime? data_aprov
    {
        get => dataAprovValor;
        set => SetProperty(ref dataAprovValor, value);
    }

    public string? produtos
    {
        get => produtosValor;
        set => SetProperty(ref produtosValor, value);
    }

    public string? diretor_projeto
    {
        get => diretorProjetoValor;
        set => SetProperty(ref diretorProjetoValor, value);
    }

    public int? nivel
    {
        get => nivelValor;
        set => SetProperty(ref nivelValor, value);
    }

    public bool? vip
    {
        get => vipValor;
        set => SetProperty(ref vipValor, value);
    }

    public string? sigla_fecha
    {
        get => siglaFechaValor;
        set => SetProperty(ref siglaFechaValor, value);
    }

    public string? tema_e_n
    {
        get => temaENValor;
        set => SetProperty(ref temaENValor, value);
    }

    public string? alterado_por
    {
        get => alteradoPorValor;
        set => SetProperty(ref alteradoPorValor, value);
    }

    public DateTime? data_altera
    {
        get => dataAlteraValor;
        set => SetProperty(ref dataAlteraValor, value);
    }

    public ObservableCollection<string> siglas_fecha_disponiveis
    {
        get => siglasFechaDisponiveisValor;
        set => SetProperty(ref siglasFechaDisponiveisValor, value);
    }
}
