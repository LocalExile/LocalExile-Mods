using GameServer.Modding;

namespace GameServer.Modules.Crucible;

/// <summary>
/// Crucible (3.21): a weapon's passive tree. This mod owns the rules that make and allocate one
/// (<see cref="CrucibleTrees"/>); the item itself already carries the tree — LocalExile's framework writes it as the Mods
/// component's flag bit 7 record, saves it in the items table and counts its allocated nodes as hidden mods
/// (Agents/docs/protocol/13-items.md §2g of LocalExile).
/// <para>
/// The encounter that hands a weapon its tree (the Crucible's remnants, the monsters that fill its progress and the
/// screen that lets a player spend a layer) is not implemented yet. Nothing in play calls
/// <see cref="CrucibleTrees.Generate"/> until it is; another mod reaches the same API for development and testing.
/// </para>
/// </summary>
public sealed class CrucibleModule : IModule
{
    /// <inheritdoc/>
    public void Load(IModuleContext module)
    {
        CrucibleTrees.LoadGameData();
        module.Log($"{CrucibleTrees.Nodes.Count} weapon-tree nodes");
    }
}
