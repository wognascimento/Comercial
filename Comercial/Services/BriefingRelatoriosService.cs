using Comercial.Data.Model;
using Comercial.DataBase;
using Dapper;
using Npgsql;
using System.Data;

namespace Comercial.Services;

public enum RelatorioBriefing { Briefing, Historico, Confidencial }
public sealed record SecaoBriefing(string Titulo, DataTable Dados);

public sealed class BriefingRelatoriosService
{
    private readonly string connectionString = DataBaseSettings.Instance.ConnectionString
        ?? throw new InvalidOperationException("Conexão não configurada.");

    public async Task<List<SecaoBriefing>> CarregarAsync(RelatorioBriefing tipo, BriefingModel model)
    {
        var sections = new List<SecaoBriefing>();
        var settings = new NpgsqlConnectionStringBuilder(connectionString);
        if (!int.TryParse(settings.Database, out var ano))
            throw new InvalidOperationException("O nome do banco deve indicar o ano do sistema.");
        async Task Add(string title, string sql, bool anterior = false)
        {
            var config = new NpgsqlConnectionStringBuilder(connectionString);
            if (anterior) config.Database = (ano - 1).ToString();
            await using var db = new NpgsqlConnection(config.ConnectionString);
            await db.OpenAsync();
            await using var transaction = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead);
            await db.ExecuteAsync("SET TRANSACTION READ ONLY", transaction: transaction);
            using var reader = await db.ExecuteReaderAsync(sql, new { model.sigla, codigo = model.codbriefing, ano, anterior = ano - 1 }, transaction);
            var table = new DataTable();
            table.Load(reader);
            sections.Add(new(title, table));
        }
        if (tipo == RelatorioBriefing.Briefing)
        {
            await Add("Atendentes", "SELECT nome_atendente FROM comercial.t_atendentes_briefing WHERE codbriefing=@codigo AND sigla=@sigla ORDER BY nome_atendente");
            await Add("Visitantes", "SELECT visitante,cargo FROM comercial.t_briefing_visitante WHERE codbriefing=@codigo ORDER BY visitante");
            return sections;
        }
        if (tipo == RelatorioBriefing.Historico)
        {
            await Add("Informações dos anos anteriores", """
                SELECT ano AS "Ano", tema AS "Tema", siglaservico AS "Sigla serviço", transporte AS "Transporte",
                    valorfechainterno AS "Valor interno", valorfechaexterno AS "Valor externo", apoio AS "Apoio",
                    respcli AS "Resp. cliente", respproj AS "Resp. projeto", resprev AS "Resp. revisão", respmont AS "Resp. montagem"
                FROM comercial.tblclientesultimosanos WHERE sigla=@sigla AND ano>2006 ORDER BY ano DESC
                """);
            await Add("Relacionamento com o cliente", """
                SELECT min(a.ano) AS "Primeiro ano", max(a.ano) AS "Último ano", c.aniversario AS "Aniversário"
                FROM comercial.aprovados a JOIN comercial.clientes c ON c.sigla=a.sigla
                WHERE c.sigla=@sigla GROUP BY c.aniversario
                """);
            await Add("Entrega e aprovação do ano anterior", """
                SELECT b.ano AS "Ano", min(b.data_entrega) AS "Entrega", min(a.data_aprov) AS "Aprovação",
                    max(b.intencao_data_inaugura) AS "Inauguração",
                    min(a.data_aprov)::date-min(b.data_entrega)::date AS "Prazo (dias)"
                FROM comercial.tblbriefing b JOIN comercial.aprovados a ON a.sigla=b.sigla AND a.ano=b.ano
                WHERE b.sigla=@sigla AND b.ano=@anterior AND b.tipo_evento='NATAL' GROUP BY b.ano
                """, true);
            await Add("Memorial corrigido", """
                SELECT m.item AS "Item", m.localitem AS "Local", m.descricaocomercial AS "Descrição comercial",
                    m.dimensao AS "Dimensão", m.qtd AS "Quantidade", m.local_instalada AS "Local instalado",
                    m.dimensao_instalada AS "Dimensão instalada", m.qtd_instalada AS "Qtd. instalada", m.observacao AS "Observação"
                FROM equipe_externa.tbl_asbuilt_memorial_corrigido m
                JOIN comercial.tbl_fecha_qd_quantitativo q ON q.cod_linha_qdfecha=m.cod_linha_qdfecha
                WHERE q.sigla=@sigla ORDER BY m.item,m.localitem,m.descricaocomercial
                """, true);
            return sections;
        }
        await Add("Temas já pedidos nesta praça", """
            SELECT DISTINCT c.regiao AS "Região", u.origem AS "Origem", c.praca AS "Praça", u.tema AS "Tema",
                c.sigla AS "Sigla", (SELECT max(ano) FROM comercial.aprovados WHERE sigla=c.sigla) AS "Último ano",
                r.agrupamento AS "Agrupamento", t.tema_interno AS "Tema interno"
            FROM comercial.clientes c JOIN comercial.qry_union_propostas u ON u.sigla=c.sigla
            JOIN comercial.t_reg_atend r ON r.reg_atend=c.reg_atend
            JOIN comercial.temas t ON t.temas=u.tema
            JOIN comercial.clientes selecionado ON selecionado.praca=c.praca
            WHERE selecionado.sigla=@sigla AND u.tema NOT IN ('DECORAÇÃO EXTERNA','SUGESTÃO CIPOLATTI')
            ORDER BY "Tema","Sigla"
            """);
        await Add("Histórico completo realizado por cliente", """
            SELECT a.ano AS "Ano", a.tema AS "Tema", c.praca AS "Praça", c.regiao AS "Região", a.servico AS "Serviço"
            FROM comercial.aprovados a JOIN comercial.clientes c ON c.sigla=a.sigla
            WHERE a.sigla=@sigla AND a.ano>2006 ORDER BY a.ano DESC,a.tema
            """);
        await Add("Ajuste por cor", """
            SELECT DISTINCT cor AS "Cor", ajuste AS "Ajuste", ano AS "Ano"
            FROM comercial.ajuste_custo_cores x WHERE sigla=@sigla AND ano=@ano
            AND EXISTS(SELECT 1 FROM comercial.aprovados a WHERE a.sigla=x.sigla AND a.ano=x.ano)
            AND EXISTS(SELECT 1 FROM comercial.contatos c WHERE c.sigla=x.sigla) ORDER BY cor,ajuste
            """);
        await Add("Propostas já apresentadas", """
            SELECT tema AS "Tema", ano AS "Ano" FROM comercial.tbltodaspropostas
            WHERE sigla=@sigla AND tema NOT IN ('COMPLEMENTO PARA TODOS OS TEMAS','DECORAÇÃO EXTERNA','SUGESTÃO CIPOLATTI')
            ORDER BY ano DESC,tema
            """);
        await Add("Histórico da praça / região de atendimento", """
            SELECT DISTINCT a.tema AS "Tema", a.ano AS "Ano", c.regiao AS "Região", c.sigla AS "Sigla",
                c.reg_atend AS "Região atendimento", r.agrupamento AS "Agrupamento", c.praca AS "Praça",
                t.idealizador AS "Conceito predominante", t.tema_interno AS "Tema interno"
            FROM comercial.aprovados a JOIN comercial.clientes c ON c.sigla=a.sigla
            JOIN comercial.t_reg_atend r ON r.reg_atend=c.reg_atend JOIN comercial.temas t ON t.temas=a.tema
            JOIN comercial.clientes selecionado ON selecionado.sigla=@sigla
            LEFT JOIN comercial.t_reg_atend sr ON sr.reg_atend=selecionado.reg_atend
            WHERE a.ano>=2020 AND c.tipo='SHOPPING' AND a.tema<>'DECORAÇÃO EXTERNA'
              AND a.tema NOT ILIKE '%FACHADA%' AND a.tema NOT ILIKE '%COMPLEMENTO%'
              AND CASE WHEN selecionado.est='SP' THEN r.agrupamento=sr.agrupamento
                  ELSE c.praca=selecionado.praca AND a.tema<>'SUGESTÃO CIPOLATTI' END
            ORDER BY "Ano" DESC,"Tema","Sigla"
            """);
        await Add("Produtos conflitantes", """
            WITH itens AS (
                SELECT b.sigla,c.reg_atend,c.praca,d.familia,d.descricaocomercial,m.dimensao,
                    i.restritivo,i.qtd,m.coddimensao,i.obs
                FROM comercial.tbl_interativos_brief i JOIN comercial.tblbriefing b ON b.codbriefing=i.cod_brief
                JOIN comercial.clientes c ON c.sigla=b.sigla
                JOIN comercial.proposta_dimensaodescricaocomercial m ON m.coddimensao=i.cod_dimensao
                JOIN comercial.proposta_descricaocomercial d ON d.coddesccoml=m.coddesccoml
            ), totais AS (SELECT coddimensao,sum(qtd) AS total FROM itens GROUP BY coddimensao)
            SELECT i.sigla AS "Sigla",i.reg_atend AS "Região atendimento",i.familia AS "Família",
                i.descricaocomercial AS "Descrição comercial",i.dimensao AS "Dimensão",i.restritivo AS "Restritivo",
                sum(i.qtd) AS "Quantidade",t.total AS "Total",i.obs AS "Observação"
            FROM itens i JOIN totais t ON t.coddimensao=i.coddimensao
            JOIN comercial.clientes selecionado ON selecionado.praca=i.praca
            WHERE selecionado.sigla=@sigla
            GROUP BY i.sigla,i.reg_atend,i.familia,i.descricaocomercial,i.dimensao,i.restritivo,t.total,i.obs
            ORDER BY i.familia,i.descricaocomercial,i.dimensao,i.sigla
            """);
        return sections;
    }
}
