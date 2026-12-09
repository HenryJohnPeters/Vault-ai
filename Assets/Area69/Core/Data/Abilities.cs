using System.Collections.Generic;

namespace Area69
{
    public sealed class AbilityDef
    {
        public string id, name, desc;
        public string type = "attack";   // attack | heal | shield | buff | debuff | summon | passive
        public string reach = "melee";   // melee (front row first) | ranged (any target)
        public string target = "one";    // one | row | all | self | ally | allies | everyone
        public float power = 1f;         // × attack (attacks) or × healing power (heals/shields)
        public int hits = 1;
        public string element = "";      // "" = the user's own element
        public float pen;                // armour penetration 0..1
        public int cd;                   // cooldown in the user's own turns (0 = basic attack)
        public string status = "";       // status applied to the target(s)
        public float chance = 1f;
        public int turns = 2;
        public float sval;               // status strength (meaning depends on the status)
        public string selfStatus = "";   // status applied to the user
        public int selfTurns = 2;
        public float selfVal;
        public string special = "";      // engine hook: lifesteal | vsmachine | execute | steal | random | actagain | revive | loot | selfdestruct | cleanse | everyoneStun | copy | sabotage
        public string sfx = "hit";

        public AbilityDef St(string s, float chance, int turns, float val = 0) { status = s; this.chance = chance; this.turns = turns; sval = val; return this; }
        public AbilityDef Self(string s, int turns, float val = 0) { selfStatus = s; selfTurns = turns; selfVal = val; return this; }
        public AbilityDef El(string e) { element = e; return this; }
        public AbilityDef Sp(string s) { special = s; return this; }
        public AbilityDef Hits(int n) { hits = n; return this; }
        public AbilityDef Pen(float p) { pen = p; return this; }
        public AbilityDef Sfx(string s) { sfx = s; return this; }
    }

    public sealed class StatusDef
    {
        public string id, name, desc, icon;
        public bool bad;
    }

    public static class AbilityData
    {
        static AbilityDef A(string id, string name, string type, string reach, string target, float power, int cd, string desc)
        {
            return new AbilityDef { id = id, name = name, type = type, reach = reach, target = target, power = power, cd = cd, desc = desc };
        }

        public static readonly List<StatusDef> Statuses = new List<StatusDef>
        {
            new StatusDef { id = "poison", name = "Poisoned", icon = "☠", bad = true, desc = "Loses health every turn. Machines are immune." },
            new StatusDef { id = "rad", name = "Irradiated", icon = "☢", bad = true, desc = "Loses health every turn and defence is reduced. Machines are immune." },
            new StatusDef { id = "bleed", name = "Bleeding", icon = "✂", bad = true, desc = "Loses health whenever it acts." },
            new StatusDef { id = "burn", name = "On Fire", icon = "♨", bad = true, desc = "Loses health every turn. Spreads panic." },
            new StatusDef { id = "shock", name = "Stunned", icon = "⚡", bad = true, desc = "Misses its next turn." },
            new StatusDef { id = "disrupt", name = "Disrupted", icon = "⌁", bad = true, desc = "Machines only: misses turns and loses defence." },
            new StatusDef { id = "pin", name = "Pinned", icon = "⚓", bad = true, desc = "Cannot act or dodge." },
            new StatusDef { id = "tangle", name = "Red Tape", icon = "✉", bad = true, desc = "Buried in paperwork: acts last and deals less damage." },
            new StatusDef { id = "fear", name = "Rattled", icon = "!", bad = true, desc = "Attack reduced." },
            new StatusDef { id = "mark", name = "Marked", icon = "◎", bad = true, desc = "Takes extra damage from everything." },
            new StatusDef { id = "slow", name = "Slowed", icon = "…", bad = true, desc = "Speed reduced." },
            new StatusDef { id = "charm", name = "Confused", icon = "?", bad = true, desc = "Attacks its own side on its next turn." },
            new StatusDef { id = "bored", name = "Bored", icon = "z", bad = true, desc = "Attack and speed reduced. May fall asleep." },
            new StatusDef { id = "shield", name = "Shielded", icon = "◈", desc = "Absorbs damage." },
            new StatusDef { id = "regen", name = "Regenerating", icon = "+", desc = "Recovers health every turn." },
            new StatusDef { id = "guard", name = "Braced", icon = "▣", desc = "Defence greatly increased." },
            new StatusDef { id = "taunt", name = "Taunting", icon = "☛", desc = "Enemies must target this unit." },
            new StatusDef { id = "haste", name = "Hasty", icon = "»", desc = "Speed increased." },
            new StatusDef { id = "rage", name = "Furious", icon = "✸", desc = "Attack increased." },
            new StatusDef { id = "cloak", name = "Hidden", icon = "◌", desc = "Cannot be targeted by single attacks." },
            new StatusDef { id = "summoned", name = "Temporary", icon = "⌛", desc = "Will vanish when this runs out." },
        };

