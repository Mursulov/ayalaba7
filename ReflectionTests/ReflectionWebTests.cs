using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

public class ReflectionWebTests
{
    [Fact]
    public async Task RootEndpoint_ReturnsText()
    {
        using var proc = System.Diagnostics.Process.Start("dotnet", "run --project ReflectionWebApp/ReflectionWebApp.csproj --urls=http://localhost:5000");
        await Task.Delay(2000);
        var http = new HttpClient();
        var res = await http.GetStringAsync("http://localhost:5000/");
        Assert.Contains("Reflection DB Viewer", res);
        proc?.Kill();
    }
}
