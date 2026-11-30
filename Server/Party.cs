namespace DarkCity.Server;

/// <summary>Group of up to Protocol.MaxPartySize players: shared chat, shared mission credit, no friendly fire.</summary>
public class Party
{
    public string LeaderId;
    public readonly List<Session> Members = new();
    public bool Contains(Session s) => Members.Contains(s);
}
