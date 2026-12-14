using GameServer.Modding;

// WASD Movement runs entirely in the client (Client/, through LECE): it sends the same movement packets the game's own
// click-to-move sends, so the server needs no rules of its own. This server half only makes the mod a regular,
// installable LocalExile mod that shows in /mod and can be enabled or disabled like any other.
public sealed class WasdMod : IMod
{
    public void Load(IModContext mod)
    {
    }
}
