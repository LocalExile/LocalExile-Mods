using System.Reflection;
using System.Text;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using LocalExile.Mods.DeathRecap;
using LocalExile.Mods.DeathRecap.Client;
using Xunit;

namespace DeathRecap.Client.Tests;

public sealed class DeathRecapRelocalizeTests
{
    [Fact]
    public void RelocalizeChrome_reopens_panel_and_button_without_sending_fresh_requests()
    {
        var harness = new FakeDeathRecapHost();
        var mod = new DeathRecapClientMod();
        try
        {
            mod.Load(harness.Context);

            // Initial language is undecided (no BaseItemTypes table yet); chrome is registered in English.
            Assert.False(DeathRecapClientLang.Decided);
            Assert.Contains("Death Summary", harness.RegisteredFiles[DeathRecapProtocol.PanelUiPath]);
            Assert.Contains("Death Recap", harness.RegisteredFiles[DeathRecapProtocol.ButtonUiPath]);

            // Open the panel via a notification (OpenPanel: true) and open the death-screen button via OnFrame.
            harness.DeliverRecap(new DeathRecapNotification(
                TotalDamage: 1200,
                Seconds: 2.5,
                Hits: 3,
                Types: [new DeathRecapType("Physical", 1200, 300)],
                Attackers: [],
                KillingBlow: new DeathRecapKillingBlow("none"),
                Debuffs: [],
                OpenPanel: true));

            harness.IsDead = true;
            harness.RaiseFrame(0.30f);

            Assert.Equal(1, harness.PanelCreates);
            Assert.Equal(1, harness.ButtonCreates);
            Assert.Equal(1, harness.SentRequests); // Only OpenButton() on death sends DeathRecapRequest.
            Assert.True(harness.ActivePanelWindow!.IsOpen);
            Assert.True(harness.ActiveButtonWindow!.IsOpen);

            FakeWindow firstPanel = harness.ActivePanelWindow!;
            FakeWindow firstButton = harness.ActiveButtonWindow!;

            // Flip client language to Simplified Chinese and invoke RelocalizeChrome while both windows are visible.
            harness.ActiveLanguage = "Simplified Chinese";
            DeathRecapClientLang.Init(harness.Context);
            Assert.True(DeathRecapClientLang.IsZh());

            mod.RelocalizeChrome(harness.Context);

            // Both windows were closed and reopened with localized Chinese markup,
            // without sending any new DeathRecapRequest.
            Assert.False(firstPanel.IsOpen);
            Assert.False(firstButton.IsOpen);
            Assert.Equal(2, harness.PanelCreates);
            Assert.Equal(2, harness.ButtonCreates);
            Assert.True(harness.ActivePanelWindow!.IsOpen);
            Assert.True(harness.ActiveButtonWindow!.IsOpen);
            Assert.NotSame(firstPanel, harness.ActivePanelWindow);
            Assert.NotSame(firstButton, harness.ActiveButtonWindow);
            Assert.Equal(1, harness.SentRequests);
            Assert.Contains("死亡摘要", harness.RegisteredFiles[DeathRecapProtocol.PanelUiPath]);
            Assert.Contains(
                DeathRecapProtocol.ButtonWindowId,
                harness.RegisteredFiles[DeathRecapProtocol.ButtonUiPath]);
        }
        finally
        {
            mod.Unload();
        }
    }

    sealed class FakeDeathRecapHost
    {
        Action<DeathRecapNotification>? _recapHandler;
        Action<float>? _frameHandler;

