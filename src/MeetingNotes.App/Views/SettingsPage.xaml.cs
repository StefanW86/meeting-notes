using MeetingNotes.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace MeetingNotes.App.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        ViewModel = App.Services.GetRequiredService<SettingsViewModel>();
        Navigation = App.Services.GetRequiredService<SettingsNavigation>();
        InitializeComponent();
    }

    public SettingsViewModel ViewModel { get; }

    public SettingsNavigation Navigation { get; }

    // The field takes the next combination as it is pressed; Tab and Esc leave it.
    private void HotkeyBox_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Tab)
        {
            return;
        }

        e.Handled = true;
        if (e.Key == VirtualKey.Escape)
        {
            FocusManager.TryMoveFocus(FocusNavigationDirection.Next);
        }
        else if (!IsModifier(e.Key))
        {
            var modifiers = new List<string>();
            AddIfDown(modifiers, "Ctrl", VirtualKey.Control);
            AddIfDown(modifiers, "Alt", VirtualKey.Menu);
            AddIfDown(modifiers, "Shift", VirtualKey.Shift);
            if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows))
            {
                modifiers.Add("Win");
            }

            ViewModel.ChangeHotkeyCommand.Execute(string.Join('+', modifiers.Append(KeyName(e.Key))));
        }
    }

    private void HotkeyBox_LostFocus(object sender, RoutedEventArgs e) => ViewModel.DismissHotkeyErrorCommand.Execute(null);

    private static bool IsDown(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private static void AddIfDown(List<string> modifiers, string name, VirtualKey key)
    {
        if (IsDown(key))
        {
            modifiers.Add(name);
        }
    }

    private static bool IsModifier(VirtualKey key) => key is
        VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl
        or VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu
        or VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift
        or VirtualKey.LeftWindows or VirtualKey.RightWindows;

    private static string KeyName(VirtualKey key) =>
        key is >= VirtualKey.Number0 and <= VirtualKey.Number9 ? (key - VirtualKey.Number0).ToString() : key.ToString();
}
