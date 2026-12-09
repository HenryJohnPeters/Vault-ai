using System.Collections.Generic;

namespace Area69
{
    // =====================================================================================
    //  Data-driven incident ("event") format. Content lives in Data/Content/*.cs and is
    //  executed by Systems/EventSystem.cs. See docs/CONTENT.md for the authoring guide.
    //
    //  Text placeholders (resolved from the bound cast):
    //    {h1} {a1} {r1}        name of the unit bound to that role
    //    {room}                name of the bound room (role "room"; other room roles work too)
    //    {h1.job}              old-world profession          {h1.he} {h1.him} {h1.his} {h1.He} {h1.His}  pronouns
    //    {a1.species}          species name                  {r1.model} robot model name
    //    {facility} {day} {dave}
    // =====================================================================================

    /// <summary>A unit or room the event needs. The event is only eligible when every role can be bound.</summary>
    public sealed class CastReq
    {
        public string role;             // placeholder name, e.g. "h1"
        public string kind;             // human | alien | robot | room
        public string trait = "";       // human must have this trait
        public string notTrait = "";    // human must NOT have this trait
        public string cls = "";         // human specialisation id
        public string species = "";     // alien species id
        public string gene = "";        // alien must express this gene
        public string persona = "";     // alien personality id
        public string model = "";       // robot model id
        public string room = "";        // room def id (kind == room), or the room the unit must work in
        public string tag = "";         // room tag (kind == room)
        public bool named;              // human must be literally called "Keith" when trait == "" and named == true
    }

    /// <summary>One consequence. Build with the static helpers on <see cref="Fx"/>.</summary>
    public sealed class Fx
    {
        public string op;
        public string a = "", b = "";
        public float n, n2;

        static Fx Mk(string op, string a, string b, float n, float n2 = 0) { return new Fx { op = op, a = a ?? "", b = b ?? "", n = n, n2 = n2 }; }

        /// <summary>Add (or with a negative amount, remove) a resource. Never goes below zero or above the cap.</summary>
        public static Fx Res(string res, float amount) { return Mk("res", res, "", amount); }
        /// <summary>Change a resource by a fraction of the CURRENT stockpile (−0.2 = lose 20%).</summary>
        public static Fx ResPct(string res, float fraction) { return Mk("respct", res, "", fraction); }
        /// <summary>Add stock items (catalysts, nets, kits…).</summary>
        public static Fx Stock(string id, int n = 1) { return Mk("stock", id, "", n); }
        /// <summary>Shift every human's morale.</summary>
        public static Fx Morale(float n) { return Mk("morale", "", "", n); }
        /// <summary>Shift one human's morale or one alien's mood.</summary>
        public static Fx Mood(string role, float n) { return Mk("mood", role, "", n); }
        /// <summary>Grant experience (scaled up a little with the unit's level).</summary>
        public static Fx Xp(string role, float n) { return Mk("xp", role, "", n); }
        /// <summary>Injure a unit: unavailable for this many minutes. Units never die from events.</summary>
        public static Fx Hurt(string role, float minutes) { return Mk("hurt", role, "", minutes); }
        public static Fx Heal(string role) { return Mk("heal", role, "", 0); }
        /// <summary>Change the relationship between two humans (−100..100 scale; ±15 is noticeable).</summary>
        public static Fx Rel(string roleA, string roleB, float n) { return Mk("rel", roleA, roleB, n); }
        public static Fx Trait(string role, string traitId) { return Mk("trait", role, traitId, 0); }
        public static Fx Untrait(string role, string traitId) { return Mk("untrait", role, traitId, 0); }
        /// <summary>Permanently change a human attribute (Attr enum index 0..7).</summary>
        public static Fx AttrUp(string role, Attr attr, int n = 1) { return Mk("attr", role, "", (int)attr, n); }
        /// <summary>Take a room out of action for some minutes.</summary>
        public static Fx RoomOff(string role, float minutes) { return Mk("roomoff", role, "", minutes); }
        /// <summary>Damage a room so it needs repairing (0..100).</summary>
        public static Fx RoomDamage(string role, float pct) { return Mk("roomdmg", role, "", pct); }
        /// <summary>Faction reputation: "ai" | "aliens" | "humans".</summary>
        public static Fx Rep(string faction, float n) { return Mk("rep", faction, "", n); }
        /// <summary>Change an alien's genetic instability.</summary>
        public static Fx Instab(string role, float n) { return Mk("instab", role, "", n); }
        /// <summary>The alien spontaneously gains a random new gene.</summary>
        public static Fx Gene(string role) { return Mk("gene", role, "", 0); }
        /// <summary>Change an alien's personality ("" = random).</summary>
        public static Fx Persona(string role, string personaId = "") { return Mk("persona", role, personaId, 0); }
        /// <summary>A new survivor joins if there is a free bed.</summary>
        public static Fx Recruit() { return Mk("recruit", "", "", 0); }
        /// <summary>A new specimen arrives if there is containment space ("" = random common species).</summary>
        public static Fx Specimen(string speciesId = "") { return Mk("specimen", speciesId, "", 0); }
        /// <summary>A random piece of equipment of roughly this rarity (0..4).</summary>
        public static Fx Item(int rarity = 0) { return Mk("item", "", "", rarity); }
        /// <summary>Raise a robot's malfunction meter.</summary>
        public static Fx Glitch(string role, float n) { return Mk("glitch", role, "", n); }
        /// <summary>Bump a statistics counter.</summary>
        public static Fx Stat(string key, float n = 1) { return Mk("stat", key, "", n); }
        /// <summary>Schedule a follow-up event with the same cast after a delay.</summary>
        public static Fx Chain(string eventId, float delayMinutes) { return Mk("chain", eventId, "", delayMinutes); }
        /// <summary>The alien escapes containment (recapture becomes available; it is never lost).</summary>
        public static Fx Breach(string role) { return Mk("breach", role, "", 0); }
        /// <summary>Add a line to a unit's personal history.</summary>
        public static Fx Memory(string role, string text) { return Mk("memory", role, text, 0); }
        /// <summary>Knock minutes off the active research project.</summary>
        public static Fx Research(float minutes) { return Mk("research", "", "", minutes); }
        /// <summary>Duplicate a human (if there is a free bed). The clone is slightly worse at everything.</summary>
        public static Fx Clone(string role) { return Mk("clone", role, "", 0); }
        /// <summary>Two humans become partners (both must be unattached adults).</summary>
        public static Fx Romance(string roleA, string roleB) { return Mk("romance", roleA, roleB, 0); }
    }

