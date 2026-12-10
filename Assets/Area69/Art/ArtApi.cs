using System;
using System.Collections.Generic;

namespace Area69.Art
{
    // =====================================================================================
    //  Art entry points. These signatures are the contract with the UI layer: keep them
    //  exactly (bodies may move into other files as partial classes). Every function draws
    //  inside the box (0,0)-(w,h), keeps its feet on the bottom edge where that makes
    //  sense, is a pure function of its arguments, and must never throw on unknown ids
    //  (draw a sensible fallback instead). 't' is seconds for idle animation; t = 0 must
    //  give a good still image.
    // =====================================================================================

    public static partial class CreatureArt
    {
        /// <summary>An alien, fully driven by its genome (expressed gene per slot, hues, size, pattern, lookSeed)
        /// and species silhouette. mood: idle | happy | angry | sleepy | hurt | loose.</summary>
        public static void Draw(Painter p, float w, float h, Genome genome, string speciesId, float t, string mood = "idle") { DrawImpl(p, w, h, genome, speciesId, t, mood); }
        /// <summary>Unknown-specimen silhouette (codex entries not yet discovered, mutation reveal build-up).</summary>
        public static void DrawSilhouette(Painter p, float w, float h, string speciesId) { SilhouetteImpl(p, w, h, speciesId); }
        /// <summary>An egg / incubation pod tinted for the genome it will hatch.</summary>
        public static void DrawEgg(Painter p, float w, float h, int hue, int hue2, float t) { EggImpl(p, w, h, hue, hue2, t); }
    }

    public static partial class EnemyArt
    {
        /// <summary>A hostile from WorldData (EnemyDef.sig / kind / hue / size / boss / flying decide the look).</summary>
        public static void Draw(Painter p, float w, float h, EnemyDef def, float t) { DrawImpl(p, w, h, def, t); }
    }

    public static partial class HumanArt
    {
        /// <summary>A staff member. classId "" = unassigned recruit in a boiler suit. bust = head and shoulders only
        /// (portraits, dialogue). mood: idle | happy | angry | scared | hurt | sleepy.</summary>
        public static void Draw(Painter p, float w, float h, HumanLook look, string classId, float t, bool bust = false, string mood = "idle") { DrawImpl(p, w, h, look, classId, t, bust, mood); }
    }

    public static partial class RobotArt
    {
        public static void Draw(Painter p, float w, float h, string modelId, uint seed, float t, bool glitching = false) { DrawImpl(p, w, h, modelId, seed, t, glitching); }
        /// <summary>DAVE's face: a monitor with an expressive eye. mood: calm | smug | alarm | sad | glitch | proud.</summary>
        public static void DrawDave(Painter p, float w, float h, string mood, float t) { DaveImpl(p, w, h, mood, t); }
    }

    public static partial class RoomArt
    {
        /// <summary>Interior of a built room for the cross-section view (back wall, floor, props that identify the
        /// room at a glance and get richer with level 1..5). state: ok | building | upgrading | damaged | off.</summary>
        public static void DrawRoom(Painter p, float w, float h, string roomDefId, int level, ThemeDef theme, float t, string state = "ok") { RoomImpl(p, w, h, roomDefId, level, theme, t, state); }
        /// <summary>One grid cell of solid rock (seeded so neighbouring cells differ). feature: "" or a cell feature
        /// id from Game.CellFeature (ore, fossil, cache, pipe ...).</summary>
        public static void DrawRock(Painter p, float w, float h, uint seed, string feature, ThemeDef theme) { RockImpl(p, w, h, seed, feature, theme, -1); }
        /// <summary>Rock at a depth in rows below the surface (0 = the first row). The ground changes on the way down in
        /// the strata Game.StratumName names, and its colour runs on from one row to the next without a seam.</summary>
        public static void DrawRock(Painter p, float w, float h, uint seed, string feature, ThemeDef theme, int depth) { RockImpl(p, w, h, seed, feature, theme, depth); }
        /// <summary>An excavated but empty cell.</summary>
        public static void DrawCavity(Painter p, float w, float h, uint seed, ThemeDef theme) { CavityImpl(p, w, h, seed, theme, -1); }
        /// <summary>An excavated but empty cell at a depth in rows (its walls are the stratum it was dug from).</summary>
        public static void DrawCavity(Painter p, float w, float h, uint seed, ThemeDef theme, int depth) { CavityImpl(p, w, h, seed, theme, depth); }
        /// <summary>The wasteland surface strip above the facility: sky (dayPhase 0..1, 0 = midnight), ruins, the
        /// disguised entrance. siege = an Extinction Event is overdue.</summary>
        public static void DrawSurface(Painter p, float w, float h, float dayPhase, float t, bool siege) { SurfaceImpl(p, w, h, dayPhase, t, siege); }
        /// <summary>The surface with the bunker entrance at a chosen fraction of the width (key art, title screen).</summary>
        public static void DrawSurface(Painter p, float w, float h, float dayPhase, float t, bool siege, float entranceFrac) { SurfaceImpl(p, w, h, dayPhase, t, siege, entranceFrac); }
        /// <summary>Lift shaft segment.</summary>
        public static void DrawLift(Painter p, float w, float h, ThemeDef theme) { LiftImpl(p, w, h, theme, -1); }
        /// <summary>Lift shaft segment at a depth in rows: landing doors with the level on a counter above them; the car
        /// waits at the top landing (depth 0).</summary>
        public static void DrawLift(Painter p, float w, float h, ThemeDef theme, int depth) { LiftImpl(p, w, h, theme, depth); }
    }