        public Dictionary<string, string> RegisteredFiles { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string ActiveLanguage { get; set; } = string.Empty;
        public bool IsDead { get; set; }
        public int PanelCreates { get; private set; }
        public int ButtonCreates { get; private set; }
        public int SentRequests { get; private set; }
        public FakeWindow? ActivePanelWindow { get; private set; }
        public FakeWindow? ActiveButtonWindow { get; private set; }

        public IClientContext Context { get; }

        public FakeDeathRecapHost()
        {
            var hud = Proxy<IUiControl>(name => name switch
            {
                "get_Rect" => new UiRect(0, 0, 1920, 1080),
                _ => null,
            });

            var files = Proxy<IFileOverlayService>((name, args) =>
            {
                if (name == "RegisterVirtualTextFile"
                    && args.Length >= 2
                    && args[0] is string textPath
                    && args[1] is string text)
                {
                    RegisteredFiles[textPath] = text;
                    return NoopDisposable.Instance;
                }
                if (name == "RegisterVirtualFile" && args.Length >= 2 && args[0] is string path)
                {
                    byte[] bytes = args[1] is byte[] b ? b : [];
                    RegisteredFiles[path] = Encoding.UTF8.GetString(bytes);
                    return NoopDisposable.Instance;
                }
                return NoopDisposable.Instance;
            });

            var keybinds = Proxy<IKeybindRegistry>((name, _) => name switch
            {
                "get_Entries" => Array.Empty<KeybindEntry>(),
                "Register" => NoopDisposable.Instance,
                _ => null,
            });

            var input = Proxy<IInputService>((name, _) => name switch
            {
                "get_Keybinds" => keybinds,
                "get_MousePosition" => (0, 0),
                "RegisterKeybind" or "OnMouse" => NoopDisposable.Instance,
                _ => null,
            });

            var lifecycle = Proxy<IGameLifecycle>((name, args) =>
            {
                if (name == "add_Frame" && args[0] is Action<float> add) _frameHandler += add;
                else if (name == "remove_Frame" && args[0] is Action<float> rem) _frameHandler -= rem;
                return null;
            });

            var screens = Proxy<IScreensService>((name, _) => name switch
            {
                "get_IsInGame" => true,
                "GetPanelControl" => hud,
                _ => null,
            });

            var world = Proxy<IWorldService>((name, _) => name switch
            {
                "GetLocalPlayer" => new WorldEntitySnapshot(
                    EntityId: 1,
                    EntityHandle: 1,
                    Kind: IsDead ? WorldEntityKind.Player : (WorldEntityKind.Player | WorldEntityKind.Alive),
                    MetadataPath: "Metadata/Characters/Dex/Dex",
                    GridX: 0,
                    GridY: 0,
                    Position: default),
                _ => null,
            });

            var datTables = Proxy<IDatTableService>((name, _) => name switch
            {
                "get_ActiveLanguage" => ActiveLanguage,
                "GetTable" => null,
                _ => null,
            });

            var ui = Proxy<IUiService>((name, args) =>
            {
                if (name is "CreateWindowInto" or "Load")
                {
                    string path = args.OfType<string>().First();
                    var win = new FakeWindow(path);
                    if (path == DeathRecapProtocol.PanelUiPath)
                    {
                        PanelCreates++;
                        ActivePanelWindow = win;
                    }
                    else if (path == DeathRecapProtocol.ButtonUiPath)
                    {
                        ButtonCreates++;
                        ActiveButtonWindow = win;
                    }
                    return win.Proxy;
                }
                return null;
            });

            var camera = Proxy<ICameraService>((name, _) => name switch
            {
                "GetState" => new CameraState(
                    true, default, default, 1f, 0f, 1f, 60f, 1920f, 1080f, Array.Empty<float>()),
                _ => null,
            });

            var hover = Proxy<IHoverService>((_, _) => null);

            var game = Proxy<IGameServices>((name, _) => name switch
            {
                "get_Ui" => ui,
                "get_Files" => files,
                "get_Input" => input,
                "get_Lifecycle" => lifecycle,
                "get_Screens" => screens,
                "get_World" => world,
                "get_DatTables" => datTables,
                "get_Camera" => camera,
                "get_Hover" => hover,
                "get_Chat" => null,
                _ => null,
            });

            var net = Proxy<INetChannel>((name, args) =>
            {
                if (name == "On" && args.Length >= 1 && args[0] is Action<DeathRecapNotification> handler)
                {
                    _recapHandler = handler;
                    return NoopDisposable.Instance;
                }
                if (name == "Send" && args.Length >= 1 && args[0] is DeathRecapRequest)
                {
                    SentRequests++;
                    return null;
                }
                return NoopDisposable.Instance;
            });

            var scheduler = Proxy<IModScheduler>((name, args) =>
            {
                if (name == "get_IsOnGameThread") return true;
                if (name == "RunOnGameThread" && args[0] is Action act) act();
                return null;
            });

            var logger = Proxy<IModLogger>((_, _) => null);

            Context = Proxy<IClientContext>((name, _) => name switch
            {
                "get_Game" => game,
                "get_Net" => net,
                "get_Scheduler" => scheduler,
                "get_Logger" => logger,
                "get_ModDirectory" => ".",
                "get_SdkVersion" => "1.6.11",
                _ => null,
            });
        }

        public void DeliverRecap(DeathRecapNotification notification) => _recapHandler?.Invoke(notification);
        public void RaiseFrame(float dt) => _frameHandler?.Invoke(dt);
    }

