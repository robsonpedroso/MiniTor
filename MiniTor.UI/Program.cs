using MiniTor.UI;
using System.Diagnostics;

ApplicationConfiguration.Initialize();

// sobe proxy automaticamente
Process.Start(new ProcessStartInfo
{
    FileName = "dotnet",
    Arguments = "run --project ../MiniTor.Proxy",
    CreateNoWindow = true,
    UseShellExecute = false
});

StartNodes();

Application.Run(new MainForm());


void StartNodes()
{
    int[] ports = { 5000, 5001, 5002 };

    foreach (var port in ports)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project ../MiniTor.Node {port}",
            CreateNoWindow = true,
            UseShellExecute = false
        });
    }
}