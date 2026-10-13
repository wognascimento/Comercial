using Comercial.Converters;
using Comercial.Data.Model;
using Comercial.Services;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Telerik.Windows.Controls;

namespace Comercial.Views.Proposta;

public partial class Briefing : UserControl
{
    private readonly BriefingService service = new();
    private readonly Dictionary<string, RadGridView> related = [];
    private readonly List<FrameworkElement> editors = [];
    private readonly BriefingLocaisShopping locaisShopping = new();
    private BriefingModel? current;
    private BriefingModel? original;
    private BriefingCliente? selectedClient;
    private BriefingResumo? selectedBriefing;
    private List<string> attendants = [];
    private readonly Dictionary<string, DataTable> editableTables = [];
    private List<BriefingService.Contato> contacts = [];
    private List<BriefingService.Tema> themes = [];
    private bool changing;
    private bool busy;
    private bool loaded;

    public Briefing()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (loaded) return;
        await RunAsync(async () =>
        {
            attendants = await service.AtendentesAsync();
            BuildForm();
            Clientes.ItemsSource = await service.ClientesAsync();
            loaded = true;
            Status.Text = "";
        });
    }

    private void BuildForm()
    {
        Abas.Items.Clear();
        editors.Clear();
        related.Clear();
        var sections = new[]
        {
            ("Dados gerais", new[] { "Identificação", "Atendimento", "Solicitações" }),
            ("Verbas", new[] { "Verbas" }),
            ("Apresentação", new[] { "Apresentação", "Logística" }),
            ("Observações", new[] { "Observações", "Auditoria" })
        };
        foreach (var (title, groups) in sections)
        {
            var content = new StackPanel { Margin = new Thickness(10) };
            foreach (var group in groups)
            {
                content.Children.Add(new TextBlock
                {
                    Text = group, FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 10, 0, 8)
                });
                var panel = new WrapPanel();
                foreach (var field in BriefingCampo.Todos.Where(f => f.Grupo == group))
                {
                    var container = new StackPanel { Width = 260, Margin = new Thickness(0, 0, 12, 10) };
                    container.Children.Add(new TextBlock { Text = field.Rotulo, Margin = new Thickness(0, 0, 0, 4) });
                    var editor = MakeEditor(field);
                    container.Children.Add(editor);
                    panel.Children.Add(container);
                    editors.Add(editor);
                }
                content.Children.Add(panel);
            }
            Abas.Items.Add(new RadTabItem
            {
                Header = title,
                Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
            });
        }
        foreach (var area in new[] { "Atendentes", "Visitantes", "Temas anteriores", "Temas escolhidos", "Produtos conflitantes" })
        {
            var grid = new RadGridView
            {
                AutoGenerateColumns = true, IsReadOnly = true, ShowGroupPanel = false,
                SelectionMode = SelectionMode.Extended,
                ClipboardCopyMode = Telerik.Windows.Controls.GridViewClipboardCopyMode.All
            };
            related.Add(area, grid);
            Abas.Items.Add(new RadTabItem { Header = area, Content = grid });
        }
        Abas.Items.Add(new RadTabItem { Header = "Locais Shopping", Content = locaisShopping });
        Abas.SelectedIndex = 0;
    }

    private void ConfigureEditableGrid(string area, DataTable table, BriefingModel model)
    {
        var grid = related[area];
        grid.AutoGenerateColumns = false;
        grid.Columns.Clear();
        grid.IsReadOnly = false;
        grid.CanUserInsertRows = true;
        grid.CanUserDeleteRows = false;
        // Telerik requires Flat rendering to display the insert row at the bottom.
        grid.GroupRenderMode = Telerik.Windows.Controls.GridView.GroupRenderMode.Flat;
        grid.NewRowPosition = Telerik.Windows.Controls.GridView.GridViewNewRowPosition.Bottom;
        editableTables.Add(area, table);
        foreach (DataColumn column in table.Columns)
        {
            column.ReadOnly = false;
            column.AllowDBNull = true;
        }
        if (area == "Visitantes")
        {
            table.Columns.Add("_cargos", typeof(object));
            void SetCargos(DataRow row, string? name) => row["_cargos"] = contacts
                .Where(c => c.contato == name && !string.IsNullOrWhiteSpace(c.cargo))
                .Select(c => c.cargo!).Distinct().OrderBy(c => c).ToArray();
            foreach (DataRow row in table.Rows) SetCargos(row, Convert.ToString(row["visitante"]));
            table.ColumnChanged += (_, e) =>
            {
                if (e.Column?.ColumnName == "visitante") SetCargos(e.Row, Convert.ToString(e.ProposedValue));
            };
        }
        table.AcceptChanges();
        foreach (var field in BriefingService.AbasEditaveis[area].Fields.Where(f => f != "idtema"))
        {
            var binding = new Binding(field) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, ValidatesOnExceptions = true };
            Telerik.Windows.Controls.GridViewColumn column;
            if (field is "nome_atendente" or "visitante" or "cargo" or "tema_escolhido" or "sugerido_por")
            {
                var combo = new GridViewComboBoxColumn
                {
                    IsComboBoxEditable = field is "visitante" or "cargo",
                    DataMemberBinding = binding
                };
                if (field == "cargo") combo.ItemsSourceBinding = new Binding("_cargos");
                else combo.ItemsSource = field switch
                {
                    "nome_atendente" => attendants.Concat(table.Rows.Cast<DataRow>().Select(r => Convert.ToString(r[field])!)).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToArray(),
                    "visitante" => contacts.Where(c => c.sigla == model.sigla).Select(c => c.contato).Distinct().ToArray(),
                    "tema_escolhido" => themes.Select(t => t.temas).Concat(table.Rows.Cast<DataRow>().Select(r => Convert.ToString(r[field])!)).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToArray(),
                    _ => new[] { "Cipolatti", "Cliente" }
                };
                column = combo;
            }
            else column = new GridViewDataColumn { DataMemberBinding = binding };
            column.Header = field;
            column.UniqueName = field;
            column.MinWidth = 120;
            grid.Columns.Add(column);
        }
    }

    private FrameworkElement MakeEditor(BriefingCampo field)
    {
        var binding = new Binding(field.Nome)
        {
            Mode = field.SomenteLeitura ? BindingMode.OneWay : BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            ValidatesOnExceptions = true, NotifyOnValidationError = true,
            ConverterCulture = CultureInfo.GetCultureInfo("pt-BR")
        };
        if (field.Opcoes == "flag")
        {
            binding.Converter = new StringToCheckBoxConverter();
            var check = new CheckBox { IsEnabled = !field.SomenteLeitura, Height = 28 };
            check.SetBinding(CheckBox.IsCheckedProperty, binding);
            return check;
        }
        if (typeof(BriefingModel).GetProperty(field.Nome)!.PropertyType == typeof(DateTime?))
        {
            var date = new RadDatePicker { IsEnabled = !field.SomenteLeitura, Height = 28 };
            date.SetBinding(RadDatePicker.SelectedValueProperty, binding);
            return date;
        }
        if (field.Opcoes != null && field.Opcoes != "multiline")
        {
            var combo = new RadComboBox
            {
                IsEditable = true, IsFilteringEnabled = true, Height = 28,
                ItemsSource = field.Opcoes == "people" ? attendants : field.Opcoes.Split(';'),
                TextSearchMode = TextSearchMode.Contains
            };
            combo.SetBinding(RadComboBox.TextProperty, binding);
            return combo;
        }
        var text = new RadWatermarkTextBox
        {
            IsReadOnly = field.SomenteLeitura,
            Height = field.Opcoes == "multiline" ? 140 : 28,
            AcceptsReturn = field.Opcoes == "multiline",
            TextWrapping = field.Opcoes == "multiline" ? TextWrapping.Wrap : TextWrapping.NoWrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        text.SetBinding(TextBox.TextProperty, binding);
        return text;
    }

    private bool HasErrors() => editors.Any(Validation.GetHasError);
    private bool Dirty => current != null && original != null &&
        (HasErrors() || BriefingService.Alteracoes(current, original).Count > 0 ||
         BriefingService.TemAlteracoes(editableTables) || editableTables.Values.Any(t =>
             t.DefaultView.Cast<DataRowView>().Any(r => r.IsNew) ||
             t.Rows.Cast<DataRow>().Any(r => r.HasVersion(DataRowVersion.Proposed))));

    public bool PodeFechar()
    {
        if (busy) return false;
        return !Dirty || MessageBox.Show("Descartar as alterações não salvas do briefing?", "Briefing",
            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    private async void OnClienteChanged(object sender, SelectionChangedEventArgs e)
    {
        if (changing || busy) return;
        var next = Clientes.SelectedItem as BriefingCliente;
        if (next == selectedClient) return;
        if (!PodeFechar())
        {
            changing = true;
            Clientes.SelectedItem = selectedClient;
            changing = false;
            return;
        }
        await RunAsync(async () =>
        {
            Clear();
            selectedClient = next;
            changing = true;
            try
            {
                Briefings.ItemsSource = next == null ? null : await service.ListarAsync(next.sigla);
                Briefings.SelectedIndex = -1;
            }
            finally { changing = false; }
            selectedBriefing = null;
        });
    }

    private async void OnBriefingChanged(object sender, SelectionChangedEventArgs e)
    {
        if (changing || busy) return;
        var next = Briefings.SelectedItem as BriefingResumo;
        if (next == selectedBriefing) return;
        if (!PodeFechar())
        {
            changing = true;
            Briefings.SelectedItem = selectedBriefing;
            changing = false;
            return;
        }
        await RunAsync(async () =>
        {
            Clear();
            selectedBriefing = next;
            if (next != null) await LoadAsync(next.codbriefing);
        });
    }

    private async Task LoadAsync(int codigo)
    {
        var model = await service.ObterAsync(codigo);
        var tables = new Dictionary<string, DataTable>();
        foreach (var area in related.Keys)
            tables.Add(area, await service.RelacionadosAsync(area, model));
        var locais = await service.RelacionadosAsync("Locais Shopping", model);
        contacts = await service.ContatosAsync(model.sigla);
        themes = await service.TemasAsync(model.tipo_evento);
        current = model;
        original = model.Clone();
        foreach (var editor in editors) editor.DataContext = current;
        editableTables.Clear();
        foreach (var (area, table) in tables)
        {
            if (BriefingService.AbasEditaveis.ContainsKey(area)) ConfigureEditableGrid(area, table, model);
            related[area].ItemsSource = table.DefaultView;
        }
        locaisShopping.Carregar(locais, model.tipo_evento);
        // The previous-year section is hidden for FUNCUBE, as in the Access form.
        foreach (RadTabItem tab in Abas.Items)
            if (Equals(tab.Header, "Temas anteriores"))
                tab.Visibility = model.tipo_evento == "FUNCUBE" ? Visibility.Collapsed : Visibility.Visible;
        Titulo.Text = $"{model.sigla} - {model.nome} | Briefing {model.codbriefing} | {model.tipo_evento}";
        Salvar.IsEnabled = true;
        Abas.IsEnabled = true;
        Status.Text = $"Ano: {model.ano}";
    }

    private void Clear()
    {
        current = original = null;
        editableTables.Clear();
        foreach (var editor in editors) editor.DataContext = null;
        foreach (var grid in related.Values) grid.ItemsSource = null;
        locaisShopping.Limpar();
        Salvar.IsEnabled = false;
        Abas.IsEnabled = false;
        Titulo.Text = "Briefing";
        Status.Text = "";
    }

    private async void OnSalvar(object sender, RoutedEventArgs e)
    {
        if (current == null || original == null || busy) return;
        foreach (var area in editableTables.Keys)
        {
            if (!related[area].CommitEdit()) return;
        }
        await RunAsync(async () =>
        {
            if (HasErrors()) throw new InvalidOperationException("Corrija os campos destacados antes de salvar.");
            if (await service.SalvarAsync(current, original, editableTables))
            {
                original = current.Clone();
                foreach (var editor in editors) { editor.DataContext = null; editor.DataContext = current; }
                Status.Text = "Briefing salvo.";
            }
            else Status.Text = "Nenhuma alteração para salvar.";
        });
    }

    private async void OnRecarregar(object sender, RoutedEventArgs e)
    {
        if (busy || !PodeFechar()) return;
        if (!loaded) { OnLoaded(sender, e); return; }
        var codigo = selectedBriefing?.codbriefing;
        await RunAsync(async () =>
        {
            Clear();
            if (codigo.HasValue) await LoadAsync(codigo.Value);
        });
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5) { e.Handled = true; OnRecarregar(sender, e); }
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        Root.IsEnabled = false;
        try { await action(); }
        catch (Exception ex)
        {
            Status.Text = "Operação não concluída.";
            MessageBox.Show(ex.Message, "Briefing", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { Root.IsEnabled = true; busy = false; }
    }
}
