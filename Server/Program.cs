using DarkCity.Server;
using DarkCity.Shared;

// Usage: DarkCityServer [port] [dataDir]
int port = args.Length > 0 && int.TryParse(args[0], out var p) ? p : Protocol.DefaultPort;
string dataDir = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "data");

var store = new CharacterStore(dataDir);
var missions = MissionCatalog.Load(Path.Combine(AppContext.BaseDirectory, "missions.json"));
var server = new GameServer(port, store, missions);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

Log.Info($"Dark City server starting on port {port}, data in {dataDir}");
await server.RunAsync(cts.Token);
store.SaveAll();
Log.Info("Server stopped.");
