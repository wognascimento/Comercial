using Comercial.Data.Model;
using Comercial.Services;
using Comercial.Views.Proposta;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using Telerik.Windows.Controls;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var checks = 0;
        void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
        var original = new BriefingModel { codbriefing = 1, sigla = "TESTE", cancelado = "0" };
        var current = original.Clone();
        Check(BriefingService.Alteracoes(current, original).Count == 0, "Unchanged model.");
        current.obs_gerais_briefing = "Teste";
        Check(BriefingService.Alteracoes(current, original).Single().Name == "obs_gerais_briefing", "Changed field.");
        current.obs_gerais_briefing = null;
        Check(BriefingService.Alteracoes(current, original).Count == 0, "Reverted field.");
        current.nome = "Read-only";
        Check(BriefingService.Alteracoes(current, original).Count == 0, "Joined fields must not be saved.");
        current.cancelado = "1";
        try { BriefingService.Validar(current); throw new Exception("Missing cancellation reason accepted."); }
        catch (InvalidOperationException) { checks++; }
        current.motivocancela = "Teste";
        BriefingService.Validar(current);
        current.data_inicio_brief = new DateTime(2026, 10, 9);
        current.data_conclusao_brief = new DateTime(2026, 10, 8);
        try { BriefingService.Validar(current); throw new Exception("Invalid dates accepted."); }
        catch (InvalidOperationException) { checks++; }
        Check(BriefingCampo.Todos.All(f => typeof(BriefingModel).GetProperty(f.Nome) != null), "Field bindings.");
        Check(BriefingCampo.Todos.Select(f => f.Nome).Distinct().Count() == BriefingCampo.Todos.Length, "Duplicate fields.");

        StyleManager.ApplicationTheme = new Office2016Theme();
        var view = new Briefing();
        typeof(Briefing).GetField("loaded", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(view, true);
        typeof(Briefing).GetMethod("BuildForm", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(view, null);
        var tabs = (RadTabControl)view.FindName("Abas");
        tabs.IsEnabled = true;
        Check(tabs.Items.Count == 10, "Briefing sections.");
        var configure = typeof(Briefing).GetMethod("ConfigureEditableGrid", BindingFlags.Instance | BindingFlags.NonPublic)!;
        typeof(Briefing).GetField("contacts", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(view,
            new List<BriefingService.Contato> { new("Pessoa", "Gerente", "TESTE"), new("Outra", "Diretor", "TESTE") });
        foreach (var (area, spec) in BriefingService.AbasEditaveis.Where(x => x.Key != "Produtos conflitantes"))
        {
            var data = new System.Data.DataTable();
            data.Columns.Add("_registro");
            data.Columns.Add("_versao");
            foreach (var field in spec.Fields) data.Columns.Add(field);
            configure.Invoke(view, new object[] { area, data, original });
            var grid = (RadGridView)tabs.Items.Cast<RadTabItem>().Single(t => Equals(t.Header, area)).Content;
            grid.ItemsSource = data.DefaultView;
            Check(!grid.IsReadOnly && grid.CanUserInsertRows && !grid.CanUserDeleteRows, "Editable grid: " + area);
            Check(grid.Columns.Cast<Telerik.Windows.Controls.GridViewColumn>().All(c => !c.UniqueName.StartsWith("_") && c.UniqueName != "idtema"), "Internal fields hidden.");
            var row = data.NewRow();
            var fieldName = spec.Fields.First(f => f is "visitante" or "nome_atendente" or "tema_escolhido");
            row[fieldName] = "Pessoa";
            data.Rows.Add(row);
            Check(BriefingService.LinhaAlterada(row, spec.Fields), "New child row tracked.");
            if (area == "Visitantes")
                Check(((string[])row["_cargos"]).SequenceEqual(new[] { "Gerente" }), "Cargo filtered by visitor.");
            data.AcceptChanges();
            row[fieldName] = "Pessoa";
            Check(!BriefingService.LinhaAlterada(row, spec.Fields), "Same value does not update.");
            row[fieldName] = "Outra";
            Check(BriefingService.LinhaAlterada(row, spec.Fields), "Child update tracked.");
            if (area == "Visitantes")
                Check(((string[])row["_cargos"]).SequenceEqual(new[] { "Diretor" }), "Cargo options change with visitor.");
        }
        var themeGrid = (RadGridView)tabs.Items.Cast<RadTabItem>().Single(t => Equals(t.Header, "Temas escolhidos")).Content;
        Check(themeGrid.Columns["cancelado"] is GridViewCheckBoxColumn, "Cancellation uses checkbox.");
        var checkboxConverter = new Comercial.Converters.StringToCheckBoxConverter();
        Check(Equals(checkboxConverter.ConvertBack(true, typeof(string), null!, System.Globalization.CultureInfo.InvariantCulture), "1"), "Checked flag persists as 1.");
        Check(Equals(checkboxConverter.ConvertBack(false, typeof(string), null!, System.Globalization.CultureInfo.InvariantCulture), "0"), "Unchecked flag persists as 0.");
        var products = new System.Data.DataTable();
        foreach (var f in new[] { "_registro", "_versao", "familia", "descricaocomercial", "dimensao", "restritivo", "obs", "alterado_por" }) products.Columns.Add(f);
        products.Columns.Add("cod_dimensao", typeof(int));
        products.Columns.Add("qtd", typeof(double));
        products.Columns.Add("data_altera", typeof(DateTime));
        configure.Invoke(view, new object[] { "Produtos conflitantes", products, original });
        var productPanel = (System.Windows.Controls.DockPanel)tabs.Items.Cast<RadTabItem>().Single(t => Equals(t.Header, "Produtos conflitantes")).Content;
        var productGrid = productPanel.Children.OfType<RadGridView>().Single();
        productGrid.ItemsSource = products.DefaultView;
        Check(productPanel.Children.OfType<System.Windows.Controls.Button>().Any(), "Product search button exists.");
        Check(!productGrid.IsReadOnly && !productGrid.CanUserInsertRows, "Products inserted through search only.");
        Check(productGrid.Columns["descricaocomercial"].IsReadOnly && !productGrid.Columns["qtd"].IsReadOnly, "Product identity locked, quantity editable.");
        var productRow = products.NewRow();
        productRow["cod_dimensao"] = 123;
        productRow["qtd"] = 1d;
        products.Rows.Add(productRow);
        Check(BriefingService.LinhaAlterada(productRow, BriefingService.AbasEditaveis["Produtos conflitantes"].Fields), "New product tracked for Save.");
        products.AcceptChanges();
        productRow["qtd"] = 2d;
        Check(BriefingService.LinhaAlterada(productRow, BriefingService.AbasEditaveis["Produtos conflitantes"].Fields), "Product quantity change tracked.");
        var output = Path.Combine(AppContext.BaseDirectory, "previews");
        Directory.CreateDirectory(output);
        var host = new Window { Content = view, Width = 1200, Height = 720,
            Left = -20000, Top = -20000, ShowInTaskbar = false, ShowActivated = false,
            WindowStyle = WindowStyle.None };
        host.Show();
        foreach (var area in BriefingService.AbasEditaveis.Keys.Where(a => a != "Produtos conflitantes"))
        {
            var tab = tabs.Items.Cast<RadTabItem>().Single(t => Equals(t.Header, area));
            tabs.SelectedItem = tab;
            view.UpdateLayout();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var grid = (RadGridView)tab.Content;
            Check(grid.GroupRenderMode == Telerik.Windows.Controls.GridView.GroupRenderMode.Flat,
                "Bottom insert row requires Flat rendering: " + area);
            bool HasInsertRow(DependencyObject root)
            {
                if (root is Telerik.Windows.Controls.GridView.GridViewNewRow newRow && newRow.IsVisible) return true;
                for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                    if (HasInsertRow(VisualTreeHelper.GetChild(root, i))) return true;
                return false;
            }
            Check(HasInsertRow(grid), "Insert row must be visible before starting insert: " + area);
            grid.BeginInsert();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Console.WriteLine($"{area}: adding={grid.Items.IsAddingNew}, canAdd={grid.Items.CanAddNew}");
            Check(grid.Items.IsAddingNew, "Grid must enter insert mode: " + area);
            grid.CancelEdit();
            ((System.Data.DataView)grid.ItemsSource).Table!.Clear();
            view.UpdateLayout();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Check(HasInsertRow(grid), "Empty grid must also display insert row: " + area);
            grid.BeginInsert();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Check(grid.Items.IsAddingNew, "Empty grid must allow first record: " + area);
            grid.CancelEdit();
        }
        tabs.SelectedIndex = 0;
        foreach (var width in new[] { 1200, 800 })
        {
            host.Width = width;
            view.Measure(new Size(width, 720));
            view.Arrange(new Rect(0, 0, width, 720));
            view.UpdateLayout();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(
                () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            view.UpdateLayout();
            var bitmap = new RenderTargetBitmap(width, 720, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(view);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(output, $"briefing-{width}.png"));
            encoder.Save(stream);
        }
        var locais = (BriefingLocaisShopping)((RadTabItem)tabs.Items[9]).Content;
        var fixture = new System.Data.DataTable();
        foreach (var name in new[] { "codlinhadetalhe", "praca", "obspraca", "trono", "obstrono", "m2_cenario" })
            fixture.Columns.Add(name);
        fixture.Rows.Add("1", "1", string.Join(" ", Enumerable.Repeat("Observação extensa para conferir quebra de texto.", 12)), "0", "", "125,5");
        locais.Carregar(fixture, "NATAL");
        var localSections = (System.Windows.Controls.StackPanel)((System.Windows.Controls.ScrollViewer)locais.Content).Content;
        Check(localSections.Children.Count == 10, "Ten vertical shopping areas.");
        tabs.SelectedIndex = 9;
        view.UpdateLayout();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(
            () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        view.UpdateLayout();
        var localBitmap = new RenderTargetBitmap(800, 720, 96, 96, PixelFormats.Pbgra32);
        localBitmap.Render(view);
        var localEncoder = new PngBitmapEncoder();
        localEncoder.Frames.Add(BitmapFrame.Create(localBitmap));
        using (var stream = File.Create(Path.Combine(output, "locais-shopping-800.png"))) localEncoder.Save(stream);
        locais.Carregar(fixture, "FUNCUBE");
        Check(localSections.Children.Count == 1, "FUNCUBE shows only Praca.");
        locais.Limpar();
        Check(localSections.Children.Count == 0, "Clear previous briefing details.");
        host.Close();
        var connection = Environment.GetEnvironmentVariable("SIG_BRIEFING_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(connection))
        {
            Comercial.DataBase.DataBaseSettings.Instance.ConnectionString = connection;
            var service = new BriefingService();
            var client = service.ClientesAsync().GetAwaiter().GetResult().First();
            var summary = service.ListarAsync(client.sigla).GetAwaiter().GetResult().First();
            var model = service.ObterAsync(summary.codbriefing).GetAwaiter().GetResult();
            Check(model.codbriefing == summary.codbriefing, "Database model mapping.");
            Check(service.ContatosAsync(model.sigla).GetAwaiter().GetResult() != null, "Contact lookup SQL.");
            Check(service.TemasAsync(model.tipo_evento).GetAwaiter().GetResult() != null, "Theme lookup SQL.");
            foreach (var area in new[] { "Atendentes", "Visitantes", "Temas anteriores", "Temas escolhidos", "Produtos conflitantes", "Locais Shopping" })
            {
                var table = service.RelacionadosAsync(area, model).GetAwaiter().GetResult();
                Check(table.Columns.Count > 0, "Related table mapping: " + area);
            }
        }
        Console.WriteLine($"PASS: {checks} checks; WPF renders at 1200 and 800 pixels. No database writes.");
    }
}