    public static partial class IconArt
    {
        /// <summary>Monochrome-plus-accent icon. Ids cover at least: every resource id, every room category, every
        /// element (RAD MOIST SPARK MIND FLESH STEEL VOID ADMIN), every item slot, every catalyst kind, every faction,
        /// every status effect, and the UI set: build dig people aliens robots lab research craft map battle shop
        /// settings codex calendar trophy dave lock check cross plus minus info warn clock heart star skull share
        /// back close menu play pause speed gift ad sound music haptic save trash edit swap up down left right
        /// home incident report trade weekly daily shield sword boot brain dna egg.</summary>
        public static void Draw(Painter p, float w, float h, string iconId, Col colour) { DrawImpl(p, w, h, iconId, colour); }
        public static bool Has(string iconId) { return HasImpl(iconId); }
    }

    public static partial class ItemArt
    {
        /// <summary>Equipment / supply / catalyst picture by definition id (falls back on slot or kind).</summary>
        public static void Draw(Painter p, float w, float h, string defId, int rarity) { DrawImpl(p, w, h, defId, rarity); }
    }

    public static partial class MapArt
    {
        /// <summary>The wasteland map backdrop for the expedition screen (stylised, parchment-on-CRT).</summary>
        public static void DrawMap(Painter p, float w, float h, float t) { MapImpl(p, w, h, t); }
        /// <summary>Map marker / vignette for a location (LocDef id).</summary>
        public static void DrawLocation(Painter p, float w, float h, string locId, bool unlocked) { LocationImpl(p, w, h, locId, unlocked); }
        /// <summary>Battle backdrop. kind: facility | wasteland | lab | boss.</summary>
        public static void DrawBattleBackdrop(Painter p, float w, float h, string kind, float t) { BackdropImpl(p, w, h, kind, t); }
    }

    public static partial class BrandArt
    {
        /// <summary>The AREA 69 logo lock-up (drawn letterforms, no font needed) with the hazard stripe.</summary>
        public static void DrawLogo(Painter p, float w, float h, float t) { LogoImpl(p, w, h, t); }
        /// <summary>Square app icon (also exported to PNG for the Android launcher icon).</summary>
        public static void DrawAppIcon(Painter p, float w, float h) { AppIconImpl(p, w, h); }
        /// <summary>Android adaptive icon layers (108 x 108 units, the middle 72 visible): background = false draws the
        /// foreground (the mark on transparency), true the backdrop it sits on.</summary>
        public static void DrawAppIconLayer(Painter p, float w, float h, bool background) { DrawIconLayer(p, w, h, background ? "background" : "foreground"); }
        /// <summary>The boot card (night sky, radar, hazard floor; with logo = true also the sign and DAVE's boot meter).
        /// t = seconds since boot: it powers up over <see cref="SplashSettled"/> seconds and then holds still.</summary>
        public static void DrawSplash(Painter p, float w, float h, float t, bool logo) { SplashImpl(p, w, h, t, logo); }
        /// <summary>Faction emblem by FactionDef id.</summary>
        public static void DrawFaction(Painter p, float w, float h, string factionId) { FactionImpl(p, w, h, factionId); }
        /// <summary>"CLASSIFIED" / "APPROVED" / "DENIED" / custom rubber stamp frame (the word itself is a UI label).</summary>
        public static void DrawStamp(Painter p, float w, float h, Col ink) { StampImpl(p, w, h, ink); }
        /// <summary>Decorative frame + backdrop for share cards. style: MonetState.equippedCard id ("default" ...).</summary>
        public static void DrawCardFrame(Painter p, float w, float h, string style) { CardFrameImpl(p, w, h, style); }
    }
}
