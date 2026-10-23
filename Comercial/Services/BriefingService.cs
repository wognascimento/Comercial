using Comercial.Data;
using Comercial.Data.Model;
using Comercial.DataBase;
using Dapper;
using System.Data;
using System.Reflection;

namespace Comercial.Services;

public sealed partial class BriefingService
{
    private readonly string? connectionString = DataBaseSettings.Instance.ConnectionString;
    private static readonly PropertyInfo[] Datas = typeof(BriefingModel).GetProperties()
        .Where(p => p.PropertyType == typeof(DateTime?)).ToArray();

    public async Task<List<BriefingCliente>> ClientesAsync()
    {
        using var db = DbConnectionFactory.Create();
        return (await db.QueryAsync<BriefingCliente>("""
            SELECT c.sigla, c.nome FROM comercial.clientes c
            WHERE EXISTS (SELECT 1 FROM comercial.tblbriefing b WHERE b.sigla = c.sigla)
            ORDER BY c.sigla
            """)).ToList();
    }

    public async Task<List<BriefingResumo>> ListarAsync(string sigla)
    {
        using var db = DbConnectionFactory.Create();
        return (await db.QueryAsync<BriefingResumo>("""
            SELECT codbriefing, tipo_evento, ano FROM comercial.tblbriefing
            WHERE sigla = @sigla ORDER BY ano DESC, codbriefing DESC
            """, new { sigla })).ToList();
    }

    public async Task<List<string>> AtendentesAsync()
    {
        using var db = DbConnectionFactory.Create();
        return (await db.QueryAsync<string>("""
            SELECT DISTINCT nome_atendente FROM comercial.t_atendentes
            WHERE nome_atendente IS NOT NULL ORDER BY nome_atendente
            """)).ToList();
    }

    public async Task<BriefingModel> ObterAsync(int codigo)
    {
        using var db = DbConnectionFactory.Create();
        var model = await db.QuerySingleAsync<BriefingModel>("""
            SELECT b.*, b.xmin::text AS versao, c.nome, c.grupo, c.praca,
                (SELECT a.resp_atendimento FROM comercial.t_agenda_sr a
                 WHERE a.sigla = b.sigla AND a.tipo_evento = b.tipo_evento
                   AND a.data_visita = b.data_visita
                 ORDER BY a.codlinhaagenda DESC LIMIT 1) AS resp_atendimento,
                (SELECT string_agg(DISTINCT a.diretorcliente, ', ')
                 FROM comercial.tblatendimento a WHERE a.sigla = b.sigla) AS diretorcliente
            FROM comercial.tblbriefing b
            LEFT JOIN comercial.clientes c ON c.sigla = b.sigla
            WHERE b.codbriefing = @codigo
            """, new { codigo });
        foreach (var field in Datas)
            if (field.GetValue(model) is DateTime date && date.Kind == DateTimeKind.Utc)
                field.SetValue(model, date.ToLocalTime());
        return model;
    }

    public static IReadOnlyList<PropertyInfo> Alteracoes(BriefingModel atual, BriefingModel original) =>
        BriefingCampo.Todos.Where(f => !f.SomenteLeitura)
            .Select(f => typeof(BriefingModel).GetProperty(f.Nome)!)
            .Where(p => !Equals(p.GetValue(atual), p.GetValue(original))).ToArray();

    public static void Validar(BriefingModel model)
    {
        if (Marcado(model.cancelado) && string.IsNullOrWhiteSpace(model.motivocancela))
            throw new InvalidOperationException("Informe o motivo do cancelamento.");
        if (model.data_inicio_brief.HasValue && model.data_conclusao_brief < model.data_inicio_brief)
            throw new InvalidOperationException("A conclusão não pode ser anterior ao início do briefing.");
        if (model.verbaminint > model.verbamaxint || model.verbaminext > model.verbamaxext)
            throw new InvalidOperationException("A verba mínima não pode ser maior que a máxima.");
    }

    private static bool Marcado(string? value) => value?.Trim() is "1" or "-1";

