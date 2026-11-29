using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUtauMobile.Services.Scripts;

namespace OpenUtauMobile.Controls;

/// <summary>
/// Dependency Manager 的“Scripts”标签页：按分类列出脚本目录，
/// 不兼容的脚本名称后带（NO COMPATIBLE）并变暗。目前只展示，不执行。
/// </summary>
public class ScriptCatalogList : UserControl
{
    public ScriptCatalogList()
    {
        StackPanel root = new() { Margin = new Thickness(16, 12), Spacing = 4 };
        root.Children.Add(new TextBlock
        {
            Text = "Synthesizer V Studio 2 Pro scripts by JF AVILES. The list is a catalog; running scripts is not available yet.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.7,
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 8),
        });
        foreach (string category in ScriptCatalog.Categories)
        {
            root.Children.Add(new TextBlock
            {
                Text = category,
                FontWeight = FontWeight.SemiBold,
                FontSize = 16,
                Margin = new Thickness(0, 12, 0, 4),
            });
            foreach (ScriptEntry script in ScriptCatalog.InCategory(category))
            {
                string subtitle = string.IsNullOrEmpty(script.Note) ? script.File : script.File + " · " + script.Note;
                root.Children.Add(new Border
                {
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)),
                    Padding = new Thickness(0, 8),
                    Opacity = script.Compatible ? 1 : 0.55,
                    Child = new StackPanel
                    {
                        Children =
                        {
                            new TextBlock { Text = script.DisplayTitle, FontSize = 14, TextWrapping = TextWrapping.Wrap },
                            new TextBlock { Text = subtitle, FontSize = 11, Opacity = 0.6, TextWrapping = TextWrapping.Wrap },
                        },
                    },
                });
            }
        }
        Content = new ScrollViewer { HorizontalAlignment = HorizontalAlignment.Stretch, Content = root };
    }
}
