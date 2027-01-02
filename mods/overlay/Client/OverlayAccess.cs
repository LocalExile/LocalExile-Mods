using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

/// <summary>What a page or button depends on beyond the client itself.</summary>
internal enum Need : byte
{
    None,
    /// <summary>An answering server overlay.</summary>
    Server,
    /// <summary>Running commands: through the server overlay, or as chat when the server has none.</summary>
    Commands,
    /// <summary>The server overlay's command permission, with no chat fallback.</summary>
    Gm,
    Travel,
    CharacterEdits,
    Teleport,
    Packets,
    ActionTiming,
}

internal enum LinkState : byte { NotInGame, Waiting, Connected, NotResponding, NoServerHalf }

/// <summary>Whether something can be used now, and if not, why, in words for the player.</summary>
internal readonly record struct Access(bool Ok, string Reason)
{
    public static readonly Access Yes = new(true, "");
    static Access No(string en, string zh) => new(false, OverlayClientLang.T(en, zh));

    /// <summary>
    /// The one rule behind every route: sidebar, subtabs, palette, shortcuts, buttons and the control port. It mirrors
    /// what the server decided and only keeps the client from asking in vain. The server checks every request again.
    /// </summary>
    public static Access For(Need need, LinkState link, OverlayHelloAck? hello)
    {
        if (need == Need.None) return Yes;
        // Chat is only for servers without the overlay mod. A server that has it decides about commands itself.
        if (need == Need.Commands && link == LinkState.NoServerHalf) return Yes;
        if (link == LinkState.NotInGame) return No("Enter an area first.", "请先进入一个区域。");
        if (link == LinkState.NoServerHalf) return No("This server does not have the overlay mod.", "此服务器没有覆盖层模组。");
        if (link == LinkState.NotResponding) return No("The server overlay stopped answering.", "服务器覆盖层已停止响应。");
        if (link == LinkState.Waiting || hello is null)
            return No("Waiting for the server overlay to answer.", "正在等待服务器覆盖层响应。");
        if (need == Need.Server) return Yes;
        if (!hello.AccountAllowed)
            return No("Your account is not in the server's overlay allowlist (allowedAccounts).",
                "您的账号不在服务器覆盖层的允许列表中（allowedAccounts）。");
        // An overlay before 1.2.0 cannot send action times, whatever its settings say.
        if (need == Need.ActionTiming && hello.OverlayVersion is null)
            return No("The server's overlay mod is older than 1.2.0 and sends no action times.",
                "服务器的覆盖层模组早于 1.2.0，不发送动作时间。");
        return need switch
        {
            Need.Commands or Need.Gm => Setting(hello.AllowGmActions, "allowGmActions"),
            Need.Travel => Setting(hello.AllowWorldTravel, "allowWorldTravel"),
            Need.CharacterEdits => Setting(hello.AllowCharacterEdits, "allowCharacterEdits"),
            Need.Teleport => Setting(hello.AllowMinimapTeleport, "allowMinimapTeleport"),
            Need.Packets => Setting(hello.AllowPacketCounters, "allowPacketCounters"),
            Need.ActionTiming => Setting(hello.AllowActionTiming, "allowActionTiming"),
            _ => new(false, need.ToString()),
        };

        static Access Setting(bool on, string name) => on ? Yes
            : new(false, OverlayClientLang.IsZh() ? $"服务器覆盖层设置已关闭此功能（{name}）。"
                : $"Turned off in the server's overlay settings ({name}).");
    }
}

/// <summary>
/// Tracks whether the server overlay is there and still answers. A server that answered once never counts as having no
/// overlay mod until the connection ends, so silence cannot open the chat fallback.
/// </summary>
internal sealed class BridgeLink
{
    /// <summary>
    /// The mod counts as missing when the hello of this number is due and none was answered (about 6 s).
    /// </summary>
    public const int HellosBeforeGivingUp = 4;
    /// <summary>
    /// Silence is this many questions without an answer over this long, so one slow command does not count.
    /// </summary>
    public const int PollsBeforeSilent = 5;
    public const long SilentAfterMs = 3000;
    /// <summary>An answer this soon after a question is taken as its answer.</summary>
    const long AnswerWithinMs = 3000;

    OverlayHelloAck? _nextArea;
    bool _inGame, _inArea, _seen, _none;
    int _hellos, _polls;
    long _nowMs, _nextHelloMs, _askedMs, _unansweredSinceMs;

    public OverlayHelloAck? Hello { get; private set; }
    public bool InArea => _inArea;

    public LinkState State =>
        !_inGame ? LinkState.NotInGame
        : Hello is not null ? _polls >= PollsBeforeSilent && _nowMs - _unansweredSinceMs >= SilentAfterMs
            ? LinkState.NotResponding : LinkState.Connected
        : _none ? LinkState.NoServerHalf
        : _hellos < HellosBeforeGivingUp ? LinkState.Waiting
        : _seen ? LinkState.NotResponding : LinkState.NoServerHalf;

