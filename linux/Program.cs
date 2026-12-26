using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Media;

namespace LanMessenger;

internal static class Program
{
    public static string DataDirectory {get;private set;}="";
    // The one version number is in the project file.
    public static readonly string Version=typeof(Program).Assembly.GetName().Version!.ToString(3);
    [STAThread]
    public static int Main(string[] args)
    {
        // Restrict newly created identity/history/temporary files before starting workers.
        if(OperatingSystem.IsLinux())umask(0x3f);
        DataDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"lan-messenger");
        var index=Array.IndexOf(args,"--data-dir");
        if(index>=0&&index+1<args.Length)DataDirectory=Path.GetFullPath(args[index+1]);
        Directory.CreateDirectory(DataDirectory);
        if(args.Contains("--self-test"))return LinuxChecks.Run(DataDirectory).GetAwaiter().GetResult();
        if(args.Contains("--engine"))return LinuxChecks.Engine(DataDirectory,args).GetAwaiter().GetResult();
        FileStream instance;
        try{instance=new FileStream(Path.Combine(DataDirectory,"instance.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
        catch(IOException){Console.Error.WriteLine("LAN Messenger is already running for this profile.");return 2;}
        using(instance){Build().StartWithClassicDesktopLifetime(args);return 0;}
    }
    [System.Runtime.InteropServices.DllImport("libc")]static extern uint umask(uint mask);
    public static AppBuilder Build()=>AppBuilder.Configure<LinuxApp>().UsePlatformDetect().WithInterFont().LogToTrace();
}
public sealed class LinuxApp : Application
{
    public override void Initialize(){Styles.Add(new FluentTheme());RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Light;}
    public override void OnFrameworkInitializationCompleted(){
        if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)desktop.MainWindow=new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
