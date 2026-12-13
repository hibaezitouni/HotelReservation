using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Hotel.BackOffice;

public class Field
{
    public string Label;
    public string Value = "";
    public string[] Choices;
    public bool IsPassword, IsFile, IsDate;
    public Field(string label, string value = "") { Label = label; Value = value ?? ""; }
}

/// <summary>Petite boîte de dialogue générique construite en code (formulaires d'ajout / modification).</summary>
public static class FormDialog
{
    public static bool Show(string title, List<Field> fields)
    {
        var w = new Window
        {
            Title = title, Width = 430, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, ResizeMode = ResizeMode.NoResize
        };
        var panel = new StackPanel { Margin = new Thickness(18) };
        var controls = new List<Control>();

        foreach (var f in fields)
        {
            panel.Children.Add(new TextBlock { Text = f.Label, Margin = new Thickness(0, 6, 0, 2) });
            Control c;
            if (f.Choices != null)
            {
                var cb = new ComboBox { ItemsSource = f.Choices };
                cb.SelectedItem = f.Choices.Contains(f.Value) ? f.Value : f.Choices.FirstOrDefault();
                c = cb;
            }
            else if (f.IsDate)
            {
                c = new DatePicker { SelectedDate = DateTime.TryParse(f.Value, out var d) ? d : DateTime.Today };
            }
            else if (f.IsPassword) c = new PasswordBox { Padding = new Thickness(3) };
            else
            {
                var tb = new TextBox { Text = f.Value, Padding = new Thickness(3) };
                c = tb;
                if (f.IsFile)
                {
                    panel.Children.Add(tb);
                    var browse = new Button { Content = "Parcourir...", Margin = new Thickness(0, 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 2, 8, 2) };
                    browse.Click += (s, e) =>
                    {
                        var dlg = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg" };
                        if (dlg.ShowDialog() == true) tb.Text = dlg.FileName;
                    };
                    panel.Children.Add(browse);
                    controls.Add(c);
                    continue;
                }
            }
            panel.Children.Add(c);
            controls.Add(c);
        }

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var ok = new Button { Content = "Valider", Width = 90, Padding = new Thickness(4), IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Annuler", Width = 90, Padding = new Thickness(4), IsCancel = true };
        ok.Click += (s, e) => { w.DialogResult = true; };
        buttons.Children.Add(ok); buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        w.Content = panel;

        if (w.ShowDialog() != true) return false;

        for (int i = 0; i < fields.Count; i++)
        {
            fields[i].Value = controls[i] switch
            {
                ComboBox cb => cb.SelectedItem as string ?? "",
                DatePicker dp => dp.SelectedDate?.ToString("yyyy-MM-dd") ?? "",
                PasswordBox pb => pb.Password,
                TextBox tb => tb.Text.Trim(),
                _ => ""
            };
        }
        return true;
    }

    /// <summary>Extrait l'identifiant d'un choix de la forme "12 - libellé".</summary>
    public static int IdOf(string choice) => int.Parse(choice.Split(" - ")[0]);
}
