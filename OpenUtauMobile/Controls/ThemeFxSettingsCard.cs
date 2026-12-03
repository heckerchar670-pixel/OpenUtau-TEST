using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;

namespace OpenUtauMobile.Controls;

/// <summary>
/// 设置页里的“Playback effects”卡片：开关、亮度、拖尾长度、粒子数量。
/// 绑定到 SettingsViewModel 的 ThemeFx* 属性，仅 OpenUtau 主题显示。
/// </summary>
public class ThemeFxSettingsCard : UserControl
{
    public ThemeFxSettingsCard()
    {
        StackPanel body = new() { Spacing = 8 };
        body.Children.Add(Title("Playback effects", "Glow, pitch trail and sparks while the song plays"));

        ToggleSwitch toggle = new() { OffContent = "", OnContent = "" };
        toggle.Bind(ToggleSwitch.IsCheckedProperty, new Binding("ThemeFxEnabled") { Mode = BindingMode.TwoWay });
        body.Children.Add(toggle);

        body.Children.Add(SliderRow("Brightness", "ThemeFxGlow", 0, 200, 5, "{0}%"));
        body.Children.Add(SliderRow("Pitch trail", "ThemeFxTrail", 240, 3840, 120, "{0} ticks"));
        body.Children.Add(SliderRow("Sparks", "ThemeFxParticles", 0, 80, 1, "{0}"));

        Border card = new() { Child = body };
        card.Classes.Add("SettingCard");
        Content = card;
    }

    private static Control Title(string title, string description)
    {
        TextBlock name = new() { Text = title };
        name.Classes.Add("SettingItemTitle");
        TextBlock desc = new() { Text = description, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        desc.Classes.Add("PlaceholderText");
        return new StackPanel { Spacing = 2, Children = { name, desc } };
    }

    private static Control SliderRow(string label, string property, double min, double max, double step, string format)
    {
        TextBlock header = new() { HorizontalAlignment = HorizontalAlignment.Left };
        header.Bind(TextBlock.TextProperty, new Binding(property) { StringFormat = label + ": " + format });
        Slider slider = new() { Minimum = min, Maximum = max, TickFrequency = step, IsSnapToTickEnabled = true };
        slider.Classes.Add("SettingSlider");
        slider.Bind(Slider.ValueProperty, new Binding(property) { Mode = BindingMode.TwoWay });
        return new StackPanel { Spacing = 2, Children = { header, slider } };
    }
}