    sealed class FakeWindow
    {
        public bool IsOpen { get; private set; } = true;
        public string SourcePath { get; }
        public IUiWindow Proxy { get; }

        readonly ILabel _stubLabel = CreateProxy<ILabel>((_, _, _) => null);
        readonly IButton _stubButton = CreateProxy<IButton>((_, _, _) => null);
        readonly IPicture _stubPicture = CreateProxy<IPicture>((_, _, _) => null);
        readonly IUiControl _stubControl = CreateProxy<IUiControl>((name, _, _) => name switch
        {
            "get_Rect" => new UiRect(100, 100, 200, 40),
            _ => null,
        });

        public FakeWindow(string sourcePath)
        {
            SourcePath = sourcePath;
            Proxy = CreateProxy<IUiWindow>((name, args, method) =>
            {
                switch (name)
                {
                    case "get_IsOpen": return IsOpen;
                    case "get_SourcePath": return SourcePath;
                    case "get_Rect": return new UiRect(100, 100, 200, 40);
                    case "Close":
                    case "Dispose":
                        IsOpen = false;
                        return null;
                    case "Find" when method.IsGenericMethod:
                        Type t = method.GetGenericArguments()[0];
                        if (t == typeof(ILabel)) return _stubLabel;
                        if (t == typeof(IButton)) return _stubButton;
                        if (t == typeof(IPicture)) return _stubPicture;
                        return _stubControl;
                    default:
                        return null;
                }
            });
        }
    }

    sealed class NoopDisposable : IDisposable
    {
        public static readonly NoopDisposable Instance = new();
        public void Dispose() { }
    }

    static T Proxy<T>(Func<string, object?> handler) where T : class =>
        CreateProxy<T>((name, _, _) => handler(name));

    static T Proxy<T>(Func<string, object?[], object?> handler) where T : class =>
        CreateProxy<T>((name, args, _) => handler(name, args));

    static T CreateProxy<T>(Func<string, object?[], MethodInfo, object?> handler) where T : class
    {
        object proxy = DispatchProxy.Create<T, DelegateProxy>();
        ((DelegateProxy)proxy).Handler = handler;
        return (T)proxy;
    }

    public class DelegateProxy : DispatchProxy
    {
        public Func<string, object?[], MethodInfo, object?>? Handler { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null) return null;
            object? result = Handler?.Invoke(targetMethod.Name, args ?? [], targetMethod);
            if (result is not null || targetMethod.ReturnType == typeof(void)) return result;
            return targetMethod.ReturnType.IsValueType ? Activator.CreateInstance(targetMethod.ReturnType) : null;
        }
    }
}
