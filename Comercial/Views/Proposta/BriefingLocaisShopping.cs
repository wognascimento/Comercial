using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Telerik.Windows.Controls;

namespace Comercial.Views.Proposta;

public sealed class BriefingLocaisShopping : UserControl
{
    private readonly StackPanel sections = new() { Margin = new Thickness(12) };
    private readonly ScrollViewer scroll;

    public BriefingLocaisShopping()
    {
        scroll = new ScrollViewer
        {
            Content = sections,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Content = scroll;
    }

    public void Limpar()
    {
        sections.Children.Clear();
        scroll.ScrollToTop();
    }

    public void Carregar(DataTable table, string? tipoEvento)
    {
        Limpar();
        foreach (DataRow row in table.Rows)
        {
            if (table.Rows.Count > 1)
                sections.Children.Add(new TextBlock
                {
                    Text = $"Detalhe {Texto(row, "codlinhadetalhe")}",
                    FontWeight = FontWeights.Bold, Margin = new Thickness(0, 12, 0, 8)
                });
            AdicionarLocal(row, "Praça", "praca", "obspraca",
                tipoEvento == "FUNCUBE" ? [] :
                [
                    ("m2_cenario", "Área do cenário (m²)"), ("m2_cenario_definido_por", "Definido por"),
                    ("m2_trilha", "Área da trilha (m²)"), ("m2_trilha_definido_por", "Definido por"),
                    ("m2_cenario_total", "Área total do cenário (m²)"), ("m2_cenario_total_definido_por", "Definido por"),
                    ("pa", "P. A. / altura total"), ("pa_definido_por", "Definido por"),
                    ("construcao", "Construção"), ("interativos", "Interativos"),
                    ("brinquedos", "Brinquedos"), ("outros_elementos", "Outros elementos")
                ]);
            if (tipoEvento == "FUNCUBE") continue;
            AdicionarLocal(row, "Trono", "trono", "obstrono",
                [("trono_m2_cenario_total", "Área total do cenário (m²)"), ("trono_m2_cenario_total_definido_por", "Definido por")]);
            AdicionarLocal(row, "Mini Cenário", "minicenario", "obsminicenario",
                [("mini_cenario_m2_total", "Área total (m²)"), ("mini_cenario_m2_definido_por", "Definido por")]);
            AdicionarLocal(row, "Presépio", "presepio", "obspresepio", []);
            AdicionarLocal(row, "Vão", "vao", "obsvao",
                [("vao_numero_enfeites", "Número de enfeites"), ("vao_numero_enfeites_definido_por", "Definido por")]);
            AdicionarLocal(row, "Teto Mall", "tetomall", "obstetomall",
                [("teto_numero_enfeites", "Número de enfeites"), ("teto_numero_enfeites_definido_por", "Definido por")]);
            AdicionarLocal(row, "Piso Mall", "pisomall", "obspisomall",
                [("piso_mall_numero_enfeites", "Número de enfeites"), ("piso_mall_numero_enfeites_defnido_por", "Definido por")]);
            AdicionarLocal(row, "Balaustrada", "balaustrada", "obsbalaustrada",
                [("balaustrada_numero_enfeites", "Número de enfeites"), ("balaustrada_numero_enfeites_definido_por", "Definido por")]);
            AdicionarLocal(row, "Coluna", "coluna", "obscoluna",
                [("coluna_numero_enfeites", "Número de enfeites"), ("coluna_numero_enfeites_defnido_por", "Definido por")]);
            AdicionarLocal(row, "Área Externa", "fachada", "obsfachada", []);
        }
    }

    private void AdicionarLocal(DataRow row, string titulo, string flag, string observacao,
        (string Campo, string Rotulo)[] campos)
    {
        var section = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        var heading = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        heading.Children.Add(new TextBlock
        {
            Text = titulo, FontSize = 14, FontWeight = FontWeights.SemiBold,
            Width = 165, VerticalAlignment = VerticalAlignment.Center
        });
        var value = Texto(row, flag).Trim();
        heading.Children.Add(new RadioButton
        {
            Content = "Não", IsChecked = value == "0", IsEnabled = false, Margin = new Thickness(0, 4, 16, 4)
        });
        heading.Children.Add(new RadioButton
        {
            Content = "Sim", IsChecked = value is "1" or "-1", IsEnabled = false, Margin = new Thickness(0, 4, 0, 4)
        });
        section.Children.Add(heading);
        var fields = new WrapPanel();
        foreach (var (campo, rotulo) in campos)
        {
            var field = new StackPanel { Width = 230, Margin = new Thickness(0, 0, 12, 8) };
            field.Children.Add(new TextBlock { Text = rotulo, Margin = new Thickness(0, 0, 0, 4) });
            field.Children.Add(new RadWatermarkTextBox { Text = Texto(row, campo), IsReadOnly = true, MinHeight = 28 });
            fields.Children.Add(field);
        }
        section.Children.Add(fields);
        section.Children.Add(new TextBlock { Text = $"Observações: {titulo}", Margin = new Thickness(0, 0, 0, 4) });
        section.Children.Add(new RadWatermarkTextBox
        {
            Text = Texto(row, observacao), IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 70,
            VerticalContentAlignment = VerticalAlignment.Top,
            Padding = new Thickness(6)
        });
        section.Children.Add(new Border
        {
            Background = Brushes.LightGray, Height = 1, Margin = new Thickness(0, 16, 0, 0)
        });
        sections.Children.Add(section);
    }

    private static string Texto(DataRow row, string campo)
    {
        if (!row.Table.Columns.Contains(campo) || row.IsNull(campo)) return "";
        return Convert.ToString(row[campo], CultureInfo.GetCultureInfo("pt-BR")) ?? "";
    }
}
