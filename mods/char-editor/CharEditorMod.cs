using GameServer.Modding;

namespace LocalExile.Mods.CharEditor;

/// <summary>The character editor: a loopback web page (editor.html) that shows and edits the items of the character in
/// game. Everything runs from the web server; this class starts and stops it with the mod.</summary>
public sealed class CharEditorMod : IMod, IDisposable
{
    sealed record Choices(int Port);

    WebServer? _server;

    /// <inheritdoc/>
    public void Dispose()
    {
        _server?.Dispose();
        _server = null;
    }

    /// <inheritdoc/>
    public void Load(IModContext context)
    {
        var choices = context.Settings<Choices>();
        _server = WebServer.Start(context, Math.Clamp(choices.Port, 1024, 65535));
    }
}