    public async Task<bool> SalvarAsync(BriefingModel atual, BriefingModel original,
        IReadOnlyDictionary<string, DataTable>? detalhes = null)
    {
        var changes = Alteracoes(atual, original);
        if (changes.Count == 0 && !TemAlteracoes(detalhes)) return false;
        if (!string.Equals(connectionString, DataBaseSettings.Instance.ConnectionString, StringComparison.Ordinal))
            throw new InvalidOperationException("A conexão do sistema mudou. Feche e abra novamente o briefing antes de salvar.");
        Validar(atual);
        using var db = DbConnectionFactory.Create();
        db.Open();
        using var transaction = db.BeginTransaction();
        var limits = (await db.QueryAsync<(string column_name, int character_maximum_length)>("""
            SELECT column_name, character_maximum_length FROM information_schema.columns
            WHERE table_schema = 'comercial' AND table_name = 'tblbriefing'
                AND character_maximum_length IS NOT NULL
            """, transaction: transaction)).ToDictionary(x => x.column_name, x => x.character_maximum_length);
        var parameters = new DynamicParameters();
        parameters.Add("codigo", original.codbriefing);
        parameters.Add("versao", original.versao);
        parameters.Add("usuario", DataBaseSettings.Instance.Username);
        parameters.Add("agora", DateTime.UtcNow);
        foreach (var property in changes)
        {
            var value = property.GetValue(atual);
            if (value is string text && limits.TryGetValue(property.Name, out var max) && text.Length > max)
                throw new InvalidOperationException($"{BriefingCampo.Todos.Single(f => f.Nome == property.Name).Rotulo}: máximo de {max} caracteres.");
            if (value is DateTime date) value = date.ToUniversalTime();
            var type = property.PropertyType == typeof(DateTime?) ? DbType.DateTime :
                property.PropertyType == typeof(float?) ? DbType.Single : DbType.String;
            parameters.Add(property.Name, value, type);
        }
        // Identifiers come only from the fixed field list; values are always parameters.
        var assignments = string.Join(", ", changes.Select(p => $"\"{p.Name}\" = @{p.Name}"));
        var version = changes.Count == 0 ? await db.QuerySingleOrDefaultAsync<string>(
            "SELECT xmin::text FROM comercial.tblbriefing WHERE codbriefing=@codigo AND xmin::text=@versao FOR UPDATE", parameters, transaction)
            : await db.QuerySingleOrDefaultAsync<string>($"""
            UPDATE comercial.tblbriefing SET {assignments}, alteradopor = @usuario, dataaltera = @agora
            WHERE codbriefing = @codigo AND xmin::text = @versao
            RETURNING xmin::text
            """, parameters, transaction);
        if (version is null)
            throw new InvalidOperationException("Este briefing foi alterado por outro usuário. Recarregue os dados antes de salvar.");

        if (changes.Any(p => p.Name is "data_conclusao_brief" or "cancelado") &&
            atual.tipo_evento == "NATAL" && (atual.data_conclusao_brief.HasValue || Marcado(atual.cancelado)))
        {
            await db.ExecuteAsync("""
                UPDATE comercial.tbl_pre_brief SET cancelado = '1'
                WHERE sigla = @sigla AND cancelado IS DISTINCT FROM '1'
                """, new { original.sigla }, transaction);
        }
        var saved = await SalvarDetalhesAsync(db, transaction, original, detalhes);
        transaction.Commit();
        foreach (var (row, identity, token, theme) in saved)
        {
            row["_registro"] = identity;
            row["_versao"] = token;
            if (theme.HasValue) row["idtema"] = theme.Value;
        }
        if (detalhes != null) foreach (var table in detalhes.Values) table.AcceptChanges();
        atual.versao = version;
        if (changes.Count > 0)
        {
            atual.alteradopor = DataBaseSettings.Instance.Username;
            atual.dataaltera = DateTime.Now;
        }
        return true;
    }

    public async Task<DataTable> RelacionadosAsync(string area, BriefingModel model)
    {
        var sql = area switch
        {
            "Atendentes" => """
                SELECT ctid::text AS _registro, xmin::text AS _versao, nome_atendente FROM comercial.t_atendentes_briefing
                WHERE codbriefing = @codigo AND sigla = @sigla ORDER BY nome_atendente
                """,
            "Visitantes" => """
                SELECT ctid::text AS _registro, xmin::text AS _versao, visitante, cargo FROM comercial.t_briefing_visitante
                WHERE codbriefing = @codigo ORDER BY visitante
                """,
            "Temas anteriores" => """
                SELECT ano, tema, siglaservico, transporte, valorfechainterno, valorfechaexterno,
                    apoio, respcli, respproj, resprev, respmont
                FROM comercial.tblclientesultimosanos WHERE sigla = @sigla ORDER BY ano DESC
                """,
            "Temas escolhidos" => """
                SELECT ctid::text AS _registro, xmin::text AS _versao, ordem_escolha, tema_escolhido, sugerido_por, resp_tema, cancelado,
                    mot_cancela, status, chance, data_pedido, idtema
                FROM comercial.propostas WHERE codproposta = @codigo ORDER BY ordem_escolha
                """,
            "Produtos conflitantes" => """
                SELECT i.ctid::text AS _registro, i.xmin::text AS _versao, i.cod_dimensao,
                    d.familia, d.descricaocomercial, m.dimensao, i.qtd, i.restritivo,
                    i.obs, i.alterado_por, i.data_altera
                FROM comercial.tbl_interativos_brief i
                LEFT JOIN comercial.proposta_dimensaodescricaocomercial m ON m.coddimensao = i.cod_dimensao
                LEFT JOIN comercial.proposta_descricaocomercial d ON d.coddesccoml = m.coddesccoml
                WHERE i.cod_brief = @codigo ORDER BY d.familia, d.descricaocomercial, m.dimensao
                """,
            "Locais Shopping" => """
                SELECT * FROM comercial.tbldetalhesbriefing
                WHERE codbriefing = @codigo AND sigla = @sigla ORDER BY codlinhadetalhe
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        };
        using var db = DbConnectionFactory.Create();
        using var reader = await db.ExecuteReaderAsync(sql, new { codigo = model.codbriefing, model.sigla });
        var table = new DataTable();
        table.Load(reader);
        return table;
    }
}
