using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia.Automation;
using Avalonia.Controls;

namespace FullDex.Desktop;

/// <summary>
/// Announces a message to screen readers without moving the focus.
/// </summary>
/// <remarks>
/// On Windows, Avalonia reports a changed live region only after a screen reader has visited its text, which Narrator
/// has no reason to do, so FullDex asks Windows to announce the message instead. Elsewhere, the live region announces it.
/// </remarks>
internal static class ScreenReader
{
    // Values of NotificationKind and NotificationProcessing in uiautomationcore.h. Urgent messages are all read, as soon
    // as possible. Of the others, a newer message replaces one from the same source that hasn't been read yet.
    private const int NotificationKindOther = 4;
    private const int NotificationProcessingImportantAll = 0;
    private const int NotificationProcessingMostRecent = 3;

    /// <summary>
    /// Occurs when a message is announced, on every platform, so that tests can listen.
    /// </summary>
    public static event Action<string>? Announced;

    /// <summary>
    /// Gets the wait before a message is announced, so that the action behind it has moved the focus. A screen reader
    /// stops reading when the focus moves.
    /// </summary>
    public static TimeSpan Delay { get; } = TimeSpan.FromMilliseconds(150);

    /// <summary>
    /// Gets the live setting of a text that <see cref="Announce"/> also announces, so that no message is read twice.
    /// </summary>
    public static AutomationLiveSetting LiveSetting { get; } =
        OperatingSystem.IsWindows() ? AutomationLiveSetting.Off : AutomationLiveSetting.Polite;

    /// <summary>
    /// Announces a message on Windows. Elsewhere, or when the window isn't a native one, it only raises <see cref="Announced"/>.
    /// </summary>
    /// <param name="window">The window that the message is about.</param>
    /// <param name="message">The message.</param>
    /// <param name="isUrgent">Whether the message interrupts what the screen reader is reading, as an error does.</param>
    /// <param name="source">What the message comes from. A newer message replaces an unread one from the same source.</param>
    public static void Announce(Window window, string message, bool isUrgent, object source)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrEmpty(message))
        {
            return;
        }

        Announced?.Invoke(message);
        // Windows 10 version 1709 added the announcements.
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 16299)
            && window.TryGetPlatformHandle() is { HandleDescriptor: "HWND", Handle: not 0 } handle)
        {
            RaiseNotification(handle.Handle, message, isUrgent, $"FullDex.{RuntimeHelpers.GetHashCode(source)}");
        }
    }

    // Failing to announce only leaves the message on screen, so the result doesn't matter.
    [SupportedOSPlatform("windows10.0.16299")]
    private static void RaiseNotification(nint window, string message, bool isUrgent, string activity) =>
        _ = UiaRaiseNotificationEvent(
            new WindowProvider(window),
            NotificationKindOther,
            isUrgent ? NotificationProcessingImportantAll : NotificationProcessingMostRecent,
            message,
            activity);

    [DllImport("uiautomationcore.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int UiaHostProviderFromHwnd(nint window, out IRawElementProviderSimple? provider);

    [DllImport("uiautomationcore.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int UiaRaiseNotificationEvent(
        IRawElementProviderSimple provider,
        int kind,
        int processing,
        [MarshalAs(UnmanagedType.BStr)] string message,
        [MarshalAs(UnmanagedType.BStr)] string activity);

    // The interface of UIAutomationCore.h, with its members in the same order. Avalonia's own isn't public.
    [ComImport]
    [ComVisible(true)]
    [Guid("d6dd68d1-86fd-4332-8666-9abedea2d24c")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IRawElementProviderSimple
    {
        int ProviderOptions { get; }

        [return: MarshalAs(UnmanagedType.IUnknown)]
        object? GetPatternProvider(int patternId);

        object? GetPropertyValue(int propertyId);

        IRawElementProviderSimple? HostRawElementProvider { get; }
    }

    // Names the window as the source of an announcement. With Windows' own provider for the window as the source,
    // UiaRaiseNotificationEvent returns success but delivers nothing, and so it does when ProviderOptions says that this
    // provider is a client-side one.
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    private sealed class WindowProvider(nint window) : IRawElementProviderSimple
    {
        // ProviderOptions_ServerSideProvider and ProviderOptions_UseComThreading.
        public int ProviderOptions => 0x2 | 0x20;

        public IRawElementProviderSimple? HostRawElementProvider =>
            UiaHostProviderFromHwnd(window, out var provider) >= 0 ? provider : null;

        public object? GetPatternProvider(int patternId) => null;

        public object? GetPropertyValue(int propertyId) => null;
    }
}
