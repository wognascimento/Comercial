using Comercial.Data;
using Comercial.Data.Model;
using Comercial.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using Dapper;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace Comercial.Views.Consulta;

public partial class Prazos : UserControl
{
    static Prazos()
    {
        SqlMapper.AddTypeHandler(new DateOnlyToDateTimeHandler());
    }

    public Prazos()
    {
        InitializeComponent();
        DataContext = new PrazosViewModel();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;

        if (DataContext is not PrazosViewModel vm)
            return;

        try
        {
            prazosGrid.IsBusy = true;
            await vm.CarregarAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível carregar os prazos.\n\n{ex.Message}",
                "Prazos",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            prazosGrid.IsBusy = false;
        }
    }
}

public partial class PrazosViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<PrazoProjetoModel> prazos = [];

    public async Task CarregarAsync()
    {
        using var db = DbConnectionFactory.Create();
        var data = await db.QueryAsync<PrazoProjetoModel>(
            @"SELECT tipo_evento, grupo, nome, pre_brief, data_visita::timestamp AS data_visita,
                     sigla, cadastrado_por, data_conclusao_brief::timestamp AS data_conclusao_brief,
                     data_cliente::timestamp AS data_cliente, meta_saida::timestamp AS meta_saida,
                     resp_cliente, codbriefing, cancelado_briefing,
                     prazo_entrega_proposta::timestamp AS prazo_entrega_proposta,
                     tema_escolhido, resp_tema, resp_rev_proj,
                     data_apresentacao::timestamp AS data_apresentacao, cancelado_proposta,
                     data_pronto::timestamp AS data_pronto, data_entrega::timestamp AS data_entrega,
                     data_conclusao::timestamp AS data_conclusao_tema,
                     data_conclusao::timestamp AS data_conclusao,
                     data_envio_ajuste::timestamp AS data_envio_ajuste, obs_envio_ajuste,
                     data_revisao_gap::timestamp AS data_revisao_gap, resp_gap, resp_prop_com,
                     intencao_data_inaugura::timestamp AS intencao_data_inaugura,
                     resp_atendimento, resp_apresentacao,
                     data_inicio_brief::timestamp AS data_inicio_brief, resp_funcube
              FROM comercial.qryprazosprojetos;");

        Prazos = new ObservableCollection<PrazoProjetoModel>(data);
    }
}
