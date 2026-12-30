// The other side of sample/sync/syncframework.sh, made only of SyncFramework's own classes.
//   dotnet syncframework.dll                                   the server, on ASPNETCORE_URLS
//   dotnet syncframework.dll push <server> <identity> <operation as text>
//   dotnet syncframework.dll fetch <server> <identity>         prints what the others pushed
using System.Text;
using BIT.Data.Sync;
using BIT.Data.Sync.AspNetCore.Controllers;
using BIT.Data.Sync.Client;
using BIT.Data.Sync.Server;
using Microsoft.AspNetCore.Mvc;

if (args.Length >= 3)
{
    var client = new SyncFrameworkHttpClient(args[1].TrimEnd('/') + "/", "sangre");
    if (args[0] == "push")
    {
        var pushed = await client.PushAsync(new IDelta[] { new Delta(args[2], Encoding.UTF8.GetBytes(args[3])) });
        Console.WriteLine(pushed.Success ? $"  the server took {pushed.ProcessedDeltasIds.Count} delta" : "  refused: " + pushed.Message);
    }
    else
    {
        var fetched = await client.FetchAsync("0", args[2]);
        if (!fetched.Success) Console.WriteLine("  refused: " + fetched.Message);
        foreach (var delta in fetched.Deltas) Console.WriteLine($"  from {delta.Identity}: {Encoding.UTF8.GetString(delta.Operation)}");
    }
    return;
}
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Services.AddControllers();
builder.Services.AddSyncServerWithMemoryNode("sangre");
var app = builder.Build();
app.MapControllers();
app.Run();

[ApiController]
[Route("[controller]")]
public class SyncController : SyncControllerBase
{
    public SyncController(ILogger<SyncControllerBase> logger, ISyncFrameworkServer server) : base(logger, server) { }
}
