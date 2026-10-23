using Comercial.Data;
using Comercial.Data.Model;
using Comercial.DataBase;
using Dapper;
using System.Data;

namespace Comercial.Services;

public sealed partial class BriefingService
{
    public sealed record Contato(string contato, string? cargo, string? sigla);
    public sealed record Tema(string temas, int idtema);

    public async Task<List<Contato>> ContatosAsync(string? sigla)
    {
        using var db = DbConnectionFactory.Create();
        return (await db.QueryAsync<Contato>("""
            SELECT DISTINCT contato, cargo, sigla FROM comercial.contatos
            WHERE contato IN (SELECT contato FROM comercial.contatos WHERE sigla=@sigla)
            ORDER BY contato, cargo
            """, new { sigla })).ToList();
    }

    public async Task<List<Tema>> TemasAsync(string? tipo)
    {
        using var db = DbConnectionFactory.Create();
        return (await db.QueryAsync<Tema>("""
            SELECT temas, idtema FROM comercial.temas WHERE temas IS NOT NULL AND ativo='S'
            AND CASE WHEN tipos='FUNCUBE' THEN 'FUNCUBE' ELSE 'NATAL' END = @tipo
            ORDER BY temas
            """, new { tipo })).ToList();
    }

    public static readonly IReadOnlyDictionary<string, (string Table, string Parent, string[] Fields)> AbasEditaveis =
        new Dictionary<string, (string, string, string[])>
        {
            ["Atendentes"] = ("t_atendentes_briefing", "codbriefing", ["nome_atendente"]),
            ["Visitantes"] = ("t_briefing_visitante", "codbriefing", ["visitante", "cargo"]),
            ["Produtos conflitantes"] = ("tbl_interativos_brief", "cod_brief", ["cod_dimensao", "qtd", "restritivo", "obs"]),
            ["Temas escolhidos"] = ("propostas", "codproposta", ["ordem_escolha", "tema_escolhido", "sugerido_por", "resp_tema", "cancelado", "mot_cancela", "status", "chance", "data_pedido", "idtema"])
        };

    public static bool LinhaAlterada(DataRow row, IEnumerable<string> fields) =>
        row.RowState == DataRowState.Added || row.RowState == DataRowState.Modified &&
        fields.Any(f => !Equals(row[f], row[f, DataRowVersion.Original]));

    public static bool TemAlteracoes(IReadOnlyDictionary<string, DataTable>? tables) => tables != null &&
        tables.Any(t => t.Value.Rows.Cast<DataRow>().Any(r => LinhaAlterada(r, AbasEditaveis[t.Key].Fields)));

