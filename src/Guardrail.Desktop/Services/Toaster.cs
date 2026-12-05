using System.Windows;

namespace Guardrail.Services;

/// <summary>Shows the little message at the bottom of the window.</summary>
public static class Toaster
{
    public static void Show(string message) => MainWindow.Instance?.ShowToast(message);
}
