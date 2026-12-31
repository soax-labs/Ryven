namespace Bloxstrap;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // The session helper needs no WPF application, themes or window resources.
        if (args is [Utility.MultiInstance.Argument])
            Utility.MultiInstance.Hold();
        else
            App.Main();
    }
}
