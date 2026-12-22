using System.Security.Cryptography;
using System.Text;
using LocalExile.Mods.PassiveLoadouts;

/// <summary>Two alternating files. Only the slot and digest committed with the character are authoritative.
/// A failed write or rollback leaves the previous file intact. Never recover from the other slot automatically:
/// it can contain items that are now in the live inventory.</summary>
sealed record LoadoutFiles(string CharacterName, Guid CharacterId, string Account, string League)
{
    const int MaxBytes = 8 * 1024 * 1024;
    string Folder => Path.Combine("data", "mods", PassiveLoadoutsProtocol.ModId, CharacterId.ToString("N"),
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Account + "\0" + League))));

    public static LoadoutFiles For(Player player)
    {
        var c = player.Character;
        if (player.Closed || player.LeavingArea || !player.HasClient || !Program.InGame.ContainsKey(player)
            || c.Id is not Guid id || id == Guid.Empty || string.IsNullOrWhiteSpace(c.Name)
            || string.IsNullOrWhiteSpace(c.Account) || string.IsNullOrWhiteSpace(c.League))
            throw new InvalidDataException(LoadoutLang.T("No active character.", "没有当前角色。"));
        return new(c.Name, id, c.Account, c.League);
    }

    void CheckOwner()
    {
        if (!CharacterSaves.GetLeagueCharacters(Account, League).Any(c => c.Id == CharacterId && c.Name == CharacterName))
            throw new InvalidDataException(LoadoutLang.T("The character session changed.", "角色会话已变更。"));
    }

    public LoadoutStore Read()
    {
        CheckOwner();
        string? reference = CharacterSaves.ModuleData(CharacterName, LoadoutStore.Key);
        if (reference is null) return new LoadoutStore();
        if (reference.Length != 65 || reference[0] is not ('0' or '1'))
            throw new InvalidDataException(LoadoutLang.T("Unknown loadout save format.", "未知的配置存档格式。"));
        using var file = File.OpenRead(Path.Combine(Folder, reference[0] + ".json"));
        if (file.Length is <= 0 or > MaxBytes) throw new InvalidDataException(LoadoutLang.T("Invalid loadout size.", "配置存档大小无效。"));
        byte[] bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        if (reference[1..] != Convert.ToHexString(SHA256.HashData(bytes)))
            throw new InvalidDataException(LoadoutLang.T("Loadout checksum mismatch.", "配置存档校验和不匹配。"));
        var store = LoadoutStore.Parse(Encoding.UTF8.GetString(bytes));
        store.Reference = reference;
        return store;
    }

    public void Commit(Player player, LoadoutStore store, Action? update = null)
    {
        if (Saves.Db.InAtomic) throw new InvalidOperationException(LoadoutLang.T("Loadout changes need their own transaction.", "配置更改必须使用独立事务。"));
        byte[] bytes = Encoding.UTF8.GetBytes(store.ToJson());
        if (bytes.Length > MaxBytes) throw new InvalidDataException(LoadoutLang.T("Loadout size limit exceeded.", "超出配置存档大小上限。"));
        string slot = store.Reference?[0] == '0' ? "1" : "0";
        string reference = slot + Convert.ToHexString(SHA256.HashData(bytes));
        Directory.CreateDirectory(Folder);
        string temp = Path.Combine(Folder, Path.GetRandomFileName());
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes);
                file.Flush(flushToDisk: true);
            }
            Saves.Atomically(() =>
            {
                CheckOwner();
                if (For(player) != this || CharacterSaves.ModuleData(CharacterName, LoadoutStore.Key) != store.Reference)
                    throw new PassiveProgressConflictException();
                File.Move(temp, Path.Combine(Folder, slot + ".json"), overwrite: true);
                update?.Invoke();
                CharacterSaves.ChangeModuleData(CharacterName, LoadoutStore.Key, _ => reference);
                // Pinned sessions otherwise defer the write, so a second switch could overwrite the durable slot.
                Saves.FlushSession(CharacterName, Account, League);
            });
            store.Reference = reference;
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
