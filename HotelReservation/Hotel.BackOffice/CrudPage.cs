using System.Windows;
using System.Windows.Controls;
using Hotel.Data.Services;

namespace Hotel.BackOffice;

/// <summary>Page de liste générique : recherche, filtre, tri (en-têtes de colonnes) et pagination.</summary>
public class CrudPage<T> where T : class
{
    // (recherche, filtre, page, taille) -> (éléments, total)
    public Func<string, string, int, int, (List<T> Items, int Total)> Load;
    public string[] Filters;
    public string FilterLabel = "Filtre :";
    public Action Add;
    public Action<T> Edit;
    public Action<T> Delete;
    public string DeleteLabel = "Supprimer";
    public List<(string Label, Action<T> Do)> RowActions = new();
    public List<(string Label, Action Do)> GlobalActions = new();
    public int PageSize = 10;

    private DataGrid grid;
    private TextBox search;
    private ComboBox filter;
    private TextBlock pageText;
    private int page = 1, pages = 1;

    public FrameworkElement Build()
    {
        var root = new DockPanel { Margin = new Thickness(8) };

        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(bar, Dock.Top);
        search = new TextBox { Width = 200, Padding = new Thickness(4), Margin = new Thickness(0, 0, 6, 0), ToolTip = "Rechercher..." };
        search.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) { page = 1; Refresh(); } };
        bar.Children.Add(search);
        if (Filters != null)
        {
            bar.Children.Add(new TextBlock { Text = FilterLabel, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0) });
            filter = new ComboBox { Width = 130, Margin = new Thickness(0, 0, 6, 0) };
            filter.ItemsSource = new[] { "Tous" }.Concat(Filters).ToList();
            filter.SelectedIndex = 0;
            filter.SelectionChanged += (s, e) => { page = 1; Refresh(); };
            bar.Children.Add(filter);
        }
        AddButton(bar, "Rechercher", () => { page = 1; Refresh(); });
        if (Add != null) AddButton(bar, "Ajouter", () => { Safe(Add); Refresh(); });
        if (Edit != null) AddButton(bar, "Modifier", () => WithSelection(Edit));
        if (Delete != null) AddButton(bar, DeleteLabel, () => WithSelection(Delete));
        foreach (var a in RowActions) { var act = a; AddButton(bar, act.Label, () => WithSelection(act.Do)); }
        foreach (var a in GlobalActions) { var act = a; AddButton(bar, act.Label, () => { Safe(act.Do); Refresh(); }); }
        root.Children.Add(bar);

        var pager = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(pager, Dock.Bottom);
        AddButton(pager, "◀ Précédent", () => { if (page > 1) { page--; Refresh(); } });
        pageText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0) };
        pager.Children.Add(pageText);
        AddButton(pager, "Suivant ▶", () => { if (page < pages) { page++; Refresh(); } });
        root.Children.Add(pager);

        grid = new DataGrid { IsReadOnly = true, AutoGenerateColumns = true, SelectionMode = DataGridSelectionMode.Single, CanUserAddRows = false };
        root.Children.Add(grid);

        Refresh();
        return root;
    }

    public void Refresh()
    {
        try
        {
            string f = filter != null && filter.SelectedIndex > 0 ? (string)filter.SelectedItem : null;
            var (items, total) = Load(search.Text.Trim(), f, page, PageSize);
            pages = Paging.PageCount(total, PageSize);
            if (page > pages) { page = pages; (items, total) = Load(search.Text.Trim(), f, page, PageSize); }
            grid.ItemsSource = items;
            pageText.Text = $"Page {page} / {pages}   —   {total} élément(s)";
        }
        catch (Exception ex) { Report(ex); }
    }

    private void WithSelection(Action<T> action)
    {
        if (grid.SelectedItem is not T item) { MessageBox.Show("Sélectionnez d'abord une ligne."); return; }
        Safe(() => action(item));
        Refresh();
    }

    private static void AddButton(Panel p, string text, Action onClick)
    {
        var b = new Button { Content = text, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 4) };
        b.Click += (s, e) => onClick();
        p.Children.Add(b);
    }

    private static void Safe(Action a)
    {
        try { a(); } catch (Exception ex) { Report(ex); }
    }

    private static void Report(Exception ex)
    {
        AppLogger.Error("Erreur dans l'interface", ex);
        var msg = ex.InnerException?.Message ?? ex.Message;
        MessageBox.Show(msg, "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