        public static readonly List<AbilityDef> All = new List<AbilityDef>
        {
            // ------------------------------------------------------------ basics
            A("strike", "Strike", "attack", "melee", "one", 1.0f, 0, "A basic melee attack."),
            A("shoot", "Shoot", "attack", "ranged", "one", 0.9f, 0, "A basic ranged attack.").Sfx("shot"),
            A("zapbasic", "Zap", "attack", "ranged", "one", 0.9f, 0, "A basic electrical attack.").El("SPARK").Sfx("zap"),

            // ------------------------------------------------------------ gene abilities
            A("bodyslam", "Body Slam", "attack", "melee", "one", 1.7f, 3, "Falls on the enemy. Usually on purpose.").St("shock", 0.35f, 1),
            A("doubleact", "Double Act", "passive", "melee", "self", 0, 0, "25% chance to act twice.").Sp("actagain"),
            A("radaura", "Radioactive Aura", "passive", "melee", "self", 0, 0, "Melee attackers are irradiated.").Sp("radaura"),
            A("refract", "Refraction", "passive", "melee", "self", 0, 0, "Reflects a third of ranged damage.").Sp("refract"),
            A("ambush", "Ambush", "attack", "melee", "one", 1.9f, 3, "Strikes from hiding; ignores the front row.").Sp("anyrow").Self("cloak", 1),
            A("eyebeam", "Eye Beam", "attack", "ranged", "one", 1.6f, 2, "A searing beam.").El("SPARK").Pen(0.3f).St("burn", 0.4f, 2, 0.05f).Sfx("laser"),
            A("bite", "Bite", "attack", "melee", "one", 1.4f, 1, "Chomp.").St("bleed", 0.4f, 2, 0.05f),
            A("peck", "Peck", "attack", "melee", "one", 1.2f, 1, "Ignores most armour.").Pen(0.7f),
            A("drain", "Drain", "attack", "melee", "one", 1.1f, 2, "Heals the user for the damage dealt.").Sp("lifesteal"),
            A("chorus", "Chorus", "attack", "ranged", "all", 0.75f, 3, "Every mouth at once.").El("MIND").St("fear", 0.5f, 2, 0.2f).Sfx("scream"),
            A("shriek", "Shriek", "attack", "ranged", "row", 0.7f, 3, "Stuns the front row with sheer volume.").El("MIND").St("shock", 0.55f, 1).Sfx("scream"),
            A("slash", "Slash", "attack", "melee", "one", 1.3f, 1, "Causes bleeding.").St("bleed", 0.7f, 3, 0.05f),
            A("flurry", "Flurry", "attack", "melee", "one", 0.55f, 2, "Four quick blows.").Hits(4),
            A("grapple", "Grapple", "attack", "melee", "one", 0.8f, 3, "Pins the enemy in place.").St("pin", 0.8f, 2),
            A("piston", "Piston Punch", "attack", "melee", "one", 1.9f, 3, "A hydraulic haymaker.").Pen(0.4f).El("STEEL"),
            A("snip", "Snip", "attack", "melee", "one", 1.3f, 2, "Cuts straight through shields.").Sp("breakshield").Pen(0.3f),
            A("kick", "Hydraulic Kick", "attack", "melee", "one", 1.5f, 2, "Punts the target; it acts later.").St("slow", 0.8f, 2, 0.3f),
            A("tailwhip", "Tail Whip", "attack", "melee", "row", 0.7f, 2, "Sweeps the front row."),
            A("hunker", "Hunker Down", "buff", "melee", "self", 0, 3, "Braces and taunts.").Self("guard", 2, 0.6f).Sp("taunt"),
            A("divebomb", "Dive Bomb", "attack", "ranged", "one", 1.6f, 2, "From above. Hits any row.").Sfx("whoosh"),
            A("strafe", "Strafing Run", "attack", "ranged", "all", 0.7f, 3, "Rakes the whole enemy line.").Sfx("shot"),
            A("headbutt", "Headbutt", "attack", "melee", "one", 1.3f, 2, "May stun.").St("shock", 0.3f, 1),
            A("decree", "Royal Decree", "buff", "ranged", "allies", 0, 4, "Rallies all allies: more attack.").St("rage", 1f, 3, 0.25f).Sfx("fanfare"),
            A("frenzy", "Frenzy", "attack", "melee", "one", 0.8f, 3, "Three wild hits; lowers own defence.").Hits(3).Self("mark", 2, 0.2f),
            A("multiply", "Multiply", "summon", "melee", "self", 0.5f, 4, "Splits off a temporary copy.").Sp("copy").Sfx("pop"),
            A("analyse", "Analyse", "debuff", "ranged", "one", 0, 3, "Marks an enemy: it takes much more damage.").St("mark", 1f, 3, 0.35f).Sfx("beep"),
            A("mindblast", "Mind Blast", "attack", "ranged", "one", 1.5f, 2, "Ignores armour entirely.").El("MIND").Pen(1f).Sfx("psi"),
            A("goo", "Soothing Goo", "heal", "ranged", "ally", 1.4f, 2, "Heals an ally. Sticky.").Sfx("heal"),
            A("sporecloud", "Spore Cloud", "attack", "ranged", "row", 0.4f, 3, "Poisons a whole row.").St("poison", 0.9f, 3, 0.07f).Sfx("puff"),
            A("zap", "Zap", "attack", "ranged", "one", 1.3f, 2, "May stun. Devastating to machines.").El("SPARK").St("shock", 0.35f, 1).Sp("vsmachine").Sfx("zap"),
            A("meltdown", "Meltdown", "attack", "ranged", "all", 1.1f, 5, "Irradiates everyone, including itself.").El("RAD").St("rad", 0.9f, 3, 0.06f).Self("rad", 2, 0.06f).Sfx("boom"),
            A("redtape", "Red Tape", "debuff", "ranged", "one", 0.4f, 3, "Buries the target in forms.").El("ADMIN").St("tangle", 0.9f, 3, 0.3f).Sfx("stamp"),
            A("voidgulp", "Void Gulp", "attack", "melee", "one", 1.3f, 3, "Swallows part of the enemy; brings back extra loot.").El("VOID").Sp("loot").Sfx("gulp"),
            A("fallout", "Fallout", "attack", "ranged", "all", 0.6f, 4, "Showers the enemy line in radiation.").El("RAD").St("rad", 1f, 3, 0.06f).Sfx("boom"),
            A("fortress", "Fortress", "buff", "melee", "allies", 0, 5, "Shields the whole squad.").St("shield", 1f, 3, 0.25f).Sfx("shield"),
            A("meeting", "Mandatory Meeting", "debuff", "ranged", "everyone", 0, 6, "Stuns EVERYBODY. Could have been an email.").St("shock", 1f, 1).El("ADMIN").Sfx("stamp"),
            A("discoinferno", "Disco Inferno", "attack", "ranged", "all", 0.9f, 4, "Beams everywhere.").El("SPARK").St("burn", 0.5f, 2, 0.05f).Sfx("laser"),

            // ------------------------------------------------------------ species abilities
            A("throttle", "Throttle", "debuff", "ranged", "one", 0.6f, 2, "Slows an enemy to dial-up speeds. Disrupts machines.").El("SPARK").St("slow", 1f, 3, 0.4f).Sp("vsmachine").Sfx("zap"),
            A("buffering", "Buffering…", "debuff", "ranged", "all", 0, 5, "Every enemy lags.").St("slow", 0.8f, 2, 0.3f).Sfx("beep"),
            A("sneeze", "Angry Sneeze", "attack", "ranged", "row", 0.9f, 3, "A radioactive sneeze that clears the front row.").El("RAD").St("rad", 0.7f, 3, 0.06f).Sfx("sneeze"),
            A("tantrum", "Tantrum", "attack", "melee", "all", 0.8f, 4, "Furious at everyone equally.").El("RAD").Self("rage", 3, 0.3f).Sfx("boom"),
            A("clammyhug", "Clammy Hug", "heal", "melee", "ally", 1.6f, 2, "Heals an ally and puts out fires.").Sp("cleanse").Sfx("squelch"),
            A("damppatch", "Damp Patch", "debuff", "ranged", "all", 0.3f, 4, "Everything is slippery now. Machines rust.").El("MOIST").St("slow", 0.8f, 3, 0.25f).Sp("vsmachine").Sfx("squelch"),
            A("eggstrike", "Egg Ordnance", "attack", "ranged", "row", 1.0f, 2, "Explosive eggs. Free range.").El("STEEL").Sfx("boom"),
            A("rollout", "Roll Out", "attack", "melee", "all", 0.7f, 4, "Transforms and runs everyone over.").El("STEEL").Sfx("engine"),
            A("audit", "Audit", "debuff", "ranged", "one", 0.7f, 2, "Finds every weakness. Marks and rattles the target.").El("ADMIN").St("mark", 1f, 3, 0.3f).Sfx("stamp"),
            A("writeoff", "Write-Off", "attack", "ranged", "one", 2.2f, 4, "Declares the target a loss. Massive damage to marked enemies.").El("ADMIN").Sp("execute").Sfx("stamp"),
            A("borrowbrain", "Borrow Brain", "debuff", "melee", "one", 0.6f, 3, "The target attacks its own side next turn.").El("MIND").St("charm", 0.75f, 1).Sfx("psi"),
            A("pileon", "Pile On", "attack", "melee", "one", 0.6f, 2, "Hits once per living ally.").Sp("perally"),
            A("anecdote", "Lengthy Anecdote", "debuff", "ranged", "all", 0, 3, "Bores the whole enemy team.").El("VOID").St("bored", 0.9f, 3, 0.25f).Sfx("drone"),
            A("wronganswer", "Confident Wrong Answer", "attack", "ranged", "one", 1.0f, 1, "Does something. Not necessarily to the enemy.").Sp("random").Sfx("beep"),
            A("glowpunch", "Glow Punch", "attack", "melee", "one", 1.4f, 1, "Leaves a handprint that shows up in the dark.").El("RAD").St("rad", 0.5f, 2, 0.05f),
            A("honk", "HONK", "debuff", "ranged", "all", 0.3f, 3, "Pure, distilled menace. Rattles everyone and taunts.").St("fear", 0.9f, 2, 0.25f).Sp("taunt").Sfx("honk"),
            A("haveyoueaten", "Have You Eaten?", "heal", "ranged", "allies", 0.9f, 3, "Soup for everyone. Heals and regenerates.").St("regen", 1f, 3, 0.06f).Sfx("heal"),
            A("slipper", "The Slipper", "attack", "ranged", "one", 1.8f, 2, "Thrown with terrifying accuracy. Never misses.").Sp("sure").Pen(0.3f).Sfx("whoosh"),
            A("nutbarrage", "Nut Barrage", "attack", "ranged", "one", 0.6f, 1, "Three high-velocity acorns.").Hits(3).El("STEEL").Sfx("shot"),
            A("illbeback", "Back In A Minute", "passive", "melee", "self", 0, 0, "Once per battle, gets back up at half health.").Sp("revive"),
            A("skin", "Form A Skin", "shield", "melee", "self", 2.2f, 3, "A thick skin absorbs damage.").Self("taunt", 2).Sfx("squelch"),
            A("engulf", "Engulf", "attack", "melee", "one", 1.0f, 3, "Swallows an enemy whole for a bit.").St("pin", 0.9f, 2).Sfx("gulp"),
            A("precisionstrike", "Precision Strike", "attack", "ranged", "one", 1.3f, 1, "Hits any row, usually in the eye.").St("fear", 0.4f, 2, 0.15f).Sfx("whoosh"),
            A("rummage", "Rummage", "attack", "melee", "one", 1.0f, 2, "Steals a buff and extra loot.").Sp("steal"),
            A("cheekdimension", "Cheek Dimension", "attack", "melee", "one", 1.2f, 3, "Stores an enemy in its cheeks for a turn.").El("VOID").St("pin", 0.9f, 1).Sp("loot").Sfx("gulp"),
            A("wheelspin", "Wheel Spin", "buff", "melee", "allies", 0, 4, "Charges the whole squad: haste.").St("haste", 1f, 3, 0.3f).Sfx("zap"),
            A("nicecuppa", "Nice Cuppa", "heal", "ranged", "ally", 1.3f, 1, "Heals and cures all ailments.").Sp("cleanse").Sfx("heal"),
            A("penaltynotice", "Penalty Charge Notice", "attack", "ranged", "one", 1.2f, 2, "Pins the target with a fine.").El("ADMIN").St("pin", 0.7f, 2).Sfx("stamp"),
            A("clamp", "Wheel Clamp", "debuff", "melee", "one", 0.5f, 3, "The target isn't going anywhere.").St("pin", 1f, 3).El("ADMIN").Sfx("clank"),
            A("dropthebass", "Drop The Bass", "buff", "ranged", "allies", 0, 4, "The squad moves faster and hits harder.").St("haste", 1f, 3, 0.25f).Sp("alsorage").Sfx("bass"),
            A("strobe", "Strobe", "debuff", "ranged", "all", 0.4f, 3, "Dazzles every enemy.").El("SPARK").St("shock", 0.3f, 1).Sfx("laser"),
            A("fetchcoffee", "Fetch Coffee", "buff", "ranged", "ally", 0, 2, "An ally acts sooner and heals a little.").St("haste", 1f, 3, 0.35f).Sp("smallheal").Sfx("heal"),
            A("undermine", "Undermine", "attack", "melee", "one", 1.4f, 2, "Digs under the target. Wrecks structures and armour.").Pen(0.6f).Sp("vsmachine").Sfx("dig"),
            A("ominous", "Ominous Presence", "debuff", "ranged", "all", 0, 3, "The enemy senses doom.").El("MIND").St("fear", 1f, 3, 0.25f).Sfx("psi"),
            A("dispense", "Dispense", "attack", "ranged", "one", 1.5f, 2, "Fires a can at lethal speed. May heal an ally instead.").El("STEEL").Sp("random").Sfx("clank"),
            A("exactchange", "Exact Change Only", "debuff", "ranged", "all", 0.3f, 4, "Tangles the whole enemy team in refusal.").El("ADMIN").St("tangle", 0.7f, 2, 0.25f).Sfx("clank"),
            A("royaltantrum", "Royal Tantrum", "attack", "ranged", "all", 1.1f, 4, "Do you KNOW who his uncle is?").El("VOID").St("fear", 0.6f, 2, 0.2f).Sfx("boom"),

            // ------------------------------------------------------------ role / shared
            A("warcry", "War Cry", "buff", "ranged", "allies", 0, 4, "All allies gain attack.").St("rage", 1f, 3, 0.2f).Sfx("fanfare"),
            A("taunt", "Taunt", "buff", "melee", "self", 0, 3, "Forces enemies to target this unit and braces.").Self("guard", 2, 0.4f).Sp("taunt"),
            A("patchup", "Patch Up", "heal", "ranged", "ally", 1.3f, 1, "Heals one ally.").Sfx("heal"),
            A("grouphug", "Group Hug", "heal", "ranged", "allies", 0.7f, 3, "Heals every ally.").Sfx("heal"),
            A("overcharge", "Overcharge", "attack", "ranged", "all", 0.8f, 4, "Electrifies every enemy.").El("SPARK").St("shock", 0.25f, 1).Sp("vsmachine").Sfx("zap"),
            A("backstab", "Backstab", "attack", "melee", "one", 2.2f, 3, "Targets the back row for huge damage.").Sp("anyrow").Pen(0.3f),
            A("peptalk", "Pep Talk", "buff", "ranged", "ally", 0, 2, "An ally gains haste and attack.").St("haste", 1f, 3, 0.3f).Sp("alsorage").Sfx("fanfare"),
            A("spanner", "Spanner In The Works", "debuff", "melee", "one", 0.9f, 2, "Disrupts a machine.").St("disrupt", 1f, 2).Sp("vsmachine").Sfx("clank"),
            A("emp", "EMP", "debuff", "ranged", "all", 0.5f, 5, "Disrupts every enemy machine.").El("SPARK").St("disrupt", 1f, 2).Sp("vsmachine").Sfx("zap"),

            // ------------------------------------------------------------ human class abilities
            A("hypothesis", "Hypothesis", "debuff", "ranged", "one", 0, 2, "Identifies a weakness: the target is marked.").St("mark", 1f, 3, 0.3f).Sfx("beep"),
            A("grenade", "Experimental Grenade", "attack", "ranged", "row", 1.0f, 3, "Does something different every time.").Sp("randomelement").Sfx("boom"),
            A("burst", "Burst Fire", "attack", "ranged", "one", 0.65f, 1, "Three rounds.").Hits(3).Sfx("shot"),
            A("suppress", "Suppressing Fire", "attack", "ranged", "all", 0.5f, 3, "Rattles the whole enemy team.").St("fear", 0.7f, 2, 0.2f).Sfx("shot"),
            A("wrench", "Percussive Maintenance", "attack", "melee", "one", 1.3f, 1, "Devastating against machines.").Sp("vsmachine").Sfx("clank"),
            A("barricade", "Improvised Barricade", "shield", "ranged", "allies", 0.8f, 4, "Shields the whole squad.").Sfx("shield"),
            A("adrenaline", "Adrenaline Shot", "buff", "ranged", "ally", 0, 3, "An ally gains haste and attack.").St("haste", 1f, 3, 0.35f).Sp("alsorage").Sfx("heal"),
            A("triage", "Triage", "heal", "ranged", "allies", 0.8f, 3, "Heals all allies and cures ailments.").Sp("cleanse").Sfx("heal"),
            A("flare", "Flare", "debuff", "ranged", "all", 0, 3, "Marks every enemy.").St("mark", 1f, 2, 0.2f).Sfx("whoosh"),
            A("quickshot", "Quick Shot", "attack", "ranged", "one", 1.1f, 1, "Always goes first next round.").Self("haste", 2, 0.4f).Sfx("shot"),
            A("headshot", "Headshot", "attack", "ranged", "one", 2.4f, 3, "Enormous damage. Ignores half of armour.").Pen(0.5f).Sp("sure").Sfx("shot"),
            A("overwatch", "Overwatch", "buff", "ranged", "self", 0, 3, "Takes aim: next attacks crit far more often.").Self("rage", 3, 0.35f).Sfx("beep"),
            A("minigun", "Minigun", "attack", "ranged", "all", 0.7f, 2, "Hoses the whole enemy line.").Sfx("shot"),
            A("rocket", "Rocket", "attack", "ranged", "row", 1.5f, 4, "Flattens a whole row.").St("burn", 0.5f, 2, 0.05f).Sfx("boom"),
            A("fieldrepair", "Field Repair", "heal", "ranged", "ally", 1.5f, 1, "Repairs a machine (or patches a person, badly).").Sp("machineheal").Sfx("clank"),
            A("overclock", "Overclock", "buff", "ranged", "ally", 0, 3, "An ally gains a lot of attack.").St("rage", 1f, 3, 0.4f).Sfx("zap"),
            A("hack", "Hack", "debuff", "ranged", "one", 0.5f, 2, "Disrupts a machine; may turn it on its friends.").St("disrupt", 1f, 2).Sp("hackturn").El("SPARK").Sfx("beep"),
            A("virus", "Virus", "attack", "ranged", "all", 0.45f, 4, "Damages and disrupts all machines.").El("SPARK").St("disrupt", 0.6f, 1).Sp("vsmachine").Sfx("beep"),
            A("mutagendart", "Mutagen Dart", "attack", "ranged", "one", 0.8f, 1, "Poisons or irradiates, depending on the batch.").St("poison", 0.9f, 3, 0.07f).Sfx("whoosh"),
            A("splice", "Field Splice", "buff", "ranged", "ally", 0, 4, "An alien ally gains attack and regeneration.").St("regen", 1f, 3, 0.08f).Sp("alsorage").Sfx("heal"),
            A("reboot", "Reboot", "heal", "ranged", "ally", 2.2f, 4, "Restores a machine and clears disruption.").Sp("machineheal").Sfx("beep"),
            A("launchdrone", "Launch Drone", "summon", "ranged", "self", 0.6f, 4, "Deploys a temporary attack drone.").Sp("drone").Sfx("whoosh"),
            A("sic", "Sic 'Em", "buff", "ranged", "ally", 0, 3, "An alien ally acts immediately and furiously.").St("rage", 1f, 2, 0.3f).Sp("actnow").Sfx("fanfare"),
            A("net", "Containment Net", "debuff", "ranged", "one", 0.3f, 2, "Pins a target. Makes captures far easier.").St("pin", 0.9f, 2).Sp("capturebonus").Sfx("whoosh"),
            A("trap", "Snare Trap", "attack", "ranged", "one", 1.1f, 2, "Damages and pins.").St("pin", 0.7f, 2).Sfx("clank"),
            A("forage", "Forage", "heal", "melee", "self", 1.6f, 3, "Heals and cures itself with something it found.").Sp("cleanse").Sfx("heal"),
            A("cloak", "Cloak", "buff", "melee", "self", 0, 3, "Becomes untargetable and gains attack.").Self("cloak", 2).Sp("selfrage").Sfx("whoosh"),
            A("overdrive", "Overdrive", "attack", "melee", "one", 0.9f, 3, "Three piston blows; overheats.").Hits(3).Pen(0.3f).Self("slow", 2, 0.2f).El("STEEL").Sfx("clank"),

            // ------------------------------------------------------------ robot abilities
            A("taser", "Taser", "attack", "ranged", "one", 1.0f, 1, "May stun.").El("SPARK").St("shock", 0.4f, 1).Sfx("zap"),
            A("autocannon", "Autocannon", "attack", "ranged", "one", 0.7f, 1, "Two heavy rounds.").Hits(2).El("STEEL").Sfx("shot"),
            A("missiles", "Micro-Missiles", "attack", "ranged", "all", 0.75f, 3, "A spread of tiny, enthusiastic missiles.").El("STEEL").Sfx("boom"),
            A("injection", "Injection", "heal", "melee", "ally", 1.5f, 1, "This won't hurt a bit. (It will.)").Sp("cleanse").Sfx("heal"),
            A("magnet", "Magnet", "debuff", "ranged", "one", 0.6f, 2, "Strips a shield and pulls loot.").Sp("breakshield").Sfx("clank"),
            A("wreckingball", "Wrecking Ball", "attack", "melee", "row", 1.2f, 3, "Demolishes the front row.").El("STEEL").St("shock", 0.25f, 1).Sfx("boom"),
            A("scan", "Deep Scan", "debuff", "ranged", "all", 0, 3, "Marks every enemy.").St("mark", 1f, 3, 0.2f).Sfx("beep"),
            A("toastpop", "Toast Pop", "attack", "ranged", "one", 1.2f, 1, "Launches burning toast.").St("burn", 0.5f, 2, 0.05f).Sfx("pop"),
            A("spincycle", "Spin Cycle", "attack", "melee", "all", 0.7f, 3, "A terrible, sudsy whirlwind.").El("MOIST").St("slow", 0.5f, 2, 0.2f).Sfx("engine"),
            A("selfrepair", "Self-Repair", "heal", "melee", "self", 1.6f, 3, "Fixes itself with whatever is to hand.").Sp("machineheal").Sfx("clank"),

            // ------------------------------------------------------------ structure abilities
            A("turretfire", "Turret Fire", "attack", "ranged", "one", 1.0f, 0, "Automated fire.").El("STEEL").Sfx("shot"),
            A("lasergrid", "Laser Grid", "attack", "ranged", "row", 0.8f, 1, "Slices the front row.").El("SPARK").Pen(0.4f).Sfx("laser"),
            A("projectshield", "Project Shield", "shield", "ranged", "allies", 0.9f, 2, "Shields every defender.").Sfx("shield"),
            A("jam", "Jamming Field", "debuff", "ranged", "all", 0, 2, "Disrupts enemy machines.").St("disrupt", 0.7f, 1).Sp("vsmachine").Sfx("beep"),
            A("holdline", "Hold The Line", "buff", "melee", "self", 0, 1, "Braces and draws fire.").Self("guard", 2, 0.5f).Sp("taunt"),
            A("springtrap", "Spring Trap", "attack", "ranged", "one", 1.3f, 1, "Damages and pins an attacker.").St("pin", 0.6f, 1).Sfx("clank"),
            A("alarm", "Sound The Alarm", "buff", "ranged", "allies", 0, 3, "All defenders gain haste.").St("haste", 1f, 2, 0.25f).Sfx("alarm"),
            A("dronestrike", "Drone Strike", "attack", "ranged", "one", 1.1f, 1, "Hits any row.").El("STEEL").Sfx("shot"),

            // ------------------------------------------------------------ enemy abilities
            A("toastfling", "Fling Toast", "attack", "ranged", "one", 1.0f, 0, "Hot bread, thrown hard.").St("burn", 0.25f, 2, 0.04f).Sfx("pop"),
            A("vacuum", "Vacuum", "attack", "melee", "one", 1.0f, 1, "Strips shields and dignity.").Sp("breakshield").Sfx("engine"),
            A("lasershot", "Laser Rifle", "attack", "ranged", "one", 1.1f, 0, "Standard-issue alien sidearm.").El("SPARK").Sfx("laser"),
            A("plasma", "Plasma Lob", "attack", "ranged", "row", 1.0f, 2, "Splashes a whole row.").El("SPARK").St("burn", 0.5f, 2, 0.05f).Sfx("boom"),
            A("acid", "Acid Spit", "attack", "ranged", "one", 1.0f, 1, "Melts armour.").St("mark", 0.8f, 3, 0.25f).El("FLESH").Sfx("squelch"),
            A("selfdestruct", "Self-Destruct", "attack", "melee", "all", 1.6f, 3, "Takes everyone with it.").Sp("selfdestruct").Sfx("boom"),
            A("optimise", "Optimise", "attack", "ranged", "one", 1.2f, 2, "Removes the least efficient organism.").Sp("execute").El("STEEL").Sfx("beep"),
            A("firewall", "Firewall", "shield", "ranged", "allies", 0.8f, 3, "Shields all allies.").Sfx("shield"),
            A("orbital", "Orbital Strike", "attack", "ranged", "all", 1.3f, 4, "From very high up.").El("VOID").St("burn", 0.5f, 2, 0.05f).Sfx("boom"),
            A("stomp", "Stomp", "attack", "melee", "row", 1.2f, 2, "Flattens the front row.").St("shock", 0.3f, 1).Sfx("boom"),
            A("roar", "Roar", "debuff", "ranged", "all", 0, 3, "Rattles everyone.").St("fear", 0.9f, 2, 0.25f).Sfx("scream"),
            A("regrow", "Regrow", "heal", "melee", "self", 1.2f, 3, "Grows back what you removed.").Self("regen", 3, 0.06f).Sfx("squelch"),
            A("sabotage", "Sabotage", "attack", "ranged", "one", 1.5f, 2, "Targets structures and machines first.").Sp("sabotage").El("SPARK").Sfx("zap"),
            A("deathray", "Death Ray", "attack", "ranged", "one", 2.6f, 4, "Exactly what it says.").Pen(0.5f).El("VOID").Sfx("laser"),
            A("probe", "Probe", "attack", "melee", "one", 1.2f, 1, "Nobody enjoys this.").St("fear", 0.5f, 2, 0.2f).El("VOID").Sfx("psi"),
            A("swarm", "Swarm", "attack", "melee", "one", 0.45f, 1, "Many small bites.").Hits(4),
            A("chant", "Ominous Chanting", "buff", "ranged", "allies", 0, 3, "Cultists gain attack.").St("rage", 1f, 3, 0.25f).Sfx("drone"),
            A("handbag", "Handbag", "attack", "melee", "one", 1.5f, 1, "It has a brick in it.").St("shock", 0.3f, 1),
            A("subscribe", "Subscription Offer", "debuff", "ranged", "one", 0.3f, 2, "Ties the target up in terms and conditions.").El("ADMIN").St("tangle", 0.9f, 2, 0.3f).Sfx("stamp"),
            A("mutagenspray", "Mutagen Spray", "attack", "ranged", "row", 0.7f, 2, "Poisons a row.").St("poison", 0.8f, 3, 0.06f).El("FLESH").Sfx("puff"),
            A("tractor", "Tractor Beam", "debuff", "ranged", "one", 0.4f, 3, "Lifts a target out of the fight.").St("pin", 0.9f, 2).El("VOID").Sfx("psi"),
            A("recompile", "Recompile", "heal", "ranged", "allies", 0.7f, 3, "Repairs every machine.").Sp("machineheal").Sfx("beep"),
        };

