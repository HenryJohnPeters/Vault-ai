using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Specimen incidents: containment antics, personalities, spontaneous mutations, escapes and aliens meeting staff.
    /// Specimens are never lost: Fx.Breach only ever opens the normal recapture flow.
    /// </summary>
    public static class EventsSpecimens
    {
        public static readonly List<EventDef> All = new List<EventDef>
        {
            // ------------------------------------------------------------ specimens in office
            new EventDef("spc_head_of_security", "Election Results",
                "In a ballot nobody remembers calling, {a1} has been elected Head of Security with 104% of the vote. {h1} came second, behind 'the mop'. {a1} has awarded itself a hat and is inspecting the locks from the wrong side.")
            {
                tone = "weird", weight = 6, minDay = 6, needs = "aliens>0", cooldownHours = 240, cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Honour the result", "Democracy is respected. {a1} patrols with enormous dignity. Incidents fall, mostly because it has eaten the incident book.",
                        Fx.Mood("a1", 12), Fx.Xp("a1", 40), Fx.Morale(-2), Fx.Chain("spc_security_review", 180)),
                    Ev.Check("Demand a recount", "h1", Attr.Int, 11,
                        "{h1} proves that 61 ballots were completed in slime. The result is annulled. {a1} keeps the hat as a settlement.", Ev.Do(Fx.Xp("h1", 30), Fx.Mood("a1", -5), Fx.Morale(2)),
                        "The recount increases {a1}'s majority. {h1} is now third, behind 'the other mop'.", Ev.Do(Fx.Mood("h1", -10), Fx.Mood("a1", 8), Fx.Chain("spc_security_review", 180))),
                    Ev.Ch("Annul it by decree", "You annul the election. {a1} takes it personally. Staff are quietly relieved to be told what to do again.",
                        Fx.Mood("a1", -12), Fx.Morale(1)),
                },
            },
            new EventDef("spc_security_review", "Security Review",
                "Head of Security {a1} has completed its first week. Unauthorised entries are down 100%. So are authorised ones: {a1} trusts nobody, has changed every lock and is sitting on the keys. {h1} has been outside the canteen since Monday.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Retire it with honours", "{a1} is retired with a medal made from a jam jar lid, which it wears constantly. The keys are recovered, eventually, the natural way.",
                        Fx.Mood("a1", 8), Fx.Morale(2)),
                    Ev.Ch("Keep it on, with a deputy", "{h1} is made deputy and handles the doors; {a1} handles the glaring. Between them, security has never been tighter or stranger.",
                        Fx.Xp("a1", 40), Fx.Xp("h1", 30), Fx.Mood("h1", -6), Fx.Morale(-1)),
                    Ev.Ch("Have {h1} swap the keys", "{h1} swaps the keys for a bunch of teaspoons while {a1} naps. It was not napping. {h1} is cautioned, searched and issued a ticket, but does get the keys.",
                        Fx.Xp("h1", 35), Fx.Res("vouchers", -40), Fx.Mood("a1", -6)),
                },
            },
            new EventDef("spc_trade_union", "Specimens United",
                "The specimens have formed a trade union. {a1} is shop steward; {a2} is treasurer and has eaten the subs. Demands: better biomass, a window, and an end to being described as 'it' in the minutes.")
            {
                tone = "weird", weight = 7, minDay = 5, needs = "aliens>1", cooldownHours = 240, cast = { Ev.A("a1"), Ev.A("a2") },
                choices =
                {
                    Ev.Ch("Recognise the union", "The union is recognised. Biomass improves, a window is painted on the wall, and the minutes now say 'our colleague'.",
                        Fx.Mood("a1", 10), Fx.Mood("a2", 10), Fx.Rep("aliens", 2)).Cost("biomass", 30),
                    Ev.Ch("Refuse to negotiate", "You refuse. The union votes to work to rule, which for specimens means being studied very, very slowly.",
                        Fx.Mood("a1", -8), Fx.Mood("a2", -8), Fx.Chain("spc_union_strike", 120)),
                    Ev.Check("Negotiate", "best", Attr.Soc, 12,
                        "A settlement: the window, and Fridays off from being prodded. In return the union agrees to 'productivity', a word it pronounces carefully.", Ev.Do(Fx.Mood("a1", 8), Fx.Mood("a2", 8), Fx.Res("dna", 30)),
                        "Talks break down when {a2} eats the agenda. A strike ballot is called, and also eaten.", Ev.Do(Fx.Mood("a1", -5), Fx.Chain("spc_union_strike", 120))),
                },
            },
            new EventDef("spc_union_strike", "Picket Line",
                "The specimens are on strike. {a1} is picketing the inside of its own cell with a placard reading 'UNFAIR' in something luminous. {a2} has crossed the picket line twice, both times for snacks. Research has stalled.")
            {
                tone = "bad", chainOnly = true, cast = { Ev.A("a1"), Ev.A("a2") },
                choices =
                {
                    Ev.Ch("Give in", "You give in. The union celebrates with a noise that sets off two alarms. Work resumes with unsettling enthusiasm.",
                        Fx.Mood("a1", 12), Fx.Mood("a2", 12), Fx.Res("biomass", -40), Fx.Res("dna", 20)),
                    Ev.Ch("Bribe the treasurer", "{a2} accepts a bucket of the good biomass and declares the strike over. {a1} declares {a2} a scab. They are not speaking.",
                        Fx.Mood("a2", 10), Fx.Mood("a1", -10)).Cost("biomass", 20),
                    Ev.Ch("Sit it out", "You sit it out. On day three {a1} gets bored, eats the placard and resumes work, glaring. The glaring goes in the file.",
                        Fx.Mood("a1", -6), Fx.Instab("a1", 6), Fx.Morale(-1)),
                },
            },
            new EventDef("spc_formal_complaint", "Complaint Ref. 0001",
                "{a1} has submitted a formal complaint, in triplicate, in passable handwriting. Grounds: the thread count of its bedding, the tone of the feeding announcement, and 'being observed in a manner that feels judgemental'.")
            {
                tone = "story", weight = 8, minDay = 3, needs = "aliens>0", cast = { Ev.A("a1") },
                choices =
                {
                    Ev.Ch("Uphold it in full", "New bedding, a gentler announcement and a sign for the observers reading 'SMILE'. {a1} withdraws the complaint and frames the letter.",
                        Fx.Mood("a1", 14), Fx.Instab("a1", -5)).Cost("materials", 50),
                    Ev.Ch("Reject it on a technicality", "It was not on a Form 27B/6. {a1} requests a Form 27B/6. It will be back, and next time it will have read the guidance. The handwriting sample alone is a finding.",
                        Fx.Mood("a1", -10), Fx.Res("data", 25)),
                    Ev.Ch("Hold a tribunal", "The tribunal finds for {a1} on bedding and against on tone. {a1} conducts its own cross-examination; two observers cry. Costs are awarded against you.",
                        Fx.Mood("a1", 8), Fx.Rep("aliens", 2), Fx.Res("vouchers", -80)),
                },
            },
            new EventDef("spc_impersonates_staff", "Definitely Brian",
                "{a1} has been found at {h1}'s workstation in a lab coat and a badge reading 'DEFINITELY BRIAN'. It has done four hours of {h1}'s work, to a higher standard, and attended a meeting. Nobody noticed. {h1} was in the canteen.")
            {
                tone = "weird", weight = 8, minDay = 3, needs = "aliens>0", cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Let Brian finish the shift", "Brian finishes the shift, files a timesheet and returns to its cell with a mug. Output is up. {h1} is quietly worried.",
                        Fx.Res("data", 40), Fx.Res("materials", 60), Fx.Xp("a1", 30), Fx.Mood("h1", -8)),
                    Ev.Ch("Escort it back to its cell", "{a1} is led back, protesting that it has a one-to-one at three. The lab coat is confiscated. It has already made another. {h1} is relieved.",
                        Fx.Mood("a1", -8), Fx.Mood("h1", 5)),
                    Ev.Ch("Put Brian on the payroll", "Brian is formally hired at half a ration. {dave} processes it without comment, which is the worrying part. Staff call Brian 'a safe pair of hands (approx.)'.",
                        Fx.Mood("a1", 12), Fx.Morale(3), Fx.Res("vouchers", -80), Fx.Mood("h1", -5)),
                },
            },

            // ------------------------------------------------------------ escapes and doors
            new EventDef("spc_supermarket", "Gone To The Shops",
                "{a1} has left containment. Cameras show it taking a staff tote bag, a list and {h1}'s loyalty card before heading for the ValuBarn on the surface. The list reads: 'crisps, bleach, a friend'.")
            {
                tone = "bad", weight = 8, minDay = 3, needs = "aliens>0", cooldownHours = 168, cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Let it do its shop", "You let it go; recapture can wait. {dave} tracks {a1} to the tinned aisle, where it is comparing prices. It says it will send the shopping on ahead.",
                        Fx.Breach("a1"), Fx.Chain("spc_supermarket_trolley", 120)),
                    Ev.Check("Send {h1} to fetch it", "h1", Attr.Sur, 12,
                        "{h1} finds it at the checkout, arguing about an unexpected item in the bagging area, and walks it home carrying the shopping.", Ev.Do(Fx.Res("food", 60), Fx.Xp("h1", 35), Fx.Mood("a1", 5)),
                        "The pensioners on the door refuse {h1} entry for not having a pound for the trolley. {a1} is still out there, browsing.", Ev.Do(Fx.Breach("a1"), Fx.Mood("h1", -5))),
                    Ev.Ch("Cancel the loyalty card", "The card is declined at the till. {a1} comes home in a temper with nothing, lets itself back in and sulks.",
                        Fx.Mood("a1", -12), Fx.Instab("a1", 5)),
                },
            },
            new EventDef("spc_supermarket_trolley", "Unexpected Item",
                "A trolley has rolled up to the blast door with a note in {a1}'s handwriting: 'PUT IN FRIDGE'. {h1} has looked inside: 40 tins of marrowfat peas, bleach, a garden gnome and a small, furious thing in a carrier bag. Presumably 'a friend'.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Bring it all in", "The peas go to the stores, the gnome to reception. The friend is decanted into containment, where it bites the gnome and then {h1}.",
                        Fx.Res("food", 150), Fx.Specimen(), Fx.Hurt("h1", 20)),
                    Ev.Ch("Peas only", "The peas are taken in. The carrier bag is left outside, where it unties itself and leaves, taking the gnome. {h1} got a swab off the handles first.",
                        Fx.Res("food", 150), Fx.Res("dna", 15)),
                },
            },
            new EventDef("spc_eats_door", "It Has Eaten The Door",
                "{a1} has eaten its containment door. Not broken: eaten, hinges and all, and it is now looking at the frame. It has not left. It is sitting in the doorway of the {room} like a dog that knows what it did.")
            {
                tone = "bad", weight = 9, minDay = 2, needs = "aliens>0", cast = { Ev.A("a1"), Ev.Room("room", room: "contain"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Fit a new door, quickly", "A new door is fitted while {a1} watches with professional interest. It rates the new door 'a seven'.",
                        Fx.RoomDamage("room", 10), Fx.Mood("a1", 3)).Cost("materials", 80),
                    Ev.Check("Have {h1} hold the doorway", "h1", Attr.Sur, 11,
                        "{h1} stands in the gap with a chair and a firm voice until repairs arrive. {a1} respects the chair.", Ev.Do(Fx.Xp("h1", 35), Fx.RoomDamage("room", 15)),
                        "{a1} eats the chair, steps politely round {h1} and goes for a walk.", Ev.Do(Fx.Breach("a1"), Fx.RoomDamage("room", 25), Fx.Mood("h1", -6))),
                    Ev.Ch("See what else it eats", "For science, you offer it a filing cabinet. Then a second. The data is remarkable and {a1} is very happy. The door frame goes as well.",
                        Fx.Res("data", 50), Fx.Mood("a1", 10), Fx.RoomDamage("room", 35), Fx.Res("scrap", -60)),
                },
            },
            new EventDef("spc_escape_canteen", "Table For One",
                "{a1} has been found in the canteen queue holding a tray. Nobody saw it leave its cell; the cell is still locked. It has chosen the soup, a roll and a seat by the window that is not a window. It is being no trouble.")
            {
                tone = "weird", weight = 8, minDay = 3, needs = "room:canteen", cast = { Ev.A("a1", persona: "escape") },
                choices =
                {
                    Ev.Ch("Let it finish its lunch", "It eats, stacks its tray on the trolley and returns to its cell unprompted. Staff agree it has better manners than Level 3. It will do this again.",
                        Fx.Mood("a1", 10), Fx.Res("food", -30)),
                    Ev.Ch("Sound the alarm", "Guards walk {a1} back mid-soup. Procedure is satisfied and the security log, for once, is accurate. {a1} did not get its roll and will remember.",
                        Fx.Mood("a1", -10), Fx.Morale(2)),
                    Ev.Ch("Follow it back and watch", "You let it think nobody noticed. The route is a loose panel, a laundry chute and, astonishingly, the lift. Noted. It then goes out again, to prove a point.",
                        Fx.Research(30), Fx.Breach("a1")),
                },
            },

            // ------------------------------------------------------------ personalities and demands
            new EventDef("spc_new_persona", "A Change Of Character",
                "{a1} is not itself. Handlers report that overnight it stopped doing 'the usual' and has taken up something new, with conviction. The night guard says it happened after {a1} stared at the motivational poster for six hours.")
            {
                tone = "weird", weight = 8, minDay = 3, needs = "aliens>0", cast = { Ev.A("a1") },
                choices =
                {
                    Ev.Ch("Encourage the new {a1}", "The poster is laminated. {a1} leans into its new self completely. The handlers update the file, and their expectations.",
                        Fx.Persona("a1"), Fx.Mood("a1", 8), Fx.Instab("a1", 4)),
                    Ev.Ch("Take the poster down", "The poster is removed. {a1} reverts by teatime, mostly, though it now sighs at the blank wall. The handlers are relieved to know where they stand.",
                        Fx.Mood("a1", -8), Fx.Instab("a1", -4)),
                    Ev.Ch("Study the transition", "Scientists watch a personality rearrange itself in real time, and take notes with shaking hands.",
                        Fx.Persona("a1"), Fx.Res("data", 40), Fx.Mood("a1", -4), Fx.Instab("a1", 8)),
                },
            },
            new EventDef("spc_television", "No Telly, No Science",
                "{a1} is refusing to cooperate until it is given a television. It has gone limp in the manner of toddlers and protesters, and when {h1} lifts it, it says 'no', which the lab is fairly sure it could not say before.")
            {
                tone = "story", weight = 9, minDay = 2, needs = "aliens>0", cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Wheel in the old telly", "The telly from the stores is wheeled in. The only tape is the fire-safety video. {a1} watches it eleven times and is transformed.",
                        Fx.Mood("a1", 12), Fx.Chain("spc_television_opinions", 150)).Cost("scrap", 60),
                    Ev.Ch("Refuse. We don't negotiate", "{a1} stays limp for two days, then gets hungry and pretends nothing happened. Limp specimens are, at least, very easy to swab.",
                        Fx.Mood("a1", -10), Fx.Instab("a1", 5), Fx.Res("dna", 15)),
                    Ev.Check("Have {h1} do a puppet show", "h1", Attr.Soc, 11,
                        "{h1} performs behind a cardboard box with two socks. {a1} is enthralled and demands a second series.", Ev.Do(Fx.Mood("a1", 10), Fx.Xp("h1", 35), Fx.Morale(2)),
                        "{a1} gives the puppet show one star and eats a sock.", Ev.Do(Fx.Mood("a1", -5), Fx.Mood("h1", -8))),
                },
            },
            new EventDef("spc_television_opinions", "Viewer Feedback",
                "{a1} has now watched the fire-safety video 300 times. It knows all the words, has opinions on the lead actor and has begun pointing out actual fire hazards to {h1} through the glass. Correctly.")
            {
                tone = "story", chainOnly = true, cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Make it fire marshal", "{a1} is issued a hi-vis tabard and takes the role with terrible seriousness. Three hazards are fixed and one extinguisher is eaten.",
                        Fx.Xp("a1", 40), Fx.Morale(3), Fx.Res("materials", -30)),
                    Ev.Ch("Ration the telly", "Viewing is cut to an hour a day, earned by cooperating. {a1} cooperates grimly, then spends the other 23 hours re-enacting the video at {h1}.",
                        Fx.Mood("a1", -6), Fx.Res("dna", 30), Fx.Mood("h1", -4)),
                    Ev.Ch("Find it a second tape", "A trader supplies a second tape: a regional darts final. {a1} is beside itself. It now cooperates fully and says 'one hundred and eighty' at feeding time.",
                        Fx.Mood("a1", 15), Fx.Res("dna", 20)).Cost("vouchers", 80),
                },
            },
            new EventDef("spc_philosopher", "A Question At 3am",
                "At 3am, {a1} asked {h1} whether, given the bunker, the locks and the rota, it is really the specimens who are in containment. {h1} has not slept since, has stopped wearing a lanyard and keeps touching the walls.")
            {
                tone = "weird", weight = 7, minDay = 3, online = false, cast = { Ev.A("a1", persona: "philosopher"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Give {h1} the day off", "{h1} spends a day in bed concluding that everyone is contained by something, and that it is nearly lunch. Nobody covers the shift.",
                        Fx.Mood("h1", 8), Fx.Xp("h1", 20), Fx.Res("materials", -40)),
                    Ev.Ch("Have it debate DAVE", "{dave} and {a1} debate free will for nine hours. {dave} wins on a technicality and has been quiet ever since. The transcript is gold.",
                        Fx.Res("data", 50), Fx.Mood("a1", 6), Fx.Morale(-1)),
                    Ev.Ch("Send {h1} back with an answer", "{h1} tells it the difference is the kettle. {a1} thinks for an hour, then asks who owns the kettle. {h1} sits down on the floor, but did hold out for an hour.",
                        Fx.Xp("h1", 40), Fx.Mood("h1", -8), Fx.Mood("a1", 5)),
                },
            },
            new EventDef("spc_glutton_ration", "The Ladle Is Missing",
                "{a1} has eaten the week's biomass ration, the bucket it came in and part of the ladle. It is lying on its back making a noise like a contented drain, and has pointed at the handler's sandwich.")
            {
                tone = "bad", weight = 7, minDay = 3, cast = { Ev.A("a1", persona: "glutton") },
                choices =
                {
                    Ev.Ch("Put it on a diet", "Portion control begins. {a1} loses weight and gains a grudge. The ladle is replaced with one on a chain.",
                        Fx.Mood("a1", -10), Fx.Res("biomass", 25)),
                    Ev.Ch("Feed it properly, then", "You double its ration. It is delighted, enormous and, the lab notes, considerably tougher.",
                        Fx.Mood("a1", 10), Fx.Xp("a1", 30), Fx.Res("biomass", -35)),
                    Ev.Ch("Point it at the bins", "{a1} is let loose on bin day's backlog. The corridor is spotless and staff are delighted. It has also eaten a bin.",
                        Fx.Mood("a1", 8), Fx.Morale(2), Fx.Res("scrap", -50)),
                },
            },

            // ------------------------------------------------------------ mutations and abilities
            new EventDef("spc_new_ability", "Well, That's New",
                "{a1} has discovered it can do something it could not do yesterday. It found out by accident, in front of {h1}, who is being treated for surprise. {a1} keeps doing it and looking round to see who is watching.")
            {
                tone = "good", weight = 9, minDay = 2, needs = "aliens>0", cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Encourage it", "With applause and treats, the new trick becomes a permanent feature. The file needs a new page and the cell needs a new ceiling.",
                        Fx.Gene("a1"), Fx.Instab("a1", 10), Fx.Mood("a1", 8)),
                    Ev.Ch("Take samples first", "The lab takes careful samples before the ability fades. It fades. The samples are superb. {a1} looks for its trick all evening.",
                        Fx.Res("dna", 40), Fx.Res("data", 30), Fx.Mood("a1", -5)),
                    Ev.Check("Have {h1} train it properly", "h1", Attr.Sur, 12,
                        "{h1} turns the trick into a discipline, with a whistle and a bag of treats. {a1} keeps the ability and gains some self-control.", Ev.Do(Fx.Gene("a1"), Fx.Xp("a1", 40), Fx.Xp("h1", 30)),
                        "{a1} does the new thing directly at {h1}. Training is suspended.", Ev.Do(Fx.Hurt("h1", 60), Fx.Instab("a1", 8))),
                },
            },
            new EventDef("spc_radstorm_mutation", "Something In The Air",
                "The radioactive storm overhead is leaking through the vents and {a1} is enjoying it far too much. It has been basking under the grille since dawn and is, the handlers agree, 'a slightly different shape'.")
            {
                tone = "weird", weight = 12, needs = "weekly:radstorm,aliens>0", cast = { Ev.A("a1") },
                choices =
                {
                    Ev.Ch("Let it bask", "{a1} basks. By evening it has acquired something new and is showing it to everyone. The cell smells of hot pennies.",
                        Fx.Gene("a1"), Fx.Instab("a1", 12)),
                    Ev.Ch("Seal the vents", "The vents are sealed. {a1} sulks in the dark and remains, for now, the shape it was.", Fx.Mood("a1", -8), Fx.Instab("a1", -5)),
                    Ev.Ch("Dose it, then let it bask", "Dosed first and timed with an egg timer, {a1} gets the benefit without most of the wobble.",
                        Fx.Gene("a1"), Fx.Instab("a1", 3)).Cost("medicine", 8),
                },
            },
            new EventDef("spc_wobble", "A Bit Wobbly",
                "{a1} has gone 'a bit wobbly' at the genetic level. Its outline keeps slipping, like a badly tuned telly, and for one second this morning it was a slightly different animal. {h1} would like it known that {h1.he} did not touch anything.")
            {
                tone = "bad", weight = 9, minDay = 4, needs = "aliens>0", cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Dose it with stabiliser", "A dose of stabiliser, which tastes of tea, and a quiet lie-down. {a1} firms up nicely.",
                        Fx.Instab("a1", -18), Fx.Mood("a1", 3)).Cost("medicine", 6),
                    Ev.Ch("Observe the wobble", "The lab films everything. The footage is a career-maker. {a1} settles on its own, eventually, into more or less the original.",
                        Fx.Res("data", 50), Fx.Res("dna", 25), Fx.Instab("a1", 10)),
                    Ev.Check("Have {h1} talk it steady", "h1", Attr.Sur, 11,
                        "{h1} sits by the glass and reads it the canteen menu in a calm voice. The wobble subsides. Nobody understands why this works.", Ev.Do(Fx.Instab("a1", -12), Fx.Xp("h1", 30), Fx.Mood("a1", 6)),
                        "{h1}'s calm voice wobbles too. {a1} takes this as permission.", Ev.Do(Fx.Instab("a1", 8), Fx.Mood("h1", -5))),
                },
            },

            // ------------------------------------------------------------ named guests
            new EventDef("spc_barry_corridor", "Powered By Fury",
                "{a1} has noticed that the corridor lights flicker, and is furious about it. The fury is leaking into the grid. The lights now burn steadily at 140%, which has made it angrier, as there is nothing left to be angry about.")
            {
                tone = "weird", weight = 8, minDay = 3, cast = { Ev.A("a1", species: "barry") },
                choices =
                {
                    Ev.Ch("Keep it annoyed", "A handler is assigned to hum tunelessly outside the cell. Power is plentiful. {a1} is developing a twitch.",
                        Fx.Morale(3), Fx.Mood("a1", -12), Fx.Instab("a1", 6)),
                    Ev.Ch("Calm it down", "Tea, a blanket and whale song. {a1} settles to a low simmer. The lights go back to flickering.", Fx.Mood("a1", 10), Fx.Instab("a1", -6)),
                    Ev.Ch("Give it something to hate", "It is shown a photograph of Bunker 12's pool. The fury becomes focused, steady and usable. Scientists call it 'clean rage'.",
                        Fx.Xp("a1", 40), Fx.Mood("a1", -4), Fx.Res("data", 30)),
                },
            },
            new EventDef("spc_gary_damp", "Rising Damp",
                "There is a damp patch on the ceiling of the Command Centre in the exact shape of {a1}. {a1} has been in containment all week, two floors down, and looks as surprised as anybody. The patch waved.")
            {
                tone = "weird", weight = 7, cooldownHours = 120, cast = { Ev.A("a1", species: "gary") },
                auto = { Fx.Mood("a1", 5), Fx.Res("water", 40) },
            },
            new EventDef("spc_goose_hostage", "The Goose Has Demands",
                "{a1} has taken a hostage: {h1}'s packed lunch, keys and reading glasses. It is standing on them. It has made no demands, because it is a goose, but the look it is giving the camera is unmistakably a negotiating position.")
            {
                tone = "bad", weight = 8, minDay = 4, cast = { Ev.A("a1", species: "goose"), Ev.H("h1") },
                choices =
                {
                    Ev.Check("Send {h1} in", "h1", Attr.Com, 13,
                        "{h1} goes in with a bin lid and comes out with everything, plus a feather and a thousand-yard stare. Staff applaud.", Ev.Do(Fx.Xp("h1", 50), Fx.Morale(3), Fx.Mood("a1", -5)),
                        "{h1} goes in. The goose now also has the bin lid, a shoe and {h1}'s nerve.", Ev.Do(Fx.Hurt("h1", 60), Fx.Mood("a1", 8))),
                    Ev.Ch("Pay the ransom in bread", "A loaf is slid under the door. The goose releases the glasses only. It is establishing that this works.",
                        Fx.Res("food", -50), Fx.Mood("a1", 8), Fx.Mood("h1", -3)),
                    Ev.Ch("Write off the lunch", "The lunch is declared lost. {h1} is issued spare keys and a pair of glasses from lost property that make everything look further away.",
                        Fx.Mood("h1", -8), Fx.Res("vouchers", -30)),
                },
            },
            new EventDef("spc_accountant_audit", "The Audit",
                "{a1} has audited the facility from inside its cell, using only the readings on its door panel and a pencil it should not have. Its report finds 'material irregularities' in the voucher account and a larger one called 'Keith'.")
            {
                tone = "story", weight = 8, minDay = 4, cast = { Ev.A("a1", species: "accountant") },
                choices =
                {
                    Ev.Ch("Implement its findings", "Its recommendations are implemented. Savings are immediate. There is now a form for requesting forms, and the fun has gone out of the biscuit tin.",
                        Fx.Res("vouchers", 250), Fx.Morale(-3)),
                    Ev.Ch("Bury the report", "The report is buried, to general relief. {a1} files a note of the burial. It has started a second ledger with your name on it.",
                        Fx.Mood("a1", -8), Fx.Morale(1)),
                    Ev.Ch("Hire it as finance director", "{a1} accepts the post and a tie. Budgets are met for the first time ever. It has asked to see your expenses, 'when convenient'.",
                        Fx.Mood("a1", 12), Fx.Xp("a1", 30), Fx.Res("vouchers", 120), Fx.Morale(-2)),
                },
            },
            new EventDef("spc_goblin_wifi", "Password Incorrect",
                "{a1} has changed every password in the facility to its own name, misspelt differently each time. {dave} is locked out of the lights. {h1} is locked out of the biscuit cupboard, which has a keypad for reasons lost to history.")
            {
                tone = "bad", weight = 8, minDay = 2, cast = { Ev.A("a1", species: "goblin"), Ev.H("h1") },
                choices =
                {
                    Ev.Check("Have {h1} guess them", "h1", Attr.Tec, 12,
                        "{h1} realises the misspellings are alphabetical and cracks the lot before tea. {a1} is impressed, and a little hurt.", Ev.Do(Fx.Xp("h1", 40), Fx.Morale(2)),
                        "{h1} guesses wrong three times. The biscuit cupboard locks for thirty years.", Ev.Do(Fx.Morale(-3), Fx.Res("food", -40))),
                    Ev.Ch("Ask the goblin nicely", "It resets them in exchange for a turn on the router. The signal is now superb and research flies. It has also ordered several things.",
                        Fx.Mood("a1", 10), Fx.Research(30), Fx.Res("vouchers", -80)),
                    Ev.Ch("Factory reset everything", "Everything is reset to the default password, which is 'password'. Order is restored and half a day's readings are lost. Security is theoretical.",
                        Fx.Mood("a1", -8), Fx.Res("data", -20), Fx.Morale(1)),
                },
            },
            new EventDef("spc_custard_skin", "Do Not Disturb",
                "{a1} has formed a skin and is refusing all visitors. A handler who tapped on the glass was told, in a wobbling voice, that it was 'setting'. Research is postponed out of something very like politeness.")
            {
                tone = "weird", weight = 7, cooldownHours = 120, cast = { Ev.A("a1", species: "custard") },
                auto = { Fx.Mood("a1", 6), Fx.Instab("a1", -4) },
            },
            new EventDef("spc_idiot_door", "Several Of Them, In A Door",
                "{a1} has filled its cell with copies of itself, and all of them have tried to leave through the door at once. They are stuck, forming a sort of plug. The ones at the back are still pushing. The ones at the front are apologising.")
            {
                tone = "weird", weight = 8, minDay = 2, cast = { Ev.A("a1", species: "idiot") },
                choices =
                {
                    Ev.Ch("Pull them out one at a time", "It takes four hours and a tub of margarine. The copies pop out like corks and merge back into one {a1}, who is slightly larger and very pleased.",
                        Fx.Xp("a1", 30), Fx.Mood("a1", 5), Fx.Res("food", -30)),
                    Ev.Ch("Leave the plug in", "The plug is, technically, a door. It holds all night and the cell has never been so secure. The lab swabs the ones within reach. They complain.",
                        Fx.Res("dna", 30), Fx.Mood("a1", -10), Fx.Instab("a1", 6)),
                    Ev.Ch("Count them", "There are 23. Then 24. The count is useful to the lab and oddly calming for the copies. The counter needs a lie-down.",
                        Fx.Res("data", 40), Fx.Morale(-1)),
                },
            },
            new EventDef("spc_leech_kettle", "Somebody Has Had The Tea",
                "The staff kettle is empty again. So is the urn, the emergency flask and a cup {dave} insists he was 'saving'. {a1} is in its cell, vibrating slightly, with the expression of something that has had eleven teas.")
            {
                tone = "bad", weight = 8, minDay = 3, cast = { Ev.A("a1", species: "leech") },
                choices =
                {
                    Ev.Ch("Give it a tea ration", "{a1} gets its own pot at four o'clock sharp. The thefts stop. It has begun extending a pinkie.", Fx.Mood("a1", 12), Fx.Res("water", -50)),
                    Ev.Ch("Lock up the kettle", "The kettle is padlocked and the tanks recover. {a1} goes through withdrawal, noisily. Staff unlock the kettle forty times a day and resent each one.",
                        Fx.Mood("a1", -10), Fx.Morale(-2), Fx.Res("water", 60)),
                    Ev.Ch("Put the caffeine to work", "A vibrating {a1} is pointed at the lab's backlog. It sorts six months of samples in an afternoon, then sleeps for two days.",
                        Fx.Res("data", 50), Fx.Instab("a1", 8), Fx.Mood("a1", -4)),
                },
            },
            new EventDef("spc_intern_filing", "The Filing Has Been Done",
                "{a1} let itself out last night, did the filing, watered the pot plant, left a note saying 'happy to help!!' and let itself back in. The filing is correct. Nobody has ever asked it to do anything. It just wants the experience.")
            {
                tone = "good", weight = 7, cooldownHours = 120, online = false, cast = { Ev.A("a1", species: "intern") },
                auto = { Fx.Res("data", 30), Fx.Mood("a1", 5) },
            },
            new EventDef("spc_vending_thing", "Exact Change Only",
                "{a1} accepted {h1}'s coin an hour ago and has dispensed nothing. {h1} is still pressing B4. {dave}, who has history with vending machines, is watching the feed with what he calls 'professional interest'.")
            {
                tone = "story", weight = 7, minDay = 6, cast = { Ev.A("a1", species: "vending"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Let DAVE handle it", "{dave} addresses {a1} for nine minutes in a tone nobody has heard before. It dispenses the coin, a snack and an apology. {dave} will be smug for days.",
                        Fx.Morale(3), Fx.Mood("a1", -10), Fx.Res("food", 20)),
                    Ev.Ch("Refund {h1} from petty cash", "{h1} is refunded. {a1} learns that this works on you and tries it on the whole shift.",
                        Fx.Mood("h1", 5), Fx.Mood("a1", 6), Fx.Res("vouchers", -60)),
                    Ev.Ch("Have {h1} shake it", "{h1} rocks it exactly as one should not. It pays out the coin, four more coins and a snack dated next year. Then it falls on {h1}. It was always going to.",
                        Fx.Res("vouchers", 100), Fx.Hurt("h1", 45), Fx.Mood("a1", -6)),
                },
            },
            new EventDef("spc_grandma_knit", "A Cosy For Everything",
                "{a1} has knitted cosies for the containment door, the camera, two handlers and the fire extinguisher. Nobody knows where the wool comes from. The door is harder to open and everyone is slightly warmer.")
            {
                tone = "good", weight = 6, cooldownHours = 168, cast = { Ev.A("a1", species: "grandma") },
                auto = { Fx.Morale(2), Fx.Mood("a1", 5) },
            },

            // ------------------------------------------------------------ specimens and staff
            new EventDef("spc_staring_contest", "The Staring Contest",
                "{h1} and {a1} have been locked in a staring contest through the observation window since breakfast. Neither will say who started it. A crowd has gathered. {dave} is running a book and the odds on {h1} are not flattering.")
            {
                tone = "story", weight = 9, minDay = 2, needs = "aliens>0", cast = { Ev.A("a1"), Ev.H("h1") },
                choices =
                {
                    Ev.Check("Back {h1}", "h1", Attr.Res, 12,
                        "At hour six, {a1} blinks: all of its eyes, in sequence. {h1} is carried shoulder-high down the corridor and your winnings are substantial.", Ev.Do(Fx.Xp("h1", 40), Fx.Morale(4), Fx.Res("vouchers", 120), Fx.Mood("a1", -6)),
                        "{h1} blinks, sneezes and falls off the stool. {a1} does a lap of honour round its cell.", Ev.Do(Fx.Mood("h1", -8), Fx.Mood("a1", 10), Fx.Res("vouchers", -80))),
                    Ev.Ch("Back the alien", "You back {a1}, quietly. It wins, of course; it was asleep with its eyes open. Your winnings are healthy and {h1} must never know.",
                        Fx.Res("vouchers", 100), Fx.Mood("a1", 8), Fx.Mood("h1", -8), Fx.Morale(-1)),
                    Ev.Ch("Call it a draw", "You declare a draw and send everyone back to work. Both contestants look relieved and neither will admit it.",
                        Fx.Mood("h1", 3), Fx.Mood("a1", 3)),
                },
            },
            new EventDef("spc_softie_bond", "It Likes You",
                "{a1} has started waiting by the glass for {h1}'s shift. When {h1} arrives it does a small, terrible dance. {h1} has started doing it back. The other handlers were asked not to film it, and have ignored this.")
            {
                tone = "good", weight = 8, cooldownHours = 96, needs = "aliens>0", cast = { Ev.A("a1"), Ev.H("h1", trait: "softie") },
                auto = { Fx.Mood("a1", 10), Fx.Mood("h1", 6), Fx.Xp("a1", 15) },
            },
            new EventDef("spc_cell_neighbours", "Neighbours",
                "{a1} and {a2} have fallen out over the wall between their cells. {a1} bangs on it at night. {a2} has retaliated with a smell. Each has asked a handler, in its own way, to have the other 'spoken to'.")
            {
                tone = "story", weight = 8, minDay = 3, needs = "aliens>1", cast = { Ev.A("a1"), Ev.A("a2") },
                choices =
                {
                    Ev.Ch("Move them apart", "Cells are swapped round. Peace returns. Each believes it won, and is unbearable about it.",
                        Fx.Mood("a1", 5), Fx.Mood("a2", 5)).Cost("materials", 40),
                    Ev.Ch("Make them share", "A week in one cell. Day one: carnage. Day four: a truce. Day seven: they are found asleep in a heap and deny everything.",
                        Fx.Mood("a1", -6), Fx.Mood("a2", -6), Fx.Xp("a1", 30), Fx.Xp("a2", 30)),
                    Ev.Ch("Let them have it out", "A supervised bout in the exercise yard. It is over in nine seconds and both are prouder of it than they should be. Staff enjoyed it enormously.",
                        Fx.Xp("a1", 25), Fx.Instab("a1", 4), Fx.Mood("a2", -8), Fx.Morale(3)),
                },
            },
            new EventDef("spc_talent_show", "Containment Variety Night",
                "{h1} has organised a specimen talent show 'for enrichment'. {a1} will be doing impressions. {a2} has an act involving a bucket that nobody has been allowed to preview. The whole facility wants tickets.")
            {
                tone = "good", weight = 6, minDay = 8, needs = "aliens>2", cooldownHours = 240, cast = { Ev.A("a1"), Ev.A("a2"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Sell tickets", "A full house. {a1}'s impression of {dave} brings the roof down. {a2}'s bucket act is discussed only in whispers. The takings are excellent.",
                        Fx.Res("vouchers", 200), Fx.Morale(3), Fx.Mood("a1", 6), Fx.Instab("a2", 5)),
                    Ev.Ch("Free entry, for morale", "Everyone crams in. For one evening the specimens and the staff are just some acts and an audience. The bucket is retired with honours.",
                        Fx.Morale(7), Fx.Mood("a1", 8), Fx.Mood("a2", 8)),
                    Ev.Ch("Film the rehearsals instead", "No show; the lab films the rehearsals for study. Useful behavioural data, and rather less joy. {h1} takes the posters down one by one.",
                        Fx.Res("data", 60), Fx.Mood("h1", -8)),
                },
            },
            new EventDef("spc_migration_stray", "It Followed Us Home",
                "With the migration passing overhead, something has dropped out of the flock and is sitting on the blast door's welcome mat. It is small, damp and making a noise like a kettle. {h1} has already named it, which is always a mistake.")
            {
                tone = "good", weight = 12, needs = "weekly:migration", cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Bring it in", "It is carried in wrapped in a tea towel and shown to a cell. It immediately does something to the cell.", Fx.Specimen(), Fx.Mood("h1", 6)),
                    Ev.Ch("Swab it and shoo it", "A quick swab and a gentle shove with a broom. It rejoins the flock. {h1} waves. It does not wave back; it has no arms yet.",
                        Fx.Res("dna", 35), Fx.Mood("h1", -5)),
                },
            },
        };
    }
}
