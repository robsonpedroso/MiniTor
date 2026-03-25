using System.Net.Http;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace MiniTor.UI;

public partial class MainForm : Form
{
    public MainForm()
    {
        InitializeComponent();
    }

    private async void btnGo_Click_1(object sender, EventArgs e)
    {
        var url = txtUrl.Text;

        if (!url.StartsWith("http"))
            url = "http://" + url;

        lblStatus.Text = "Conectando via MiniTor...";

        try
        {
            var handler = new HttpClientHandler
            {
                Proxy = new System.Net.WebProxy("http://127.0.0.1:8080"),
                UseProxy = true
            };

            using var client = new HttpClient(handler);

            _ = await client.GetStringAsync(url);

            var proxyEnvOptions = new CoreWebView2EnvironmentOptions
            {
                AdditionalBrowserArguments = "--proxy-server=http://127.0.0.1:8080"
            };

            if (webView21.CoreWebView2 == null)
            {
                // WebView2 API (WinForms) nesta versão: CreateAsync(userDataFolder, browserExecutableFolder, options)
                var env = await CoreWebView2Environment.CreateAsync(null, null, proxyEnvOptions);
                await webView21.EnsureCoreWebView2Async(env);
            }
            webView21.CoreWebView2!.Navigate(url);

            lblStatus.Text = "Conectado via circuito onion 🧅";
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Erro: " + ex.Message;
        }
    }
}