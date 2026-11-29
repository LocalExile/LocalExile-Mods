# Crucible weapon trees

Crucible (3.21) gave a weapon a passive tree of its own: five layers, one node each, the fifth the notable. This mod
carries the rules that make one — the node pool of every weapon base, drawing a node by the base's spawn weights, and the
allocation the client draws — for the Crucible encounter that will hand trees out.

The item side is LocalExile's: a tree travels inside the Mods component behind flag bit 7, is saved in the items table,
and its allocated nodes count as hidden mods in the item's stats
([13-items.md §2g](https://github.com/LocalExile/LocalExile/blob/main/Agents/docs/protocol/13-items.md)). This mod only
decides which nodes a tree holds and which of them are allocated.

## Using it

Nothing in play hands a weapon a tree yet: there is no Crucible encounter, no remnant and no forge screen. The rules are
reachable from another mod or from a development command:

```csharp
var tree = CrucibleTrees.Generate(baseType, itemLevel: 84, random, (5, "WeaponTreeAddedFireLowImplicitEffect1"));
item = item with { WeaponTree = tree };
var allocated = CrucibleTrees.Allocate(tree, throughLayer: 3);
```

`Candidates(baseType, layer)` is the pool a layer draws from for one base, `CanHaveTree(baseType)` says whether a base
carries trees at all (weapons and shields do), `NodeById`/`NodeByHash` name a node, and `Progress(itemLevel)` is the
progress that unlocks every layer.

## What a tree is

One node per layer, 1 to 5, layer 5 the notable (`Type` 1; layers 1 to 4 hold `Type` 0). A node's
`WeaponPassiveSkills.Tier` is its mod tier — the strength of its roll — and not its layer: layer 1 holds tiers 1 to 5.
Which node a weapon gets is the spawn weight against its base's tags, gated by the node's `Mods.Level` against the item
level, the same draw an affix roll makes. Every tree this mod makes is gap-free and allocated through its deepest layer,
because the client lights a slot only when it and every slot above it are allocated, and a layer with no node ends the
tree.

## LocalExile versions

Needs a LocalExile whose item and save layers carry a weapon tree
([LocalExile #1683](https://github.com/LocalExile/LocalExile/pull/1683)): the record in the Mods component, the
`weapon_tree` column of the items table and the hidden-mod expansion. It lists the latest release until that pull
request lands, and this mod's pull request carries the **Requires LocalExile Update** label.
