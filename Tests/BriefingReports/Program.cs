using Comercial.Data.Model;
using Comercial.DataBase;
using Comercial.Services;
using Comercial.Views.Proposta;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        var connection = Environment.GetEnvironmentVariable("SIG_BRIEFING_TEST_CONNECTION");
        var model = new BriefingModel { codbriefing = 123, sigla = "TESTE", nome = "CLIENTE PARA VALIDAÇÃO DO RELATÓRIO", ano = 2026,
            tipo_evento = "NATAL", data_visita = new DateTime(2026, 10, 18), grupo = "REDE", praca = "SÃO PAULO", cadastrado_por = "ATENDIMENTO" };
        if (!string.IsNullOrEmpty(connection))
        {
            DataBaseSettings.Instance.ConnectionString = connection;
            var service = new BriefingService();
            var cliente = service.ClientesAsync().GetAwaiter().GetResult().First();
            model = service.ObterAsync(service.ListarAsync(cliente.sigla).GetAwaiter().GetResult().First().codbriefing).GetAwaiter().GetResult();
        }
        var output = Path.Combine(AppContext.BaseDirectory, "previews");
        Directory.CreateDirectory(output);
        foreach (var tipo in Enum.GetValues<RelatorioBriefing>())
        {
            var sections = new List<SecaoBriefing>();
            if (!string.IsNullOrEmpty(connection))
            {
                try { sections = new BriefingRelatoriosService().CarregarAsync(tipo, model).GetAwaiter().GetResult(); }
                catch (Npgsql.PostgresException ex) when (ex.SqlState == "42501")
                { Console.WriteLine($"BLOCKED {tipo}: credencial de auditoria sem permissão. {ex.MessageText}"); continue; }
            }
            else if (tipo == RelatorioBriefing.Briefing)
            {
                var attendants = new DataTable(); attendants.Columns.Add("nome_atendente"); attendants.Rows.Add("ATENDENTE TESTE");
                var visitors = new DataTable(); visitors.Columns.Add("visitante"); visitors.Columns.Add("cargo"); visitors.Rows.Add("VISITANTE", "GERENTE");
                sections.Add(new("Atendentes", attendants)); sections.Add(new("Visitantes", visitors));
            }
            else
            {
                var data = new DataTable(); data.Columns.Add("Ano"); data.Columns.Add("Tema"); data.Columns.Add("Observação");
                for (var i = 0; i < 100; i++) data.Rows.Add("2025", "TEMA PARA TESTE", string.Join(" ", Enumerable.Repeat("Texto longo para validar paginação.", 8)));
                sections.Add(new("Teste de paginação", data));
                sections.Add(new("Sem dados", data.Clone()));
            }
            var document = BriefingRelatorios.Criar(tipo, model, sections);
            var paginator = document.DocumentPaginator;
            paginator.ComputePageCount();
            if (paginator.PageCount < 1) throw new Exception("Relatório sem páginas.");
            var window = BriefingRelatorios.CriarJanela(null, document, tipo.ToString());
            var panel = (DockPanel)window.Content;
            var toolbar = (ToolBar)panel.Children[0];
            var buttons = toolbar.Items.OfType<Button>().ToList();
            if (!buttons.Any(b => b.Name == "Imprimir") || !string.Equals(window.Language.IetfLanguageTag, "pt-BR", StringComparison.OrdinalIgnoreCase))
                throw new Exception("Barra de impressão ou idioma incorreto.");
            var next = buttons.Single(b => b.Name == "ProximaPagina");
            var previous = buttons.Single(b => b.Name == "PaginaAnterior");
            if (previous.IsEnabled || next.IsEnabled != (paginator.PageCount > 1))
                throw new Exception("Navegação inicial incorreta.");
            if (next.IsEnabled)
            {
                next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!previous.IsEnabled) throw new Exception("Navegação não avançou.");
                previous.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            window.Close();
            for (int i = 0; i < paginator.PageCount; i++)
            {
                var page = paginator.GetPage(i);
                var bitmap = new RenderTargetBitmap((int)Math.Ceiling(page.Size.Width), (int)Math.Ceiling(page.Size.Height), 96, 96, PixelFormats.Pbgra32);
                if (page.Visual is FrameworkElement element) { element.Measure(page.Size); element.Arrange(new Rect(page.Size)); element.UpdateLayout(); }
                bitmap.Render(page.Visual);
                var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream = File.Create(Path.Combine(output, $"{tipo}-{i + 1}.png")); encoder.Save(stream);
            }
            Console.WriteLine($"PASS {tipo}: {sections.Count} seções, {paginator.PageCount} páginas. Sem escrita no banco.");
        }
    }
}
