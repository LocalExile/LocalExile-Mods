-- Necropolis Stage 3: Persistent Morgue state (64-grave layout, Reward Tray, and Coffin Locker).

CREATE TABLE IF NOT EXISTS "necropolis_morgue_slots" (
    "character_id" TEXT NOT NULL,
    "slot_id" INTEGER NOT NULL CHECK ("slot_id" >= 0 AND "slot_id" < 64),
    "item_json" TEXT NOT NULL,
    "updated_at" TEXT NOT NULL,
    PRIMARY KEY ("character_id", "slot_id")
);

CREATE TABLE IF NOT EXISTS "necropolis_reward_tray" (
    "id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "character_id" TEXT NOT NULL,
    "item_json" TEXT NOT NULL,
    "created_at" TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS "idx_necropolis_reward_tray_char"
    ON "necropolis_reward_tray" ("character_id");

CREATE TABLE IF NOT EXISTS "necropolis_coffin_locker" (
    "id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "account_id" TEXT NOT NULL,
    "league" TEXT NOT NULL,
    "coffin_json" TEXT NOT NULL,
    "corpse_level" INTEGER NOT NULL,
    "mod_id" TEXT NOT NULL,
    "corpse_type" TEXT NOT NULL,
    "created_at" TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS "idx_necropolis_coffin_locker_owner"
    ON "necropolis_coffin_locker" ("account_id", "league");

INSERT OR IGNORE INTO "necropolis_settings" ("key", "value", "description") VALUES
('auto_collect_coffins', 0.0, 'Automatically move Filled Coffins into the Necropolis Locker (0 = off, 1 = on)');
