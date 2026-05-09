using System;
using System.Collections.Generic;
using UnityEngine;

public static class CombatSkillUtility
{
    public const int ClassSkillSlotIndex = 0;
    public const int GachaSkillSlotIndex = 1;
    public const int SoulSkillSlotIndex = 2;
    public const int GachaLoadoutSlotIndex = 0;
    public const int GachaSkillSlotCount = 1;
    public const int CustomSkillSlotCount = GachaSkillSlotCount;
    public const int TotalActiveSkillSlots = 3;
    public const int GachaRollCost = 120;
    public const int BuiltInGachaSkillCount = 100;

    private static CombatSkillCatalog activeCatalog;

    private static readonly CombatSkillDefinition[] GeneralPool =
    {
        Skill("GACHA_D_QUICK_JAB", "Quick Jab", "A compact strike that lands slightly harder than a normal attack.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.045f, 7.5f, 0.65f, 1.18f, 1, 0f, 0f),
        Skill("GACHA_D_FIELD_DRESSING", "Field Dressing", "Recover a small amount of HP.", SkillRarity.D, CombatSkillEffectType.Heal, StatusEffectType.None, 0.04f, 11f, 0.75f, 0.08f, 1, 0f, 0f),
        Skill("GACHA_D_GUARD_UP", "Guard Up", "Gain a short defense buff.", SkillRarity.D, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.035f, 12f, 0.7f, 0f, 1, 4f, 2f),
        Skill("GACHA_D_FLEET_STEP", "Fleet Step", "Gain a brief speed buff.", SkillRarity.D, CombatSkillEffectType.BuffSelf, StatusEffectType.SpeedBuff, 0.038f, 11f, 0.65f, 0f, 1, 3.5f, 0.45f),
        Skill("GACHA_D_SHORT_SLASH", "Short Slash", "A simple close-range cut.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.048f, 7.8f, 0.62f, 1.12f, 1, 0f, 0f),
        Skill("GACHA_D_STONE_KNUCKLE", "Stone Knuckle", "A slow punch with slightly higher impact.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.043f, 8.5f, 0.72f, 1.22f, 1, 0f, 0f),
        Skill("GACHA_D_NEEDLE_TOSS", "Needle Toss", "A fast poke from range.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.05f, 7f, 0.58f, 1.05f, 1, 0f, 0f),
        Skill("GACHA_D_EMBER_SPARK", "Ember Spark", "A tiny burn starter.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.036f, 10f, 0.7f, 0.55f, 1, 3f, 1.1f),
        Skill("GACHA_D_DUST_FLICK", "Dust Flick", "A weak hit that may blind briefly.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.033f, 11f, 0.66f, 0.52f, 1, 1.8f, 0f),
        Skill("GACHA_D_HERBAL_SIP", "Herbal Sip", "A light emergency heal.", SkillRarity.D, CombatSkillEffectType.Heal, StatusEffectType.None, 0.037f, 12.5f, 0.72f, 0.06f, 1, 0f, 0f),
        Skill("GACHA_D_BRACED_STANCE", "Braced Stance", "Gain a small defense buff.", SkillRarity.D, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.036f, 12f, 0.7f, 0f, 1, 4.5f, 1.8f),
        Skill("GACHA_D_SCOUT_STEP", "Scout Step", "Gain a short burst of speed.", SkillRarity.D, CombatSkillEffectType.BuffSelf, StatusEffectType.SpeedBuff, 0.04f, 11.5f, 0.62f, 0f, 1, 3f, 0.38f),
        Skill("GACHA_D_STEADY_POKE", "Steady Poke", "A reliable low-risk jab.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.052f, 7.2f, 0.58f, 1.04f, 1, 0f, 0f),
        Skill("GACHA_D_TINY_CLEAVE", "Tiny Cleave", "A modest chopping strike.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.046f, 8f, 0.68f, 1.14f, 1, 0f, 0f),
        Skill("GACHA_D_CINDER_TAP", "Cinder Tap", "Tap the target with a light burn.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.034f, 10.5f, 0.68f, 0.58f, 1, 3f, 1.2f),
        Skill("GACHA_D_VENOM_SCRATCH", "Venom Scratch", "Scratch the target with weak poison.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.035f, 10f, 0.68f, 0.56f, 1, 3f, 1.1f),
        Skill("GACHA_D_RED_SCRATCH", "Red Scratch", "Scratch the target and cause light bleeding.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.035f, 10f, 0.68f, 0.58f, 1, 3f, 1.2f),
        Skill("GACHA_D_CLEAN_BANDAGE", "Clean Bandage", "Cleanse harmful status effects.", SkillRarity.D, CombatSkillEffectType.CleanseSelf, StatusEffectType.None, 0.03f, 15f, 0.7f, 0f, 1, 0f, 0f),
        Skill("GACHA_D_SHIELD_TAP", "Shield Tap", "Brace and answer with a small hit.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.044f, 8.2f, 0.68f, 1.16f, 1, 0f, 0f),
        Skill("GACHA_D_MORNING_KICK", "Morning Kick", "A brisk kick that keeps pressure up.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.047f, 7.8f, 0.64f, 1.1f, 1, 0f, 0f),
        Skill("GACHA_D_COPPER_NEEDLE", "Copper Needle", "A thin hit with steady timing.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.049f, 7.3f, 0.6f, 1.06f, 1, 0f, 0f),
        Skill("GACHA_D_PLAIN_ARROW", "Plain Arrow", "A clean shot with no special rider.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.046f, 8f, 0.66f, 1.13f, 1, 0f, 0f),
        Skill("GACHA_D_QUICK_PRAYER", "Quick Prayer", "Recover a small amount of HP.", SkillRarity.D, CombatSkillEffectType.Heal, StatusEffectType.None, 0.035f, 12f, 0.72f, 0.065f, 1, 0f, 0f),
        Skill("GACHA_D_BARKSKIN", "Barkskin", "Gain a light defense buff.", SkillRarity.D, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.034f, 12.5f, 0.72f, 0f, 1, 5f, 2f),
        Skill("GACHA_D_HASTE_BREATH", "Haste Breath", "Gain a small speed buff.", SkillRarity.D, CombatSkillEffectType.BuffSelf, StatusEffectType.SpeedBuff, 0.036f, 12f, 0.66f, 0f, 1, 4f, 0.42f),
        Skill("GACHA_D_SMOLDER_CHIP", "Smolder Chip", "Apply a short weak burn.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.034f, 10f, 0.7f, 0.52f, 1, 3.5f, 1f),
        Skill("GACHA_D_TOXIN_DROP", "Toxin Drop", "Apply a short weak poison.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.034f, 10f, 0.7f, 0.52f, 1, 3.5f, 1f),
        Skill("GACHA_D_NICKING_CUT", "Nicking Cut", "Apply a short weak bleed.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.034f, 10f, 0.7f, 0.55f, 1, 3.5f, 1.1f),
        Skill("GACHA_D_FLASH_PEBBLE", "Flash Pebble", "Briefly blind the target.", SkillRarity.D, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.031f, 11.5f, 0.66f, 0.48f, 1, 1.6f, 0f),
        Skill("GACHA_D_IRON_TAP", "Iron Tap", "A plain hit with a little weight.", SkillRarity.D, CombatSkillEffectType.Damage, StatusEffectType.None, 0.044f, 8.4f, 0.72f, 1.2f, 1, 0f, 0f),
        Skill("GACHA_D_WARM_PATCH", "Warm Patch", "Patch wounds for a tiny heal.", SkillRarity.D, CombatSkillEffectType.Heal, StatusEffectType.None, 0.034f, 12.8f, 0.72f, 0.055f, 1, 0f, 0f),
        Skill("GACHA_D_CALM_PULSE", "Calm Pulse", "Cleanse harmful status effects slowly.", SkillRarity.D, CombatSkillEffectType.CleanseSelf, StatusEffectType.None, 0.028f, 16f, 0.8f, 0f, 1, 0f, 0f),
        Skill("GACHA_D_GUARDED_BREATH", "Guarded Breath", "Gain a short light defense buff.", SkillRarity.D, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.034f, 12f, 0.7f, 0f, 1, 4f, 1.6f),
        Skill("GACHA_D_SPLIT_JAB", "Split Jab", "A quick two-hit jab.", SkillRarity.D, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.042f, 9.2f, 0.75f, 0.62f, 2, 0f, 0f),
        Skill("GACHA_D_TRAINING_COMBO", "Training Combo", "Two controlled training hits.", SkillRarity.D, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.04f, 9.5f, 0.78f, 0.6f, 2, 0f, 0f),

        Skill("GACHA_C_VENOM_PIN", "Venom Pin", "Strike and poison the target.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.04f, 10f, 0.8f, 0.78f, 1, 4f, 2f),
        Skill("GACHA_C_BLOOD_MARK", "Blood Mark", "Strike and bleed the target.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.04f, 10f, 0.8f, 0.82f, 1, 4f, 2.2f),
        Skill("GACHA_C_CLEAN_BREATH", "Clean Breath", "Cleanse harmful status effects from yourself.", SkillRarity.C, CombatSkillEffectType.CleanseSelf, StatusEffectType.None, 0.035f, 14f, 0.75f, 0f, 1, 0f, 0f),
        Skill("GACHA_C_PIERCING_FLASH", "Piercing Flash", "A focused hit with above average single target damage.", SkillRarity.C, CombatSkillEffectType.Damage, StatusEffectType.None, 0.047f, 9f, 0.8f, 1.28f, 1, 0f, 0f),
        Skill("GACHA_C_REBOUND_SLASH", "Rebound Slash", "A starter slash that hits harder after setup.", SkillRarity.C, CombatSkillEffectType.Damage, StatusEffectType.None, 0.044f, 9.2f, 0.82f, 1.34f, 1, 0f, 0f),
        Skill("GACHA_C_CINDER_NEEDLE", "Cinder Needle", "Strike and apply a moderate burn.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.038f, 10.5f, 0.82f, 0.72f, 1, 4f, 2.1f),
        Skill("GACHA_C_SHADOW_DUST", "Shadow Dust", "Blind the target with a light hit.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.036f, 11.5f, 0.78f, 0.7f, 1, 2.4f, 0f),
        Skill("GACHA_C_WILD_MENDING", "Wild Mending", "Recover a useful amount of HP.", SkillRarity.C, CombatSkillEffectType.Heal, StatusEffectType.None, 0.036f, 13f, 0.78f, 0.095f, 1, 0f, 0f),
        Skill("GACHA_C_BLADE_FLURRY", "Blade Flurry", "A two-hit starter combo.", SkillRarity.C, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.043f, 10f, 0.88f, 0.68f, 2, 0f, 0f),
        Skill("GACHA_C_GUARD_BREAK", "Guard Break", "A direct strike with strong base pressure.", SkillRarity.C, CombatSkillEffectType.Damage, StatusEffectType.None, 0.041f, 9.8f, 0.85f, 1.38f, 1, 0f, 0f),
        Skill("GACHA_C_POISON_BLOOM", "Poison Bloom", "Apply poison for starter damage over time.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.037f, 11f, 0.82f, 0.68f, 1, 4.5f, 2.1f),
        Skill("GACHA_C_CRIMSON_THREAD", "Crimson Thread", "Apply bleed with stable uptime.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.037f, 11f, 0.82f, 0.72f, 1, 4.5f, 2.3f),
        Skill("GACHA_C_HEAT_BRAND", "Heat Brand", "Apply burn with stable uptime.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.037f, 11f, 0.82f, 0.7f, 1, 4.5f, 2.2f),
        Skill("GACHA_C_SMOKE_STEP", "Smoke Step", "Blind the target and buy time.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.034f, 12f, 0.78f, 0.66f, 1, 2.8f, 0f),
        Skill("GACHA_C_STONE_GUARD", "Stone Guard", "Gain a practical defense buff.", SkillRarity.C, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.035f, 13f, 0.78f, 0f, 1, 5f, 3.2f),
        Skill("GACHA_C_RUSH_PULSE", "Rush Pulse", "Gain a practical speed buff.", SkillRarity.C, CombatSkillEffectType.BuffSelf, StatusEffectType.SpeedBuff, 0.036f, 12.5f, 0.76f, 0f, 1, 4.5f, 0.7f),
        Skill("GACHA_C_RALLY_SPARK", "Rally Spark", "Gain a small attack buff.", SkillRarity.C, CombatSkillEffectType.BuffSelf, StatusEffectType.AttackBuff, 0.034f, 13f, 0.8f, 0f, 1, 5f, 3f),
        Skill("GACHA_C_RECOVERY_CHANT", "Recovery Chant", "Gain a short regeneration effect.", SkillRarity.C, CombatSkillEffectType.BuffSelf, StatusEffectType.Regeneration, 0.032f, 14f, 0.85f, 0.055f, 1, 4.5f, 2.4f),
        Skill("GACHA_C_CLEAR_MIND", "Clear Mind", "Cleanse harmful status effects reliably.", SkillRarity.C, CombatSkillEffectType.CleanseSelf, StatusEffectType.None, 0.033f, 14f, 0.76f, 0f, 1, 0f, 0f),
        Skill("GACHA_C_TWIN_FANGS", "Twin Fangs", "Two quick bites with starter damage.", SkillRarity.C, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.04f, 10.2f, 0.88f, 0.7f, 2, 0f, 0f),
        Skill("GACHA_C_SERRATED_SWEEP", "Serrated Sweep", "A sweep that causes bleeding.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.036f, 11.5f, 0.84f, 0.76f, 1, 4f, 2.6f),
        Skill("GACHA_C_TOXIC_THRUST", "Toxic Thrust", "A thrust that poisons the target.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.036f, 11.5f, 0.84f, 0.74f, 1, 4f, 2.5f),
        Skill("GACHA_C_BLINDING_CUT", "Blinding Cut", "A cut that blinds the target.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.034f, 12f, 0.82f, 0.74f, 1, 2.8f, 0f),
        Skill("GACHA_C_IRON_PALM", "Iron Palm", "A compact stun starter.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Stun, 0.031f, 13f, 0.86f, 0.72f, 1, 1.1f, 0f),
        Skill("GACHA_C_SPARK_LUNGE", "Spark Lunge", "A fast starter lunge with clean damage.", SkillRarity.C, CombatSkillEffectType.Damage, StatusEffectType.None, 0.044f, 9.2f, 0.82f, 1.32f, 1, 0f, 0f),

        Skill("GACHA_B_THUNDER_BASH", "Thunder Bash", "A heavy hit with a chance to stun.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Stun, 0.038f, 12f, 0.9f, 1.05f, 1, 1.6f, 0f),
        Skill("GACHA_B_RAPID_CUTS", "Rapid Cuts", "A two-hit attack with moderate power.", SkillRarity.B, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.04f, 11f, 0.92f, 0.72f, 2, 0f, 0f),
        Skill("GACHA_B_EMBER_BRAND", "Ember Brand", "Strike and burn the target.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.038f, 11f, 0.86f, 0.9f, 1, 4f, 3.2f),
        Skill("GACHA_B_SMOKE_NEEDLE", "Smoke Needle", "Strike and blind the target.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.036f, 12f, 0.85f, 0.82f, 1, 3f, 0f),
        Skill("GACHA_B_ARMOR_RATTLE", "Armor Rattle", "A shaping stun hit for control builds.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Stun, 0.034f, 13f, 0.95f, 0.98f, 1, 1.8f, 0f),
        Skill("GACHA_B_SERPENT_BLOOM", "Serpent Bloom", "Apply stronger poison for damage-over-time builds.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.035f, 12f, 0.9f, 0.82f, 1, 5f, 3.4f),
        Skill("GACHA_B_BLOOD_SPIRAL", "Blood Spiral", "Apply stronger bleed for pressure builds.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.035f, 12f, 0.9f, 0.86f, 1, 5f, 3.6f),
        Skill("GACHA_B_BURNING_HOOK", "Burning Hook", "Apply stronger burn for attrition builds.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.035f, 12f, 0.9f, 0.84f, 1, 5f, 3.5f),
        Skill("GACHA_B_CLEAN_RESET", "Clean Reset", "Cleanse status effects with a shorter cooldown.", SkillRarity.B, CombatSkillEffectType.CleanseSelf, StatusEffectType.None, 0.032f, 13f, 0.8f, 0f, 1, 0f, 0f),
        Skill("GACHA_B_SECOND_WIND", "Second Wind", "Heal and start light regeneration.", SkillRarity.B, CombatSkillEffectType.BuffSelf, StatusEffectType.Regeneration, 0.031f, 15f, 0.9f, 0.08f, 1, 5f, 3.2f),
        Skill("GACHA_B_FOCUS_RUSH", "Focus Rush", "Gain a meaningful attack buff.", SkillRarity.B, CombatSkillEffectType.BuffSelf, StatusEffectType.AttackBuff, 0.033f, 14f, 0.86f, 0f, 1, 5.5f, 5.2f),
        Skill("GACHA_B_IRON_SHELL", "Iron Shell", "Gain a meaningful defense buff.", SkillRarity.B, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.033f, 14f, 0.86f, 0f, 1, 6f, 5f),
        Skill("GACHA_B_WINDLINE_COMBO", "Windline Combo", "A three-hit shaping combo.", SkillRarity.B, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.037f, 12.5f, 1f, 0.58f, 3, 0f, 0f),
        Skill("GACHA_B_PIERCING_STAR", "Piercing Star", "A strong single hit for direct-damage builds.", SkillRarity.B, CombatSkillEffectType.Damage, StatusEffectType.None, 0.036f, 12f, 0.92f, 1.58f, 1, 0f, 0f),
        Skill("GACHA_B_DUSK_LASH", "Dusk Lash", "A blind hit that supports evasion windows.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.034f, 13f, 0.9f, 0.9f, 1, 3.6f, 0f),
        Skill("GACHA_B_VENOM_FLURRY", "Venom Flurry", "Two quick hits that can poison.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.033f, 13f, 0.95f, 0.58f, 2, 4.5f, 2.9f),
        Skill("GACHA_B_CRIMSON_SNAP", "Crimson Snap", "Two quick hits that can bleed.", SkillRarity.B, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.033f, 13f, 0.95f, 0.6f, 2, 4.5f, 3f),
        Skill("GACHA_B_STORM_STEP", "Storm Step", "Gain a strong speed buff for tempo builds.", SkillRarity.B, CombatSkillEffectType.BuffSelf, StatusEffectType.SpeedBuff, 0.033f, 14f, 0.86f, 0f, 1, 5.5f, 1.05f),

        Skill("GACHA_A_PHOENIX_SURGE", "Phoenix Surge", "Restore HP and gain regeneration.", SkillRarity.A, CombatSkillEffectType.BuffSelf, StatusEffectType.Regeneration, 0.033f, 16f, 1f, 0.12f, 1, 5f, 5f),
        Skill("GACHA_A_VOID_SPIKE", "Void Spike", "A precise blow that blinds the target.", SkillRarity.A, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.034f, 14f, 0.95f, 1.25f, 1, 3f, 0f),
        Skill("GACHA_A_STEEL_TEMPEST", "Steel Tempest", "A three-hit technique with controlled damage.", SkillRarity.A, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.033f, 14f, 1.05f, 0.68f, 3, 0f, 0f),
        Skill("GACHA_A_SUNBREAKER", "Sunbreaker", "A heavy direct hit for burst builds.", SkillRarity.A, CombatSkillEffectType.Damage, StatusEffectType.None, 0.031f, 15f, 1.05f, 1.9f, 1, 0f, 0f),
        Skill("GACHA_A_BLACK_LOTUS_TOXIN", "Black Lotus Toxin", "A powerful poison enabler.", SkillRarity.A, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.031f, 15f, 1f, 1.0f, 1, 6f, 5f),
        Skill("GACHA_A_GUILLOTINE_THREAD", "Guillotine Thread", "A powerful bleed enabler.", SkillRarity.A, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.031f, 15f, 1f, 1.05f, 1, 6f, 5.2f),
        Skill("GACHA_A_DRAGON_CINDER", "Dragon Cinder", "A powerful burn enabler.", SkillRarity.A, CombatSkillEffectType.ApplyStatus, StatusEffectType.Burn, 0.031f, 15f, 1f, 1.02f, 1, 6f, 5.1f),
        Skill("GACHA_A_PHANTOM_NEEDLE", "Phantom Needle", "A strong hit that opens a long blind window.", SkillRarity.A, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.03f, 15.5f, 1f, 1.18f, 1, 4.2f, 0f),
        Skill("GACHA_A_GUARDIAN_OATH", "Guardian Oath", "Gain a large defense buff.", SkillRarity.A, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.03f, 16f, 1f, 0f, 1, 7f, 8f),
        Skill("GACHA_A_ADRENAL_CHORUS", "Adrenal Chorus", "Gain a large attack buff.", SkillRarity.A, CombatSkillEffectType.BuffSelf, StatusEffectType.AttackBuff, 0.03f, 16f, 1f, 0f, 1, 6.5f, 8f),
        Skill("GACHA_A_REBIRTH_DRAFT", "Rebirth Draft", "Recover a large chunk of HP.", SkillRarity.A, CombatSkillEffectType.Heal, StatusEffectType.None, 0.03f, 16f, 0.95f, 0.16f, 1, 0f, 0f),
        Skill("GACHA_A_RAZOR_TEMPEST", "Razor Tempest", "A four-hit technique with lower per-hit power.", SkillRarity.A, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.03f, 16f, 1.1f, 0.55f, 4, 0f, 0f),

        Skill("GACHA_S_FATE_SEVER", "Fate Sever", "A rare decisive strike that hits hard and causes bleeding.", SkillRarity.S, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.03f, 20f, 1.1f, 2.35f, 1, 6f, 6f),
        Skill("GACHA_S_CROWNBREAKER", "Crownbreaker", "A crushing hit that can briefly stun any foe.", SkillRarity.S, CombatSkillEffectType.ApplyStatus, StatusEffectType.Stun, 0.027f, 22f, 1.15f, 1.9f, 1, 2f, 0f),
        Skill("GACHA_S_IMMORTAL_SPARK", "Immortal Spark", "Heal and gain strong regeneration.", SkillRarity.S, CombatSkillEffectType.BuffSelf, StatusEffectType.Regeneration, 0.026f, 22f, 1.1f, 0.18f, 1, 7f, 7f),
        Skill("GACHA_S_ECLIPSE_BARRAGE", "Eclipse Barrage", "A rare five-hit barrage with controlled damage.", SkillRarity.S, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.027f, 21f, 1.2f, 0.5f, 5, 0f, 0f),
        Skill("GACHA_S_PLAGUE_MONARCH", "Plague Monarch", "A rare poison skill that defines attrition builds.", SkillRarity.S, CombatSkillEffectType.ApplyStatus, StatusEffectType.Poison, 0.026f, 21f, 1.12f, 1.2f, 1, 7f, 7f),
        Skill("GACHA_S_CRIMSON_ECLIPSE", "Crimson Eclipse", "A rare bleed skill that defines pressure builds.", SkillRarity.S, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.026f, 21f, 1.12f, 1.25f, 1, 7f, 7.2f),
        Skill("GACHA_S_SOLAR_EXECUTION", "Solar Execution", "A rare direct strike with enormous burst.", SkillRarity.S, CombatSkillEffectType.Damage, StatusEffectType.None, 0.025f, 22f, 1.2f, 2.65f, 1, 0f, 0f),

        Skill("GACHA_SS_CHRONO_GUILLOTINE", "Chrono Guillotine", "A signature four-hit finisher for burst builds.", SkillRarity.SS, CombatSkillEffectType.MultiHit, StatusEffectType.None, 0.019f, 30f, 1.35f, 0.82f, 4, 0f, 0f),
        Skill("GACHA_SS_SERAPHIC_REBIRTH", "Seraphic Rebirth", "A signature recovery skill with massive regeneration.", SkillRarity.SS, CombatSkillEffectType.BuffSelf, StatusEffectType.Regeneration, 0.018f, 32f, 1.3f, 0.24f, 1, 8f, 9f),
        Skill("GACHA_SS_ABYSS_VERDICT", "Abyss Verdict", "A signature void strike that blinds and hits extremely hard.", SkillRarity.SS, CombatSkillEffectType.ApplyStatus, StatusEffectType.Blind, 0.018f, 32f, 1.35f, 2.9f, 1, 5f, 0f)
    };

    public static List<CombatSkillDefinition> GetGeneralPool()
    {
        List<CombatSkillDefinition> result = CloneBuiltInPool();
        if (!HasActiveCatalogPool())
        {
            return result;
        }

        List<CombatSkillDefinition> catalogPool = activeCatalog.GetGachaPool();
        Dictionary<string, int> indexById = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < result.Count; i++)
        {
            string skillId = NormalizeSkillId(result[i].skillId);
            if (!string.IsNullOrWhiteSpace(skillId) && !indexById.ContainsKey(skillId)) indexById.Add(skillId, i);
        }

        for (int i = 0; i < catalogPool.Count; i++)
        {
            CombatSkillDefinition catalogSkill = catalogPool[i];
            if (catalogSkill == null) continue;

            string skillId = NormalizeSkillId(catalogSkill.skillId);
            if (!string.IsNullOrWhiteSpace(skillId) && indexById.TryGetValue(skillId, out int existingIndex))
            {
                result[existingIndex] = Clone(catalogSkill);
            }
            else
            {
                result.Add(Clone(catalogSkill));
                if (!string.IsNullOrWhiteSpace(skillId)) indexById[skillId] = result.Count - 1;
            }
        }

        ApplyCatalogIconFallbacks(result, catalogPool);
        return result;
    }

    public static CombatSkillDefinition FindGeneralSkill(string skillId)
    {
        string normalizedId = NormalizeSkillId(skillId);
        if (string.IsNullOrWhiteSpace(normalizedId)) return null;

        List<CombatSkillDefinition> pool = GetGeneralPool();
        for (int i = 0; i < pool.Count; i++)
        {
            if (string.Equals(NormalizeSkillId(pool[i].skillId), normalizedId, StringComparison.OrdinalIgnoreCase))
            {
                return Clone(pool[i]);
            }
        }

        return null;
    }

    public static CombatSkillDefinition RollGachaSkill()
    {
        return RollFromPool(GetGeneralPool(), RollRarity());
    }

    public static CombatSkillDefinition RollGachaSkill(SkillRarity rarity)
    {
        return RollFromPool(GetGeneralPool(), rarity);
    }

    private static CombatSkillDefinition RollFromPool(List<CombatSkillDefinition> pool, SkillRarity rarity)
    {
        List<CombatSkillDefinition> candidates = new List<CombatSkillDefinition>();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null && pool[i].rarity == rarity) candidates.Add(pool[i]);
        }

        if (candidates.Count == 0)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] != null && pool[i].rarity == SkillRarity.D) candidates.Add(pool[i]);
            }
        }

        return candidates.Count > 0 ? Clone(candidates[UnityEngine.Random.Range(0, candidates.Count)]) : null;
    }

    public static int ActiveGachaRollCost => HasActiveCatalogPool()
        ? Mathf.Max(0, activeCatalog.gachaRollCost)
        : GachaRollCost;

    public static void SetActiveCatalog(CombatSkillCatalog catalog)
    {
        activeCatalog = catalog;
    }

    public static SkillRarity RollRarity()
    {
        if (HasActiveCatalogPool()) return activeCatalog.RollRarity();

        float roll = UnityEngine.Random.value;
        if (roll < 0.002f) return SkillRarity.SS;
        if (roll < 0.012f) return SkillRarity.S;
        if (roll < 0.052f) return SkillRarity.A;
        if (roll < 0.172f) return SkillRarity.B;
        if (roll < 0.452f) return SkillRarity.C;
        return SkillRarity.D;
    }

    public static CombatSkillDefinition ResolveClassExclusive(CharacterClassConfig config)
    {
        CombatSkillDefinition configured = NormalizeConfiguredSkill(config != null ? config.exclusiveSkill : null, "CLASS_CUSTOM", null);
        if (configured != null) return configured;

        string className = config != null && !string.IsNullOrWhiteSpace(config.className) ? config.className.Trim() : "Player";
        string normalized = className.ToUpperInvariant() == "ASSASIN" ? "ASSASSIN" : className.ToUpperInvariant();

        switch (normalized)
        {
            case "RANGER":
                return Skill("CLASS_RANGER_PIERCING_SHOT", "Piercing Shot", "Class skill: a clean ranged hit that ignores part of the target's guard.", SkillRarity.C, CombatSkillEffectType.Damage, StatusEffectType.None, 0.045f, 9f, 0.85f, 1.35f, 1, 0f, 0f);
            case "TANKER":
                return Skill("CLASS_TANKER_IRON_BREATH", "Iron Breath", "Class skill: recover HP and gain defense.", SkillRarity.C, CombatSkillEffectType.BuffSelf, StatusEffectType.DefenseBuff, 0.042f, 12f, 0.85f, 0.1f, 1, 4f, 3f);
            case "WARRIOR":
                return Skill("CLASS_WARRIOR_CLEAVE", "Cleave", "Class skill: a forceful strike with higher damage.", SkillRarity.C, CombatSkillEffectType.Damage, StatusEffectType.None, 0.045f, 9f, 0.85f, 1.45f, 1, 0f, 0f);
            case "ASSASSIN":
                return Skill("CLASS_ASSASSIN_SHADOW_CUT", "Shadow Cut", "Class skill: a fast cut that can bleed the target.", SkillRarity.C, CombatSkillEffectType.ApplyStatus, StatusEffectType.Bleed, 0.045f, 10f, 0.85f, 1.05f, 1, 3.5f, 2.5f);
            default:
                return Skill($"CLASS_{NormalizeIdSegment(className)}_SIGNATURE", $"{className} Signature", "Class skill: a personal combat technique.", SkillRarity.C, CombatSkillEffectType.Damage, StatusEffectType.None, 0.04f, 10f, 0.85f, 1.25f, 1, 0f, 0f);
        }
    }

    public static CombatSkillDefinition ResolveEnemyExclusive(EnemyConfig enemy)
    {
        CombatSkillDefinition configured = NormalizeConfiguredSkill(enemy != null ? enemy.exclusiveSkill : null, "ENEMY_CUSTOM", enemy != null ? enemy.enemyImage : null);
        if (configured != null) return configured;

        string enemyName = enemy != null && !string.IsNullOrWhiteSpace(enemy.enemyName) ? enemy.enemyName.Trim() : "Enemy";
        SkillRarity rarity = InferSkillRarity(enemy);
        StatusEffectType status = InferEnemySkillStatus(enemy);
        CombatSkillEffectType effectType = status == StatusEffectType.None ? CombatSkillEffectType.Damage : CombatSkillEffectType.ApplyStatus;
        int hitCount = enemy != null && (enemy.doubleAttackRate >= 0.12f || enemy.speed >= 7f) ? 2 : 1;
        float power = 1.05f + GetRarityPowerBonus(rarity);
        if (hitCount > 1) power *= 0.72f;
        float triggerChance = Mathf.Clamp(0.032f + GetRarityIndex(rarity) * 0.004f, 0.03f, 0.055f);
        float cooldown = Mathf.Max(7f, 12f - GetRarityIndex(rarity));
        float statusDuration = enemy != null && enemy.effectDuration > 0f ? enemy.effectDuration : 3f + GetRarityIndex(rarity) * 0.4f;
        float statusMagnitude = InferStatusMagnitude(enemy, status, rarity);

        return Skill(
            $"ENEMY_{NormalizeIdSegment(enemyName)}_EXCLUSIVE",
            $"{enemyName} Art",
            "Enemy-exclusive skill inherited from this opponent's combat style.",
            rarity,
            effectType,
            status,
            triggerChance,
            cooldown,
            0.85f,
            power,
            hitCount,
            statusDuration,
            statusMagnitude);
    }

    public static string NormalizeSkillId(string skillId)
    {
        return string.IsNullOrWhiteSpace(skillId) ? string.Empty : skillId.Trim().ToUpperInvariant();
    }

    public static string GetRarityLabel(SkillRarity rarity)
    {
        return rarity.ToString();
    }

    public static Color GetRarityColor(SkillRarity rarity)
    {
        switch (rarity)
        {
            case SkillRarity.SS: return new Color32(0xFF, 0x55, 0x8E, 0xFF);
            case SkillRarity.C: return new Color32(0x4E, 0xA3, 0x5A, 0xFF);
            case SkillRarity.B: return new Color32(0x3A, 0x7D, 0xC4, 0xFF);
            case SkillRarity.A: return new Color32(0x9A, 0x50, 0xC4, 0xFF);
            case SkillRarity.S: return new Color32(0xD6, 0x9A, 0x25, 0xFF);
            default: return new Color32(0x5E, 0x5E, 0x5E, 0xFF);
        }
    }

    public static string Describe(CombatSkillDefinition skill)
    {
        if (skill == null) return string.Empty;

        List<string> lines = new List<string>
        {
            $"[{GetRarityLabel(skill.rarity)}] {ResolveName(skill)}",
            string.IsNullOrWhiteSpace(skill.description) ? BuildEffectSummary(skill) : skill.description.Trim(),
            $"Trigger: {Mathf.RoundToInt(Mathf.Clamp01(skill.triggerChance) * 100f)}% | CD: {GameTextFormatter.FormatSeconds(skill.cooldown)}"
        };

        return string.Join("\n", lines);
    }

    public static string ResolveName(CombatSkillDefinition skill)
    {
        if (skill == null) return "Unknown Skill";
        return string.IsNullOrWhiteSpace(skill.skillName) ? NormalizeSkillId(skill.skillId) : skill.skillName.Trim();
    }

    public static CombatSkillDefinition Clone(CombatSkillDefinition skill)
    {
        if (skill == null) return null;
        return new CombatSkillDefinition
        {
            skillId = skill.skillId,
            skillName = skill.skillName,
            description = skill.description,
            rarity = skill.rarity,
            icon = skill.icon,
            effectType = skill.effectType,
            statusEffect = skill.statusEffect,
            triggerChance = skill.triggerChance,
            cooldown = skill.cooldown,
            castDuration = skill.castDuration,
            powerMultiplier = skill.powerMultiplier,
            hitCount = skill.hitCount,
            flatPower = skill.flatPower,
            statusDuration = skill.statusDuration,
            statusMagnitude = skill.statusMagnitude
        };
    }

    private static CombatSkillDefinition NormalizeConfiguredSkill(CombatSkillDefinition skill, string fallbackPrefix, Sprite fallbackIcon)
    {
        if (skill == null) return null;
        bool hasExplicitSkill = !string.IsNullOrWhiteSpace(skill.skillId) || !string.IsNullOrWhiteSpace(skill.skillName);
        if (!hasExplicitSkill) return null;

        CombatSkillDefinition clone = Clone(skill);
        if (string.IsNullOrWhiteSpace(clone.skillId))
        {
            clone.skillId = $"{fallbackPrefix}_{NormalizeIdSegment(clone.skillName)}";
        }

        if (string.IsNullOrWhiteSpace(clone.skillName)) clone.skillName = clone.skillId;
        if (clone.icon == null) clone.icon = fallbackIcon;
        clone.triggerChance = Mathf.Clamp(clone.triggerChance <= 0f ? 0.04f : clone.triggerChance, 0.005f, 0.2f);
        clone.cooldown = Mathf.Max(0.5f, clone.cooldown <= 0f ? 9f : clone.cooldown);
        clone.castDuration = Mathf.Max(0.1f, clone.castDuration <= 0f ? 0.85f : clone.castDuration);
        clone.powerMultiplier = Mathf.Max(0f, clone.powerMultiplier);
        clone.hitCount = Mathf.Max(1, clone.hitCount);
        return clone;
    }

    private static CombatSkillDefinition Skill(string id, string name, string description, SkillRarity rarity, CombatSkillEffectType effectType, StatusEffectType status, float triggerChance, float cooldown, float castDuration, float powerMultiplier, int hitCount, float statusDuration, float statusMagnitude)
    {
        return new CombatSkillDefinition
        {
            skillId = id,
            skillName = name,
            description = description,
            rarity = rarity,
            effectType = effectType,
            statusEffect = status,
            triggerChance = triggerChance,
            cooldown = cooldown,
            castDuration = castDuration,
            powerMultiplier = powerMultiplier,
            hitCount = Mathf.Max(1, hitCount),
            statusDuration = statusDuration,
            statusMagnitude = statusMagnitude
        };
    }

    private static SkillRarity InferSkillRarity(EnemyConfig enemy)
    {
        if (enemy == null) return SkillRarity.D;
        if (enemy.isBoss || enemy.bossArchetype != BossArchetype.None) return SkillRarity.S;
        if (enemy.level >= 60) return SkillRarity.A;
        if (enemy.level >= 30) return SkillRarity.B;
        if (enemy.level >= 10) return SkillRarity.C;
        return SkillRarity.D;
    }

    private static StatusEffectType InferEnemySkillStatus(EnemyConfig enemy)
    {
        if (enemy == null) return StatusEffectType.None;
        if (enemy.onHitEffect != StatusEffectType.None) return enemy.onHitEffect;

        switch (enemy.bossArchetype)
        {
            case BossArchetype.Bear: return StatusEffectType.Bleed;
            case BossArchetype.SpiderQueen: return StatusEffectType.Poison;
            case BossArchetype.FireDragon: return StatusEffectType.Burn;
            case BossArchetype.DarkKing: return StatusEffectType.Stun;
            case BossArchetype.DarkKnight: return StatusEffectType.Blind;
            default: return StatusEffectType.None;
        }
    }

    private static float InferStatusMagnitude(EnemyConfig enemy, StatusEffectType status, SkillRarity rarity)
    {
        if (status == StatusEffectType.None) return 0f;
        if (status == StatusEffectType.Stun || status == StatusEffectType.Blind) return 0f;
        float attack = enemy != null ? Mathf.Max(1f, enemy.atk) : 5f;
        return Mathf.Round((attack * (0.15f + GetRarityIndex(rarity) * 0.025f)) * 100f) / 100f;
    }

    private static float GetRarityPowerBonus(SkillRarity rarity)
    {
        return GetRarityIndex(rarity) * 0.12f;
    }

    private static int GetRarityIndex(SkillRarity rarity)
    {
        switch (rarity)
        {
            case SkillRarity.C: return 1;
            case SkillRarity.B: return 2;
            case SkillRarity.A: return 3;
            case SkillRarity.S: return 4;
            case SkillRarity.SS: return 5;
            default: return 0;
        }
    }

    private static string BuildEffectSummary(CombatSkillDefinition skill)
    {
        switch (skill.effectType)
        {
            case CombatSkillEffectType.Heal:
                return "Restores HP.";
            case CombatSkillEffectType.ApplyStatus:
                return skill.statusEffect == StatusEffectType.None ? "Special attack." : $"Applies {skill.statusEffect}.";
            case CombatSkillEffectType.CleanseSelf:
                return "Removes harmful status effects.";
            case CombatSkillEffectType.BuffSelf:
                return skill.statusEffect == StatusEffectType.None ? "Self buff." : $"Gains {skill.statusEffect}.";
            case CombatSkillEffectType.MultiHit:
                return $"Hits {Mathf.Max(1, skill.hitCount)} times.";
            default:
                return "Deals damage.";
        }
    }

    private static string NormalizeIdSegment(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "UNKNOWN";
        char[] chars = value.Trim().ToUpperInvariant().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
        }

        return new string(chars).Trim('_');
    }

    private static bool HasActiveCatalogPool()
    {
        return activeCatalog != null && activeCatalog.HasGachaSkills;
    }

    private static List<CombatSkillDefinition> CloneBuiltInPool()
    {
        List<CombatSkillDefinition> result = new List<CombatSkillDefinition>(GeneralPool.Length);
        for (int i = 0; i < GeneralPool.Length; i++)
        {
            result.Add(Clone(GeneralPool[i]));
        }

        return result;
    }

    private static void ApplyCatalogIconFallbacks(List<CombatSkillDefinition> targetPool, List<CombatSkillDefinition> catalogPool)
    {
        if (targetPool == null || catalogPool == null || catalogPool.Count == 0) return;

        for (int i = 0; i < targetPool.Count; i++)
        {
            CombatSkillDefinition skill = targetPool[i];
            if (skill == null || skill.icon != null) continue;

            Sprite fallbackIcon = FindCatalogIcon(catalogPool, skill.rarity, skill.effectType, skill.statusEffect);
            if (fallbackIcon == null) fallbackIcon = FindCatalogIcon(catalogPool, skill.rarity, skill.effectType, StatusEffectType.None);
            if (fallbackIcon == null) fallbackIcon = FindCatalogIcon(catalogPool, skill.rarity, CombatSkillEffectType.Damage, StatusEffectType.None);
            if (fallbackIcon == null) fallbackIcon = FindAnyCatalogIcon(catalogPool);
            if (fallbackIcon != null) skill.icon = fallbackIcon;
        }
    }

    private static Sprite FindCatalogIcon(List<CombatSkillDefinition> catalogPool, SkillRarity rarity, CombatSkillEffectType effectType, StatusEffectType statusEffect)
    {
        for (int i = 0; i < catalogPool.Count; i++)
        {
            CombatSkillDefinition candidate = catalogPool[i];
            if (candidate != null &&
                candidate.icon != null &&
                candidate.rarity == rarity &&
                candidate.effectType == effectType &&
                candidate.statusEffect == statusEffect)
            {
                return candidate.icon;
            }
        }

        for (int i = 0; i < catalogPool.Count; i++)
        {
            CombatSkillDefinition candidate = catalogPool[i];
            if (candidate != null &&
                candidate.icon != null &&
                candidate.effectType == effectType &&
                candidate.statusEffect == statusEffect)
            {
                return candidate.icon;
            }
        }

        return null;
    }

    private static Sprite FindAnyCatalogIcon(List<CombatSkillDefinition> catalogPool)
    {
        for (int i = 0; i < catalogPool.Count; i++)
        {
            if (catalogPool[i] != null && catalogPool[i].icon != null) return catalogPool[i].icon;
        }

        return null;
    }
}
