using Comercial.Data.Model;
using Comercial.Services;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace Comercial.Views.Proposta;

public static class BriefingRelatorios
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("pt-BR");
    private const double A4Width = 793.7, A4Height = 1122.5;

    public static IDocumentPaginatorSource Criar(RelatorioBriefing tipo, BriefingModel model, IReadOnlyList<SecaoBriefing> sections)
    {
        if (tipo == RelatorioBriefing.Briefing) return CriarFormulario(model, sections);
        var document = new FlowDocument
        {
            PageWidth = A4Height, PageHeight = A4Width, PagePadding = new Thickness(30),
            ColumnWidth = double.PositiveInfinity, FontFamily = new FontFamily("Arial"), FontSize = 11,
            Background = Brushes.White, Foreground = Brushes.Black
        };
        document.Blocks.Add(new Paragraph(new Run(tipo == RelatorioBriefing.Historico
            ? "Histórico anos anteriores / Memorial Corrigido" : "Confidencial")) { FontSize = 19, FontWeight = FontWeights.Bold });
        document.Blocks.Add(new Paragraph(new Run($"{model.sigla} - {model.nome} | Briefing {model.codbriefing} | {model.ano}")));
        foreach (var section in sections)
        {
            document.Blocks.Add(new Paragraph(new Run(section.Titulo))
            { FontSize = 14, FontWeight = FontWeights.Bold, KeepWithNext = true, Margin = new Thickness(0, 15, 0, 6) });
            if (section.Dados.Rows.Count == 0)
            {
                document.Blocks.Add(new Paragraph(new Run("Sem registros.")) { FontStyle = FontStyles.Italic });
                continue;
            }
            var table = new Table { CellSpacing = 0 };
            foreach (DataColumn column in section.Dados.Columns)
                table.Columns.Add(new TableColumn { Width = new GridLength(column.ColumnName.Contains("Descrição") || column.ColumnName is "Tema" or "Observação" ? 2.5 : 1, GridUnitType.Star) });
            var group = new TableRowGroup();
            var header = new TableRow { FontWeight = FontWeights.Bold, Background = Brushes.Gainsboro };
            foreach (DataColumn column in section.Dados.Columns) header.Cells.Add(Cell(column.ColumnName));
            group.Rows.Add(header);
            foreach (DataRow row in section.Dados.Rows)
            {
                var line = new TableRow();
                foreach (var value in row.ItemArray) line.Cells.Add(Cell(Format(value)));
                group.Rows.Add(line);
            }
            table.RowGroups.Add(group);
            document.Blocks.Add(table);
        }
        return document;
    }

    private static TableCell Cell(string text) => new(new Paragraph(new Run(text)) { Margin = new Thickness(0) })
    { Padding = new Thickness(4), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(.4) };

    private static string Format(object? value) => value switch
    {
        null or DBNull => "", DateTime d => d.ToString("dd/MM/yyyy", Culture), DateOnly d => d.ToString("dd/MM/yyyy", Culture),
        double d => d.ToString("N2", Culture), float f => f.ToString("N2", Culture), decimal d => d.ToString("N2", Culture),
        _ => Convert.ToString(value, Culture) ?? ""
    };

    private static FixedDocument CriarFormulario(BriefingModel model, IReadOnlyList<SecaoBriefing> sections)
    {
        using var stream = typeof(BriefingRelatorios).Assembly.GetManifestResourceStream("Comercial.Modelos.BriefingLayout.json")
            ?? throw new InvalidOperationException("Modelo de impressão do Briefing não encontrado.");
        using var template = JsonDocument.Parse(stream);
        var root = template.RootElement;
        var document = new FixedDocument();
        var page = new FixedPage { Width = A4Width, Height = A4Height, Background = Brushes.White };
        var canvas = new Canvas { Width = root.GetProperty("Width").GetDouble() / 15, Height = A4Height - 40 };
        FixedPage.SetLeft(canvas, 20); FixedPage.SetTop(canvas, 20);
        page.Children.Add(canvas);
        double sectionTop = 0;
        foreach (var section in root.GetProperty("Sections").EnumerateArray())
        {
            if (!section.GetProperty("Visible").GetBoolean()) continue;
            foreach (var c in root.GetProperty("Controls").EnumerateArray().Where(c => Number(c, "Section") == Number(section, "Id")))
            {
                if (c.TryGetProperty("Visible", out var visible) && !visible.GetBoolean()) continue;
                if (c.TryGetProperty("ParentVisible", out var parentVisible) && parentVisible.ValueKind == JsonValueKind.False) continue;
                var kind = Number(c, "ControlType");
                var source = Text(c, "ControlSource");
                var value = typeof(BriefingModel).GetProperty(source)?.GetValue(model);
                string text = kind == 100 ? Text(c, "Caption") : Format(value);
                if (source.StartsWith('=')) text = ""; // Unbound writing area; never evaluate Access expressions.
                var width = Number(c, "Width") / 15;
                var height = Number(c, "Height") / 15;
                if (width <= 0 || height <= 0) continue;
                FrameworkElement element;
                if (kind == 106)
                {
                    element = new Border { Width = Math.Min(width, 12), Height = Math.Min(height, 12),
                        BorderBrush = Brushes.Black, BorderThickness = new Thickness(.7),
                        Child = new TextBlock { Text = Convert.ToString(value)?.Trim() is "1" or "-1" ? "X" : "", FontSize = 10 } };
                }
                else
                {
                    if (kind == 110)
                        text = string.Join("\n", sections.Single(s => s.Titulo == "Atendentes").Dados.Rows.Cast<DataRow>().Select(r => Format(r[0])));
                    if (kind == 112) text = "";
                    var textBlock = new TextBlock
                    {
                        Text = text, FontFamily = new FontFamily(Text(c, "FontName", "Arial")),
                        FontSize = Number(c, "FontSize", 8) * 96 / 72,
                        FontWeight = Number(c, "FontWeight", 400) >= 700 ? FontWeights.Bold : FontWeights.Normal,
                        Foreground = Brush(c, "ForeColor", 0), TextWrapping = TextWrapping.Wrap,
                        TextAlignment = Number(c, "TextAlign") switch { 2 => TextAlignment.Center, 3 => TextAlignment.Right, _ => TextAlignment.Left }
                    };
                    element = new Border
                    {
                        Width = width, Height = height, Child = kind == 101 ? null : textBlock,
                        BorderThickness = new Thickness(Number(c, "BorderStyle") == 0 ? 0 : Math.Max(.5, Number(c, "BorderWidth") * 96 / 72)),
                        BorderBrush = Brush(c, "BorderColor", 0),
                        Background = Number(c, "BackStyle") == 1 ? Brush(c, "BackColor", 16777215) : Brushes.Transparent
                    };
                    if (kind == 112)
                    {
                        var visitors = new Grid();
                        visitors.ColumnDefinitions.Add(new ColumnDefinition());
                        visitors.ColumnDefinitions.Add(new ColumnDefinition());
                        foreach (DataRow visitor in sections.Single(s => s.Titulo == "Visitantes").Dados.Rows)
                        {
                            int index = visitors.RowDefinitions.Count;
                            visitors.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                            for (int i = 0; i < 2; i++)
                            {
                                var cell = new TextBlock { Text = Format(visitor[i]), FontSize = 10, TextWrapping = TextWrapping.Wrap };
                                Grid.SetRow(cell, index); Grid.SetColumn(cell, i); visitors.Children.Add(cell);
                            }
                        }
                        ((Border)element).Child = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
                            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                            Child = new Border { Width = width, Child = visitors } };
                    }
                    else if (kind != 101 && !string.IsNullOrEmpty(text))
                    {
                        textBlock.Measure(new Size(width, double.PositiveInfinity));
                        while (textBlock.DesiredSize.Height > height && textBlock.FontSize > 7)
                        {
                            textBlock.FontSize -= .5;
                            textBlock.Measure(new Size(width, double.PositiveInfinity));
                        }
                    }
                }
                Canvas.SetLeft(element, Number(c, "Left") / 15);
                Canvas.SetTop(element, sectionTop + Number(c, "Top") / 15);
                canvas.Children.Add(element);
            }
            sectionTop += Number(section, "Height") / 15;
        }
        var content = new PageContent();
        ((System.Windows.Markup.IAddChild)content).AddChild(page);
        document.Pages.Add(content);
        return document;
    }

    private static double Number(JsonElement e, string name, double fallback = 0) => e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : fallback;
    private static string Text(JsonElement e, string name, string fallback = "") => e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? fallback : fallback;
    private static Brush Brush(JsonElement e, string name, int fallback)
    {
        int value = (int)Number(e, name, fallback);
        return new SolidColorBrush(Color.FromRgb((byte)(value & 255), (byte)((value >> 8) & 255), (byte)((value >> 16) & 255)));
    }

    public static void Mostrar(Window? owner, IDocumentPaginatorSource document, string title)
    {
        CriarJanela(owner, document, title).Show();
    }

    public static Window CriarJanela(Window? owner, IDocumentPaginatorSource document, string title)
    {
        var paginator = document.DocumentPaginator;
        paginator.ComputePageCount();
        var page = new DocumentPageView { DocumentPaginator = paginator, PageNumber = 0,
            Margin = new Thickness(12), LayoutTransform = new ScaleTransform(1, 1) };
        var scroll = new ScrollViewer { Content = page, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Background = Brushes.LightGray };
        var toolbar = new ToolBar();
        Button Command(string name, string caption)
        {
            var button = new Button { Name = name, Content = caption, ToolTip = caption, Padding = new Thickness(8, 4, 8, 4) };
            toolbar.Items.Add(button);
            return button;
        }
        var print = Command("Imprimir", "Imprimir");
        toolbar.Items.Add(new Separator());
        var previous = Command("PaginaAnterior", "Anterior");
        var counter = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
        toolbar.Items.Add(counter);
        var next = Command("ProximaPagina", "Próxima");
        toolbar.Items.Add(new Separator());
        toolbar.Items.Add(new TextBlock { Text = "Zoom:", VerticalAlignment = VerticalAlignment.Center });
        var zoom = new ComboBox { Width = 85, Margin = new Thickness(6, 0, 6, 0),
            ItemsSource = new[] { "50%", "75%", "100%", "125%", "150%", "200%" }, SelectedIndex = 2, ToolTip = "Ampliação da página" };
        toolbar.Items.Add(zoom);
        void Refresh()
        {
            counter.Text = $"Página {page.PageNumber + 1} de {paginator.PageCount}";
            previous.IsEnabled = page.PageNumber > 0;
            next.IsEnabled = page.PageNumber + 1 < paginator.PageCount;
            scroll.ScrollToTop();
        }
        previous.Click += (_, _) => { page.PageNumber--; Refresh(); };
        next.Click += (_, _) => { page.PageNumber++; Refresh(); };
        zoom.SelectionChanged += (_, _) =>
        {
            var scale = int.Parse(((string)zoom.SelectedItem).TrimEnd('%'), CultureInfo.InvariantCulture) / 100d;
            page.LayoutTransform = new ScaleTransform(scale, scale);
        };
        var panel = new DockPanel();
        DockPanel.SetDock(toolbar, Dock.Top);
        panel.Children.Add(toolbar);
        panel.Children.Add(scroll);
        var window = new Window { Title = title, Content = panel, Owner = owner, Width = 1100, Height = 800,
            Language = System.Windows.Markup.XmlLanguage.GetLanguage("pt-BR"),
            WindowStartupLocation = WindowStartupLocation.CenterOwner };
        void Print()
        {
            try
            {
                var dialog = new PrintDialog();
                var ticket = dialog.PrintTicket ?? new System.Printing.PrintTicket();
                var size = paginator.GetPage(0).Size;
                ticket.PageOrientation = size.Width > size.Height
                    ? System.Printing.PageOrientation.Landscape
                    : System.Printing.PageOrientation.Portrait;
                ticket.PageMediaSize = new System.Printing.PageMediaSize(System.Printing.PageMediaSizeName.ISOA4);
                dialog.PrintTicket = ticket;
                if (dialog.ShowDialog() == true) dialog.PrintDocument(paginator, title);
            }
            catch (Exception ex)
            {
                MessageBox.Show(window, $"Não foi possível imprimir o relatório.\n{ex.Message}", "Impressão",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        print.Click += (_, _) => Print();
        window.CommandBindings.Add(new System.Windows.Input.CommandBinding(System.Windows.Input.ApplicationCommands.Print,
            (_, _) => Print()));
        Refresh();
        return window;
    }
}