    public sealed class EvChoice
    {
        public string label;
        public string text = "";            // result text when there is no check
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        public string checkRole = "";       // human role whose attribute is tested ("" = no check, "best" = best in facility)
        public Attr checkAttr;
        public int dc;                      // attribute + d10 must reach this
        public string okText = "", failText = "";
        public List<Fx> fx = new List<Fx>();     // always applied
        public List<Fx> ok = new List<Fx>();     // applied on a passed check
        public List<Fx> fail = new List<Fx>();   // applied on a failed check
        public string needs = "";           // optional requirement for the choice to be offered, same syntax as EventDef.needs
    }

    public sealed class EventDef
    {
        public string id, title, text;
        public string tone = "story";       // story | good | bad | weird  (drives icon/sound)
        public float weight = 10;
        public int minDay = 1, maxDay = 99999;
        public int cooldownHours = 72;      // real hours before the same event may recur
        public bool once;
        public bool offline = true;         // may be generated while the player is away
        public bool online = true;          // may pop up during play
        public bool chainOnly;              // only ever triggered via Fx.Chain
        /// <summary>
        /// Comma separated requirements: "room:genelab", "feat:robots", "res:food&lt;50", "res:vouchers&gt;200",
        /// "morale&lt;40", "pop&gt;5", "aliens&gt;2", "robots&gt;0", "weekly:radstorm".
        /// </summary>
        public string needs = "";
        public List<CastReq> cast = new List<CastReq>();
        public List<EvChoice> choices = new List<EvChoice>();
        public List<Fx> auto = new List<Fx>();   // applied when the event fires (before any choice)

        public EventDef() { }
        public EventDef(string id, string title, string text) { this.id = id; this.title = title; this.text = text; }
    }

    /// <summary>Short story beats used inside expedition reports.</summary>
    public sealed class ExpStoryDef
    {
        public string text;
        public string where = "any";        // biome id (LocDef.biome), faction id, or "any"
        public string needs = "";           // letters of unit kinds that must be in the squad: h (human), a (alien), r (robot)
        public string effect = "none";      // none | loot+ | loot- | xp | hurt | time+ | data | dna | morale
        public ExpStoryDef(string text, string where = "any", string needs = "", string effect = "none") { this.text = text; this.where = where; this.needs = needs; this.effect = effect; }
    }

    /// <summary>Factory helpers so content files stay readable.</summary>
    public static class Ev
    {
        public static CastReq H(string role, string trait = "", string cls = "", string room = "", string notTrait = "") { return new CastReq { role = role, kind = "human", trait = trait, cls = cls, room = room, notTrait = notTrait }; }
        /// <summary>The human literally named Keith (the facility's recurring liability).</summary>
        public static CastReq Keith(string role = "keith") { return new CastReq { role = role, kind = "human", named = true }; }
        public static CastReq A(string role, string species = "", string gene = "", string persona = "") { return new CastReq { role = role, kind = "alien", species = species, gene = gene, persona = persona }; }
        public static CastReq R(string role, string model = "") { return new CastReq { role = role, kind = "robot", model = model }; }
        public static CastReq Room(string role, string room = "", string tag = "") { return new CastReq { role = role, kind = "room", room = room, tag = tag }; }

        /// <summary>A plain choice: label, result text, then its effects.</summary>
        public static EvChoice Ch(string label, string text, params Fx[] fx)
        {
            var c = new EvChoice { label = label, text = text };
            c.fx.AddRange(fx);
            return c;
        }

        /// <summary>A choice that costs resources: label, result text, cost pairs ("vouchers", 50, …) via Cost().</summary>
        public static EvChoice Cost(this EvChoice c, string res, double amount) { c.cost[res] = amount; return c; }

        public static EvChoice Needs(this EvChoice c, string needs) { c.needs = needs; return c; }

        /// <summary>A skill check: role's attribute + d10 against dc. role "best" uses the best human in the facility.</summary>
        public static EvChoice Check(string label, string role, Attr attr, int dc, string okText, Fx[] ok, string failText, Fx[] fail)
        {
            var c = new EvChoice { label = label, checkRole = role, checkAttr = attr, dc = dc, okText = okText, failText = failText };
            if (ok != null) c.ok.AddRange(ok);
            if (fail != null) c.fail.AddRange(fail);
            return c;
        }

        public static Fx[] Do(params Fx[] fx) { return fx; }
    }
}