        // attacker element -> elements it is strong against
        static readonly Dictionary<string, string[]> strong = new Dictionary<string, string[]>
        {
            { "RAD", new[] { "FLESH", "MIND" } },
            { "MOIST", new[] { "RAD", "STEEL" } },
            { "SPARK", new[] { "MOIST", "STEEL" } },
            { "FLESH", new[] { "ADMIN", "MOIST" } },
            { "STEEL", new[] { "FLESH", "RAD" } },
            { "MIND", new[] { "FLESH", "VOID" } },
            { "VOID", new[] { "SPARK", "STEEL" } },
            { "ADMIN", new[] { "MIND", "VOID", "SPARK" } },
        };

        public static readonly Dictionary<string, string> ElementNames = new Dictionary<string, string>
        {
            { "RAD", "Radioactive" }, { "MOIST", "Moist" }, { "SPARK", "Electrical" }, { "MIND", "Psychic" },
            { "FLESH", "Biological" }, { "STEEL", "Mechanical" }, { "VOID", "Void" }, { "ADMIN", "Bureaucratic" },
        };

        public static readonly Dictionary<string, string> ElementColours = new Dictionary<string, string>
        {
            { "RAD", "#b6ff3b" }, { "MOIST", "#4fc3f7" }, { "SPARK", "#ffe14d" }, { "MIND", "#ff6ec7" },
            { "FLESH", "#ff8a65" }, { "STEEL", "#b0bec5" }, { "VOID", "#b388ff" }, { "ADMIN", "#d7ccc8" },
        };

