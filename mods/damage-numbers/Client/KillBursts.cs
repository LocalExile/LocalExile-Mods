using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>Kill bursts: a killing blow's number flies apart into shards under gravity, and an OVERKILL label shows under it.</summary>
public static class KillBursts
{
    public const long BurstMs = 150;     // the killed number grows, then it is gone into the shards
    public const long ShardMs = 500;
    public const long OverkillMs = 600;
    const int ShardCount = 7;
    const float Gravity = 420f;          // screen px per second squared

    public sealed class Shard
    {
        public float Vx, Vy;
        public long BornMs;
        public string Text = string.Empty;
        public double Share;
        public int Type;
    }

    public static List<Shard> Spawn(Random rng, string text, double share, int type, long now)
    {
        var shards = new List<Shard>(ShardCount);
        double start = rng.NextDouble() * Math.PI * 2;
        for (int i = 0; i < ShardCount; i++)
        {
            double angle = start + i * Math.PI * 2 / ShardCount + (rng.NextDouble() - 0.5) * 0.4;
            double speed = 80 + rng.NextDouble() * 60;
            shards.Add(new Shard
            {
                Vx = (float)(Math.Cos(angle) * speed),
                Vy = (float)(Math.Sin(angle) * speed - 60),
                BornMs = now,
                Text = text,
                Share = share,
                Type = type,
            });
        }
        return shards;
    }

    public static bool Alive(Shard shard, long now) => now - shard.BornMs < ShardMs;

    public static void DrawShards(IOverlayDraw ui, DisplayOptions o, List<Shard> shards, float sx, float originY, long now, float unit)
    {
        foreach (Shard sh in shards)
        {
            long age = now - sh.BornMs;
            float t = age / 1000f;
            float x = sx + sh.Vx * t;
            float y = originY + sh.Vy * t + 0.5f * Gravity * t * t;
            float a = 1f - age / (float)ShardMs;
            NumberStyle.Label(ui, x, y, sh.Text, unit * 0.55f * NumberStyle.Size(o, sh.Share),
                NumberStyle.Fill(o, sh.Share, sh.Type), NumberStyle.Outline(sh.Type), a);
        }
    }

    /// <summary>The OVERKILL label under a killing blow, for <see cref="OverkillMs"/> after it.</summary>
    public static void DrawOverkill(IOverlayDraw ui, float sx, float originY, long bornMs, long now, float unit)
    {
        long age = now - bornMs;
        if (age >= OverkillMs) return;
        float a = 1f - age / (float)OverkillMs;
        NumberStyle.Label(ui, sx, originY + 22f * unit, "OVERKILL", unit * 0.5f, (255, 210, 120), NumberStyle.Black, a);
    }
}