    /// <summary>Call once per frame. True when a hello is due.</summary>
    public bool WantsHello(long nowMs, bool inGame)
    {
        _inGame = inGame;
        _nowMs = nowMs;
        if (State is LinkState.NotInGame or LinkState.Connected || nowMs < _nextHelloMs) return false;
        _nextHelloMs = nowMs + (_hellos == 0 ? 1000 : State is LinkState.NoServerHalf ? 10_000 : 2500);
        _hellos++;
        _askedMs = nowMs;
        return true;
    }

    /// <summary>The hello could not be sent, so its silence says nothing about the server.</summary>
    public void HelloNotSent() => _hellos--;

    /// <summary>The player asked for a new handshake: start counting again.</summary>
    public void Retry()
    {
        _none = false;
        _hellos = _polls = 0;
        _nextHelloMs = 0;
        Hello = null;
    }

    public void Answered(OverlayHelloAck hello, long nowMs)
    {
        // The next area's server can greet the client before the old area is left. Nobody asked for that answer.
        if (_inArea && Hello is not null && nowMs - _askedMs > AnswerWithinMs) _nextArea = hello;
        Hello = hello;
        _seen = true;
        _none = false;
        _hellos = _polls = 0;
        _nextHelloMs = 0;
    }

    public void Polled()
    {
        if (_polls++ == 0) _unansweredSinceMs = _nowMs;
    }

    public void Heard()
    {
        _polls = 0;
        _seen = true;
        _none = false;
    }

    /// <summary>
    /// The server overlay was reloaded, so its permissions may differ. The answer belongs to this area.
    /// </summary>
    public void Refreshing(long nowMs) => _askedMs = nowMs;

    public void AreaEntered() => _inArea = true;

    /// <summary>
    /// Permissions belong to one area's connection. They end with it unless the next one was already greeted.
    /// </summary>
    public void AreaLeft()
    {
        // The other areas of a server without the mod do not have it either, so they need no new wait.
        _none = !_seen && (_none || _hellos >= HellosBeforeGivingUp);
        _inArea = false;
        Hello = _nextArea;
        _nextArea = null;
        _hellos = _polls = 0;
        _nextHelloMs = 0;
    }

    public void Disconnected()
    {
        AreaLeft();
        Hello = null;
        _seen = _none = _inGame = false;
    }
}

public sealed partial class OverlayClientMod
{
    readonly record struct LinkEvent(DateTime Utc, string En, string Zh, uint Color);

    const int MaxLinkEvents = 50;
    readonly BridgeLink _link = new();
    /// <summary>Newest first.</summary>
    readonly List<LinkEvent> _linkEvents = [];
    LinkState _reportedLink = LinkState.NotInGame;

    OverlayHelloAck? _hello => _link.Hello;

    Access Check(Need need) => Access.For(need, _link.State, _hello);

    /// <summary>Whether a registered command can run. An unknown list counts as "maybe".</summary>
    Access CheckCommand(string name)
    {
        // The overlay's own command exists only where the overlay does.
        Access access = Check(name == OwnId ? Need.Gm : Need.Commands);
        return !access.Ok || _commands.Count == 0 || HasCommand(name) ? access
            : new(false, OverlayClientLang.IsZh() ? $"服务器未注册 /{name}。" : $"The server has no /{name} command.");
    }

    bool HasCommand(string name)
    {
        foreach (OverlayCmdEntry c in _commands)
            if (string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>Checks a need right before sending, and tells the player when it is not met.</summary>
    bool Allowed(Need need)
    {
        Access access = Check(need);
        if (!access.Ok) AddToast(access.Reason, OverlayColors.Warn, replaceDuplicate: true);
        return access.Ok;
    }

    void AddLinkEvent(string en, string zh, uint color)
    {
        _linkEvents.Insert(0, new(DateTime.UtcNow, en, zh, color));
        if (_linkEvents.Count > MaxLinkEvents) _linkEvents.RemoveAt(MaxLinkEvents);
    }

    void ReportLinkChanges()
    {
        LinkState state = _link.State;
        if (state == _reportedLink) return;
        LinkState before = _reportedLink;
        _reportedLink = state;
        switch (state)
        {
            case LinkState.NotResponding: AddLinkEvent("Server overlay stopped answering", "服务器覆盖层停止响应",
                OverlayColors.Warn); break;
            case LinkState.NoServerHalf: AddLinkEvent("Server has no overlay mod; commands go through chat",
                "服务器没有覆盖层模组，命令改走聊天", OverlayColors.Muted); break;
            case LinkState.Connected when before == LinkState.NotResponding:
                AddLinkEvent("Server overlay answers again", "服务器覆盖层恢复响应", OverlayColors.Ok); break;
        }
    }
}