        /// <summary>1 = neutral, &gt;1 strong, &lt;1 weak.</summary>
        public static float Matchup(string attacker, string defender)
        {
            if (string.IsNullOrEmpty(attacker) || string.IsNullOrEmpty(defender)) return 1f;
            string[] s;
            if (strong.TryGetValue(attacker, out s)) for (int i = 0; i < s.Length; i++) if (s[i] == defender) return Balance.Cur.elementStrong;
            if (strong.TryGetValue(defender, out s)) for (int i = 0; i < s.Length; i++) if (s[i] == attacker) return Balance.Cur.elementWeak;
            return 1f;
        }

        public static string[] StrongAgainst(string element)
        {
            string[] s;
            return element != null && strong.TryGetValue(element, out s) ? s : new string[0];
        }

        static Dictionary<string, AbilityDef> byId;
        static Dictionary<string, StatusDef> statusById;

        public static AbilityDef Get(string id)
        {
            if (byId == null) { var d = new Dictionary<string, AbilityDef>(); foreach (var a in All) d[a.id] = a; byId = d; }
            AbilityDef def;
            return !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out def) ? def : null;
        }

        public static StatusDef Status(string id)
        {
            if (statusById == null) { var d = new Dictionary<string, StatusDef>(); foreach (var a in Statuses) d[a.id] = a; statusById = d; }
            StatusDef def;
            return id != null && statusById.TryGetValue(id, out def) ? def : null;
        }
    }
}
