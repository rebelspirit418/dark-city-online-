using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;
using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>One connected client. Reads JSON lines, queues outgoing lines on a bounded channel.</summary>
public class Session
{
    public string Id { get; } = Guid.NewGuid().ToString("N")[..12];
    public Account Account { get; set; }
    public bool HelloOk { get; set; }
    public bool InWorld => Account?.character != null && Account.character.faction != null && Account.character.faction != Faction.None;

    public float X, Y, Z, Yaw, Speed;
    public string Anim = "idle";
    public float Health = 100f;
    public DateTime LastMoveAt = DateTime.UtcNow;
    public DateTime LastChatAt = DateTime.MinValue;
    public DateTime LastAttackAt = DateTime.MinValue;
    public DateTime LastSeen = DateTime.UtcNow;
    public int Strikes;

    // Rate limiting
    public int MsgThisSecond;
    public long MsgSecond;
    public readonly Queue<DateTime> RecentKills = new();

    // Social
    public Party Party;
    public string PendingPartyFrom;       // session id that invited us
    public string PendingDuelFrom;        // session id that challenged us
    public string DuelWith;               // session id of current duel opponent
    public bool IsAdmin;

    readonly TcpClient _tcp;
    readonly Channel<string> _out = Channel.CreateBounded<string>(new BoundedChannelOptions(256) { FullMode = BoundedChannelFullMode.DropOldest });

    public Session(TcpClient tcp)
    {
        _tcp = tcp;
        _tcp.NoDelay = true;
    }

    public string Remote => _tcp.Client.RemoteEndPoint?.ToString() ?? "?";

    public void Send<T>(T msg) => _out.Writer.TryWrite(Json.Write(msg));
    public void SendRaw(string line) => _out.Writer.TryWrite(line);

    public async Task RunAsync(Func<Session, string, Task> onLine, CancellationToken ct)
    {
        var stream = _tcp.GetStream();
        var writerTask = WriteLoop(stream, ct);
        try
        {
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var buffer = new StringBuilder();
            char[] chunk = new char[4096];
            while (!ct.IsCancellationRequested)
            {
                int n = await reader.ReadAsync(chunk.AsMemory(), ct);
                if (n == 0) break;
                for (int i = 0; i < n; i++)
                {
                    char c = chunk[i];
                    if (c == '\n')
                    {
                        string line = buffer.ToString().Trim();
                        buffer.Clear();
                        if (line.Length > 0) await onLine(this, line);
                    }
                    else
                    {
                        buffer.Append(c);
                        if (buffer.Length > Protocol.MaxLineBytes) throw new InvalidDataException("line too long");
                    }
                }
            }
        }
        finally
        {
            _out.Writer.TryComplete();
            try { await writerTask; } catch { }
            _tcp.Close();
        }
    }

    async Task WriteLoop(NetworkStream stream, CancellationToken ct)
    {
        var writer = new StreamWriter(stream, new UTF8Encoding(false)) { NewLine = "\n" };
        await foreach (var line in _out.Reader.ReadAllAsync(ct))
        {
            await writer.WriteLineAsync(line);
            if (_out.Reader.Count == 0) await writer.FlushAsync();
        }
    }

    public void Kick() { try { _tcp.Close(); } catch { } }
}
