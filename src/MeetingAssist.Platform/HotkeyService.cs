using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Settings;
using Windows.System;

namespace MeetingAssist.Platform;

/// <summary>Registers the global shortcut for a hidden message window on the creating thread, whose message loop delivers it.</summary>
public sealed unsafe partial class HotkeyService : IHotkeyService, IDisposable
{
    private const uint WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;
    private static readonly IntPtr HwndMessage = new(-3);
    private static readonly ConcurrentDictionary<IntPtr, HotkeyService> Services = new();
    private static readonly Lazy<IntPtr> ClassName = new(RegisterWindowClass);

    private readonly IntPtr _window;

    // Two ids: the new shortcut is registered before the old one is freed, so a busy one leaves the old in place.
    private int _id = 1;

    public HotkeyService()
    {
        _window = CreateWindowExW(0, ClassName.Value, IntPtr.Zero, 0, 0, 0, 0, 0, HwndMessage, IntPtr.Zero, GetModuleHandleW(IntPtr.Zero), IntPtr.Zero);
        if (_window == IntPtr.Zero)
        {
            throw new Win32Exception();
        }

        Services[_window] = this;
    }

    public event EventHandler? Pressed;

    public event EventHandler? RegisteredChanged;

    public Hotkey? Registered { get; private set; }

    public HotkeyRegistration TryRegister(Hotkey hotkey)
    {
        if (hotkey == Registered)
        {
            return HotkeyRegistration.Registered;
        }

        var newId = 3 - _id;
        if (VirtualKeyOf(hotkey.Key) is not { } key || !RegisterHotKey(_window, newId, Modifiers(hotkey.Modifiers), key))
        {
            return HotkeyRegistration.InUse;
        }

        if (Registered is not null)
        {
            UnregisterHotKey(_window, _id);
        }

        _id = newId;
        Registered = hotkey;
        RegisteredChanged?.Invoke(this, EventArgs.Empty);
        return HotkeyRegistration.Registered;
    }

    public void Unregister()
    {
        if (Registered is not null)
        {
            UnregisterHotKey(_window, _id);
            Registered = null;
            RegisteredChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        Unregister();
        Services.TryRemove(_window, out _);
        DestroyWindow(_window);
    }

    /// <summary>Key names as the settings page stores them: VirtualKey names, digits as "0" to "9".</summary>
    private static uint? VirtualKeyOf(string key) =>
        key.Length == 1 && char.IsAsciiDigit(key[0]) ? key[0]
        : !char.IsAsciiDigit(key[0]) && Enum.TryParse<VirtualKey>(key, ignoreCase: true, out var virtualKey) ? (uint)virtualKey
        : null;

    private static uint Modifiers(HotkeyModifiers modifiers) =>
        ModNoRepeat
        | (modifiers.HasFlag(HotkeyModifiers.Alt) ? 0x1u : 0)
        | (modifiers.HasFlag(HotkeyModifiers.Ctrl) ? 0x2u : 0)
        | (modifiers.HasFlag(HotkeyModifiers.Shift) ? 0x4u : 0)
        | (modifiers.HasFlag(HotkeyModifiers.Win) ? 0x8u : 0);

    private static IntPtr RegisterWindowClass()
    {
        var name = Marshal.StringToHGlobalUni("MeetingAssist.HotkeyWindow");
        var windowClass = new WindowClass
        {
            Size = (uint)sizeof(WindowClass),
            WindowProcedure = &WindowProcedure,
            Instance = GetModuleHandleW(IntPtr.Zero),
            ClassName = name,
        };
        if (RegisterClassExW(&windowClass) == 0)
        {
            throw new Win32Exception();
        }

        return name;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static IntPtr WindowProcedure(IntPtr window, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == WmHotkey && Services.TryGetValue(window, out var service))
        {
            service.Pressed?.Invoke(service, EventArgs.Empty);
            return IntPtr.Zero;
        }

        return DefWindowProcW(window, message, wParam, lParam);
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(IntPtr window, int id);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial ushort RegisterClassExW(WindowClass* windowClass);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial IntPtr CreateWindowExW(
        uint extendedStyle, IntPtr className, IntPtr windowName, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyWindow(IntPtr window);

    [LibraryImport("user32.dll")]
    private static partial IntPtr DefWindowProcW(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [LibraryImport("kernel32.dll")]
    private static partial IntPtr GetModuleHandleW(IntPtr moduleName);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowClass
    {
        public uint Size;
        public uint Style;
        public delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, IntPtr> WindowProcedure;
        public int ClassExtra;
        public int WindowExtra;
        public IntPtr Instance;
        public IntPtr Icon;
        public IntPtr Cursor;
        public IntPtr Background;
        public IntPtr MenuName;
        public IntPtr ClassName;
        public IntPtr SmallIcon;
    }
}