    private async Task<List<(DataRow Row, string Identity, string Token, int? Tema)>> SalvarDetalhesAsync(
        IDbConnection db, IDbTransaction transaction, BriefingModel parent, IReadOnlyDictionary<string, DataTable>? tables)
    {
        var saved = new List<(DataRow, string, string, int?)>();
        if (tables == null) return saved;
        foreach (var (area, table) in tables)
        {
            var spec = AbasEditaveis[area];
            foreach (DataRow row in table.Rows)
            {
                if (!LinhaAlterada(row, spec.Fields)) continue;
                var added = row.RowState == DataRowState.Added;
                int? selectedTheme = null;
                var product = area == "Produtos conflitantes";
                var required = product ? "cod_dimensao" : area == "Atendentes" ? "nome_atendente" : area == "Visitantes" ? "visitante" : "tema_escolhido";
                if (string.IsNullOrWhiteSpace(Convert.ToString(row[required])))
                    throw new InvalidOperationException($"{area}: informe {required} ou cancele a linha vazia com ESC.");
                var fields = spec.Fields.Where(f => added ? !row.IsNull(f) : !Equals(row[f], row[f, DataRowVersion.Original])).ToList();
                if (product)
                {
                    if (!await db.ExecuteScalarAsync<bool>("SELECT EXISTS(SELECT 1 FROM comercial.proposta_dimensaodescricaocomercial WHERE coddimensao=@codigo)",
                        new { codigo = Convert.ToInt32(row["cod_dimensao"]) }, transaction))
                        throw new InvalidOperationException("Selecione um produto válido na busca de descrição comercial.");
                    if (row.IsNull("qtd") || Convert.ToDouble(row["qtd"]) < 0 || !double.IsFinite(Convert.ToDouble(row["qtd"])))
                        throw new InvalidOperationException("Informe uma quantidade válida, maior ou igual a zero.");
                }
                if (area == "Atendentes" && !await db.ExecuteScalarAsync<bool>(
                    "SELECT EXISTS(SELECT 1 FROM comercial.t_atendentes WHERE nome_atendente=@nome)",
                    new { nome = row[required] }, transaction))
                    throw new InvalidOperationException("Selecione um atendente cadastrado.");
                if (area == "Temas escolhidos")
                {
                    if (added || fields.Contains("tema_escolhido"))
                    {
                        var tema = await db.QueryFirstOrDefaultAsync<int?>("""
                            SELECT idtema FROM comercial.temas WHERE temas=@nome AND ativo='S'
                            AND CASE WHEN tipos='FUNCUBE' THEN 'FUNCUBE' ELSE 'NATAL' END=@tipo
                            ORDER BY idtema
                            """, new { nome = row[required], tipo = parent.tipo_evento }, transaction);
                        if (!tema.HasValue) throw new InvalidOperationException("Selecione um tema ativo para o tipo de evento do briefing.");
                        if (!added && !row.IsNull(table.Columns["idtema"]!, DataRowVersion.Original) &&
                            Convert.ToInt32(row["idtema", DataRowVersion.Original]) != tema.Value &&
                            await db.ExecuteScalarAsync<bool>("""
                                SELECT EXISTS(SELECT 1 FROM comercial.proposta_quadro_quantitativo
                                    WHERE codbrief=@codigo AND idtema=@anterior)
                                OR EXISTS(SELECT 1 FROM comercial.proposta_ilustracoes
                                    WHERE codbriefing=@codigo AND idtema=@anterior)
                                """, new { codigo = parent.codbriefing, anterior = Convert.ToInt32(row["idtema", DataRowVersion.Original]) }, transaction))
                            throw new InvalidOperationException("Este tema possui itens ou ilustrações vinculados. Inclua uma nova linha de tema para preservar a proposta existente.");
                        selectedTheme = tema.Value;
                        if (!fields.Contains("idtema")) fields.Add("idtema");
                    }
                    if (fields.Contains("sugerido_por") && Convert.ToString(row["sugerido_por"]) is not ("" or "Cipolatti" or "Cliente"))
                        throw new InvalidOperationException("Sugerido por deve ser Cipolatti ou Cliente.");
                }
                var p = new DynamicParameters();
                foreach (var field in fields)
                {
                    var value = row.IsNull(field) ? null : row[field];
                    if (field == "idtema" && selectedTheme.HasValue) value = selectedTheme.Value;
                    if (value is DateTime date) value = date.ToUniversalTime();
                    p.Add(field, value, field is "chance" or "qtd" ? DbType.Double : field is "idtema" or "cod_dimensao" ? DbType.Int32 :
                        field == "data_pedido" ? DbType.DateTime : DbType.String);
                }
                p.Add("parent", parent.codbriefing);
                p.Add("sigla", parent.sigla);
                p.Add("usuario", DataBaseSettings.Instance.Username);
                p.Add("agora", product ? DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified) : DateTime.UtcNow);
                string sql;
                if (added)
                {
                    var names = fields.Append(spec.Parent).ToList();
                    var values = fields.Select(f => "@" + f).Append("@parent").ToList();
                    if (area != "Visitantes" && !product) { names.Add("sigla"); values.Add("@sigla"); }
                    if (area == "Temas escolhidos" || product)
                    {
                        names.AddRange(["alterado_por", "data_altera"]);
                        values.AddRange(["@usuario", "@agora"]);
                    }
                    sql = $"INSERT INTO comercial.{spec.Table} ({string.Join(',', names)}) VALUES ({string.Join(',', values)})";
                }
                else
                {
                    p.Add("identity", row["_registro", DataRowVersion.Original]);
                    p.Add("token", row["_versao", DataRowVersion.Original]);
                    var assignments = fields.Select(f => $"{f}=@{f}").ToList();
                    if (area == "Temas escolhidos" || product) assignments.AddRange(["alterado_por=@usuario", "data_altera=@agora"]);
                    sql = $"UPDATE comercial.{spec.Table} SET {string.Join(',', assignments)} WHERE ctid=CAST(@identity AS tid) AND xmin::text=@token AND {spec.Parent}=@parent";
                    if (area == "Atendentes") sql += " AND sigla=@sigla";
                }
                var result = await db.QuerySingleOrDefaultAsync<(string Identity, string Token)?>(
                    sql + " RETURNING ctid::text, xmin::text", p, transaction);
                if (result == null) throw new InvalidOperationException($"{area}: a linha mudou no banco. Recarregue antes de salvar.");
                saved.Add((row, result.Value.Identity, result.Value.Token, selectedTheme));
            }
        }
        return saved;
    }
}
