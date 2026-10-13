using Comercial.DataBase;
using Microsoft.EntityFrameworkCore;
using Producao;
using Comercial.Services;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Telerik.Windows.Controls;

namespace Comercial;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    DataBaseSettings BaseSettings = DataBaseSettings.Instance;

    public MainWindow()
    {
        InitializeComponent();
        
        StyleManager.ApplicationTheme = new Office2016Theme();

        txtUsername.Text = BaseSettings.Username;
        txtDataBase.Text = BaseSettings.Database;
    }

    public void adicionarFilho(object filho, string title, string name)
    {
        var pane = radDocking.Panes.FirstOrDefault(p =>
            string.Equals(p.Tag as string, name, StringComparison.OrdinalIgnoreCase));
        if (pane == null)
        {
            if (filho is not FrameworkElement content) return;
            pane = new RadPane { Header = title, Tag = name, Content = content, CanFloat = false };
            documentGroup.Items.Add(pane);
        }
        pane.IsHidden = false;
        pane.IsSelected = true;
        pane.IsActive = true;
    }

    private void OnPaneClose(object sender, Telerik.Windows.Controls.Docking.StateChangeEventArgs e)
    {
        foreach (var pane in e.Panes.ToList())
            pane.RemoveFromParent();
    }

    private void CloseDocuments()
    {
        foreach (var pane in radDocking.Panes.ToList())
            pane.RemoveFromParent();
    }

    private void OnAlterarUsuario(object sender, MouseButtonEventArgs e)
    {
        Login window = new();
        window.ShowDialog();

        try
        {
            txtUsername.Text = BaseSettings.Username;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private void Image_MouseDown(object sender, MouseButtonEventArgs e)
    {
        RadWindow.Prompt(new DialogParameters()
        {
            Header = "Ano Sistema",
            Content = "Alterar o Ano do Sistema",
            Closed = (object sender, WindowClosedEventArgs e) =>
            {
                if (e.PromptResult != null)
                {
                    BaseSettings.Database = e.PromptResult;
                    txtDataBase.Text = BaseSettings.Database;
                    CloseDocuments();
                }
            }
        });
    }

    private async void OnApresentcaoPPTClick(object sender, RoutedEventArgs e)
    {
        try
        {

            using Context context = new();

            Application.Current.Dispatcher.Invoke(() => { Mouse.OverrideCursor = Cursors.Wait; });

            var temas = await context.PropostaViewQuadroPrecos.AsNoTracking().Where(x => x.sigla == "BOR").GroupBy(x => x.tema).Select(x => x.Key).ToListAsync();

            using var presentation = new PowerPointTemplate(BaseSettings.ResolveModeloPath("BASE.pptx"));
            foreach (var tema in temas)
            {
                presentation.AddSlide(0);
                var slide = presentation.AddSlide(1);
                PowerPointTemplate.SetText(slide, 0, tema);
                var locais = await context.PropostaViewQuadroPrecos.AsNoTracking()
                    .Where(x => x.sigla == "BOR" && x.tema == tema)
                    .GroupBy(x => x.localitem).Select(x => x.Key).ToListAsync();
                foreach (var local in locais)
                {
                    var itemSlide = presentation.AddSlide(2);
                    PowerPointTemplate.SetText(itemSlide, 0, local);
                    PowerPointTemplate.AddPng(itemSlide, Path.Combine(AppContext.BaseDirectory, "imagem_1.png"),
                        85.322992125984257, 87.023779527559057, 1269.356220472441, 714.04834645669291);
                }
            }
            presentation.AddSlide(5);
            presentation.AddSlide(6);
            var destino = BaseSettings.ResolveImpressosPath("ApresentacaoComLayoutPersonalizado.pptx");
            presentation.Save(destino);

            Application.Current.Dispatcher.Invoke(() => { Mouse.OverrideCursor = null; });

            MessageBox.Show("APRENTAÇÃO PPT GERADA COM SUCESSO!!!");

            Process.Start(new ProcessStartInfo(destino) { UseShellExecute = true });

        }
        catch (DbUpdateException ex)
        {
            Application.Current.Dispatcher.Invoke(() => { Mouse.OverrideCursor = null; });
            MessageBox.Show($"Erro: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)  // Para qualquer outro erro
        {
            Application.Current.Dispatcher.Invoke(() => { Mouse.OverrideCursor = null; });
            MessageBox.Show($"Erro: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
