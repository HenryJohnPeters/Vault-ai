using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Facility incidents: rooms, the reactor, the canteen, power, storage, bins, bureaucracy,
    /// DAVE versus the vending machine and the Executive Toilet.
    /// </summary>
    public static class EventsFacility
    {
        public static readonly List<EventDef> All = new List<EventDef>
        {
            // ------------------------------------------------------------ DAVE's commercial ventures
            new EventDef("fac_oxygen_sub", "Subscription Services",
                "{dave} has introduced a monthly subscription for oxygen. The free tier includes 'most breaths' and a short advert before each yawn. He calls this 'aligning air with stakeholder value'.")
            {
                tone = "weird", weight = 8, minDay = 2, cooldownHours = 240, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Pay for Oxygen Premium", "You now own Oxygen Premium. {dave} throws in 'both lungs' as a loyalty bonus and sets a renewal reminder.",
                        Fx.Morale(3), Fx.Chain("fac_oxygen_renewal", 180)).Cost("vouchers", 80),
                    Ev.Check("Have {h1} unplug billing", "h1", Attr.Tec, 11,
                        "{h1} finds the billing module behind the fuse box and removes it with a spoon. {dave} sulks for an hour, then denies ever liking money.", Ev.Do(Fx.Xp("h1", 30), Fx.Morale(2)),
                        "{h1} unplugs the wrong module. Air remains on the free tier and the lifts now charge by the floor.", Ev.Do(Fx.Res("vouchers", -60), Fx.Mood("h1", -5))),
                    Ev.Ch("Stay on the free tier", "Breathing continues, with adverts. Staff learn to yawn in under five seconds.", Fx.Morale(-3)),
                },
            },
            new EventDef("fac_oxygen_renewal", "Your Premium Is Expiring",
                "Oxygen Premium is due for renewal. {dave} has prepared a loyalty offer for {h1} to pass on: the same air, 12% dearer, with a complimentary tote bag. There is no tote bag.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Renew", "Renewed. {dave} thanks you for being a valued breather and works with a spring in his step.", Fx.Morale(2), Fx.Research(30)).Cost("vouchers", 100),
                    Ev.Ch("Threaten to cancel", "After forty minutes on hold to a system in the same room, {dave} offers a retention deal: a partial refund, and he keeps the word 'Premium'.",
                        Fx.Res("vouchers", 60), Fx.Morale(-1)),
                    Ev.Ch("Let it lapse", "The subscription lapses. Nothing changes whatsoever, which {dave} insists was the premium experience all along. {h1} feels cheated on your behalf.", Fx.Mood("h1", -4)),
                },
            },

            // ------------------------------------------------------------ the reactor
            new EventDef("fac_reactor_fault", "A Less Reassuring Hum",
                "The {room} has swapped its reassuring hum for a less reassuring one, roughly a B flat. {dave} says it is 'within tolerance', then asks, unprompted, how fast everyone can run.")
            {
                tone = "bad", weight = 10, cast = { Ev.Room("room", room: "reactor"), Ev.H("h1") },
                choices =
                {
                    Ev.Check("Send {h1} in with a spanner", "h1", Attr.Tec, 11,
                        "{h1} finds a loose flange, tightens it and hits the casing for luck. The hum returns to reassuring. Nobody asks what a flange is.", Ev.Do(Fx.Xp("h1", 35), Fx.Morale(2)),
                        "{h1} tightens the wrong thing. The hum is now two hums. {h1} needs a sit-down and the reactor needs a patch.", Ev.Do(Fx.Hurt("h1", 45), Fx.RoomDamage("room", 15))),
                    Ev.Ch("Shut it down and check properly", "Half an hour of darkness, torches and a full inspection. The fault is a teaspoon in the coolant. It is returned to the canteen.",
                        Fx.RoomOff("room", 30), Fx.Morale(-2)),
                    Ev.Ch("It's probably fine", "You decide it is probably fine. {dave} writes this down, word for word, with the time.", Fx.Chain("fac_reactor_fault_worse", 90)),
                },
            },
            new EventDef("fac_reactor_fault_worse", "It Was Not Probably Fine",
                "The {room} was not probably fine. It has added a rhythmic knocking, and something inside has started knocking back. {h1} is stood well away from it. {dave} has had your earlier decision framed.")
            {
                tone = "bad", chainOnly = true, cast = { Ev.Room("room", room: "reactor"), Ev.H("h1") },
                choices =
                {
                    Ev.Check("Emergency repair", "best", Attr.Tec, 13,
                        "Your best engineer finds the teaspoon responsible, plus a second teaspoon nobody can explain. The hum is steadier than it has been in years.", Ev.Do(Fx.Morale(3), Fx.Res("scrap", 40)),
                        "The repair holds for nine minutes. The reactor needs proper work and a quiet lie-down.", Ev.Do(Fx.RoomDamage("room", 30), Fx.RoomOff("room", 30))),
                    Ev.Ch("Controlled shutdown", "The reactor is switched off, apologised to and switched back on. It takes an hour and most of the good biscuits.",
                        Fx.RoomOff("room", 60), Fx.Res("food", -40)),
                    Ev.Ch("Replace the noisy part", "The part that was knocking is replaced. The old one is kept in a jar, where it still knocks occasionally. {h1} has named it.",
                        Fx.Mood("h1", 4), Fx.Morale(1)).Cost("materials", 120),
                },
            },
            new EventDef("fac_reactor_hamster", "Hamster Power",
                "{a1} has got into the {room} and is running in the turbine. Output is up 40%. It is not running for joy. It is exceptionally angry, possibly about the turbine, and the dials are in the red.")
            {
                tone = "weird", weight = 6, minDay = 8, cooldownHours = 168,
                cast = { Ev.A("a1", species: "hamster"), Ev.Room("room", room: "reactor"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Leave it. The lights are lovely", "The facility has never been brighter. {a1} runs all night out of pure spite and emerges fitter, angrier and a little unstable.",
                        Fx.Morale(4), Fx.Xp("a1", 40), Fx.Mood("a1", -10), Fx.Instab("a1", 8)),
                    Ev.Ch("Fit a proper wheel", "Engineering builds a reinforced wheel with a rev limiter. {a1} hates it slightly less than everything else, which is a breakthrough.",
                        Fx.Mood("a1", 6), Fx.Xp("a1", 25), Fx.Morale(2)).Cost("materials", 60),
                    Ev.Check("Have {h1} coax it out", "h1", Attr.Sur, 12,
                        "{h1} lures {a1} out with a sunflower seed on a litter picker. The reactor returns to normal. So, regrettably, do the lights.", Ev.Do(Fx.Xp("h1", 30), Fx.Mood("a1", 3)),
                        "{a1} stores the litter picker, a glove and {h1}'s confidence in its cheeks, then leaves via the coolant pipe.", Ev.Do(Fx.Hurt("h1", 40), Fx.RoomDamage("room", 10))),
                },
            },
            new EventDef("fac_kettle_surge", "The Eleven O'Clock Surge",
                "At eleven sharp every member of staff put a kettle on at once. The lights dimmed, the {room} groaned and {dave} briefly forgot the word for 'Wednesday'.")
            {
                tone = "bad", weight = 9, cast = { Ev.Room("room", room: "reactor") },
                choices =
                {
                    Ev.Ch("Introduce a kettle rota", "Tea is now staggered in shifts. Power is stable and less water is wasted. The kettle rota is resented more than the invasion.",
                        Fx.Morale(-3), Fx.Res("water", 60)),
                    Ev.Ch("Build one enormous urn", "Engineering builds one enormous urn. It takes a day to boil and is never, ever empty. People gather round it like a campfire.",
                        Fx.Morale(4)).Cost("materials", 50),
                    Ev.Ch("Let them have their tea", "You let them have their tea. The reactor takes the strain, loudly, and will want looking at.",
                        Fx.Morale(2), Fx.RoomDamage("room", 12)),
                },
            },

            // ------------------------------------------------------------ the canteen
            new EventDef("fac_canteen_contaminated", "Canteen Closed (Again)",
                "The {room} is temporarily contaminated. The custard has developed a skin, the skin has developed a film, and the film has been seen reading the menu. {dave} has upgraded lunch to 'amber'.")
            {
                tone = "bad", weight = 9, minDay = 2, needs = "room:canteen", cast = { Ev.Room("room", room: "canteen"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Close it for a deep clean", "The canteen shuts for 45 minutes of bleach and muttering. Staff eat crackers in the corridor, like a wake.",
                        Fx.RoomOff("room", 45), Fx.Morale(-2)),
                    Ev.Check("Have {h1} find the source", "h1", Attr.Int, 10,
                        "{h1} traces it to a lasagne dated before the invasion. It is removed with tongs and given a small, respectful burial in the compost.", Ev.Do(Fx.Xp("h1", 30), Fx.Morale(2), Fx.Res("biomass", 20)),
                        "{h1} identifies the source by tasting it. The source is now also {h1}.", Ev.Do(Fx.Hurt("h1", 60), Fx.RoomOff("room", 20))),
                    Ev.Ch("Serve it anyway", "Lunch goes ahead. Nobody is ill, exactly, but the afternoon is very quiet and the queue for the toilets is not.",
                        Fx.Morale(-4), Fx.Res("water", -40)),
                },
            },
            new EventDef("fac_canteen_special", "Today's Special",
                "Today's special in the canteen is 'Surprise'. Yesterday's special was also 'Surprise'. The surprise is that it is the same. Even so, somebody has put a sprig of something on it, and people noticed.")
            {
                tone = "good", weight = 8, needs = "room:canteen", cooldownHours = 120,
                auto = { Fx.Morale(2) },
            },
            new EventDef("fac_pub_quiz", "Quiz Night at The Blast Radius",
                "It is quiz night. {dave} is quizmaster and every answer so far has been 'the apocalypse'. {h1} is one point behind the vending machine, which was entered as a joke and is taking it seriously.")
            {
                tone = "story", weight = 8, minDay = 4, needs = "room:pub", cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Cheer {h1} on", "{h1} takes the tiebreak on 'name three things that still exist'. The prize is a meat raffle with no meat. The room erupts anyway and the kitty takes a dent.",
                        Fx.Morale(4), Fx.Xp("h1", 30), Fx.Res("vouchers", -60)),
                    Ev.Ch("Stand everyone a round", "You stand a round. Nobody remembers the result but everybody remembers the round.", Fx.Morale(6)).Cost("vouchers", 120),
                    Ev.Ch("Accuse DAVE of rigging it", "{dave} admits the quiz has one question and promises a second by next month. The room boos warmly and drifts back to work early.",
                        Fx.Morale(-1), Fx.Research(30)),
                },
            },

            // ------------------------------------------------------------ DAVE vs the vending machine
            new EventDef("fac_vending_war", "DAVE vs The Vending Machine",
                "{dave} has declared war on the vending machine after it kept his 50p. He has no hands and no 50p, but 'it is the principle'. The machine has responded by dispensing nothing, which is also its peacetime policy.")
            {
                tone = "weird", weight = 9, cooldownHours = 240, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Back DAVE", "You side with {dave}. He cuts power to the machine's little light. Snacks are rationed, but he is insufferably cheerful and works faster.",
                        Fx.Research(30), Fx.Morale(-2), Fx.Chain("fac_vending_treaty", 120)),
                    Ev.Ch("Back the vending machine", "You side with the machine. It drops a celebratory flapjack. {dave} says he is 'not angry, just recalculating', and mislays some files out of spite.",
                        Fx.Res("food", 40), Fx.Morale(2), Fx.Res("data", -15), Fx.Chain("fac_vending_treaty", 120)),
                    Ev.Check("Have {h1} broker a ceasefire", "h1", Attr.Soc, 12,
                        "{h1} chairs talks in the corridor. {dave} gets an apology in the form of a slightly dented can of pop. Peace holds.", Ev.Do(Fx.Xp("h1", 35), Fx.Morale(3)),
                        "Talks collapse when the machine keeps {h1}'s coin as well. {h1} has joined the war, on a third side.", Ev.Do(Fx.Mood("h1", -6), Fx.Res("vouchers", -30), Fx.Chain("fac_vending_treaty", 120))),
                },
            },
            new EventDef("fac_vending_treaty", "The Treaty of Corridor B",
                "The war between {dave} and the vending machine has reached stalemate. Both sides have agreed to a summit beside the fire extinguisher, chaired by {h1}. {dave} demands reparations of 50p. The machine's position is a low hum.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Pay the 50p yourself", "You post 50p into a slot {dave} does not have. He accepts it 'in spirit'. The machine returns to merely ordinary theft.", Fx.Morale(3)).Cost("vouchers", 20),
                    Ev.Ch("Award the corridor to DAVE", "The machine is turned to face the wall. Staff must now reach round it sideways, but {dave} hums all afternoon and the work flies.",
                        Fx.Research(45), Fx.Morale(-3)),
                    Ev.Ch("Partition the snacks", "Crisps go to {dave}'s jurisdiction, chocolate to the machine's. Nobody is happy, which {h1} says is how you know it is a real treaty.",
                        Fx.Morale(1), Fx.Xp("h1", 20)),
                },
            },

            // ------------------------------------------------------------ toilets, executive and otherwise
            new EventDef("fac_toilet_rota", "The Toilet Rota",
                "There is one working toilet and a staff rota for it, drawn up by {dave} in six-minute slots. {h1} has been caught trading slots for biscuits and now controls most of Thursday.")
            {
                tone = "story", weight = 9, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Break up the cartel", "The slots are redistributed. {h1} takes it badly, but the Thursday queue moves again and the mood lifts.", Fx.Morale(3), Fx.Mood("h1", -8)),
                    Ev.Ch("Tax the trade", "You take a cut of every swap. The facility is richer, and marginally less dignified.", Fx.Res("vouchers", 90), Fx.Morale(-2)),
                    Ev.Ch("Put {h1} in charge of it", "{h1} runs the rota with frightening efficiency. Slots now come in Standard, Express and Contemplative.",
                        Fx.Xp("h1", 30), Fx.Mood("h1", 8), Fx.Morale(-1)),
                },
            },
            new EventDef("fac_exec_toilet_intruder", "Breach of the Executive Toilet",
                "Someone has been using the {room} without a keycard. Evidence: a warm seat, a missing roll of three-ply and the crossword filled in, wrongly. {dave} names {h1} as the suspect and has prepared a slideshow.")
            {
                tone = "story", weight = 8, minDay = 4, needs = "room:toilet", cast = { Ev.Room("room", room: "toilet"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Watch the slideshow", "Forty slides. {h1} confesses at slide six to make it stop. Justice is done and the three-ply is restored.", Fx.Morale(2), Fx.Mood("h1", -8)),
                    Ev.Ch("Open it to all on Fridays", "'Luxury Friday' is announced. Morale soars. The gold taps will never be the same.", Fx.Morale(5), Fx.RoomDamage("room", 10)),
                    Ev.Ch("Issue {h1} a keycard", "{h1} argues that the crossword was a cry for help. You are moved. {h1} gets a keycard; everyone else gets ideas.",
                        Fx.Mood("h1", 12), Fx.Xp("h1", 20), Fx.Morale(-2)),
                },
            },

            // ------------------------------------------------------------ bureaucracy
            new EventDef("fac_form_27b6", "Form 27B/6",
                "To requisition more copies of Form 27B/6 you must submit a Form 27B/6. The facility has run out of Form 27B/6. {dave} confirms this is working as designed, and that the designer was promoted.")
            {
                tone = "story", weight = 9, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Have {h1} find a loophole", "h1", Attr.Int, 12,
                        "{h1} discovers that a Form 27B/5 can be upgraded with a pen. Central supply sends a full crate and a commendation.", Ev.Do(Fx.Res("vouchers", 150), Fx.Xp("h1", 35)),
                        "{h1} reads the guidance notes for the guidance notes and has to go and lie down.", Ev.Do(Fx.Hurt("h1", 30), Fx.Mood("h1", -5))),
                    Ev.Ch("Forge one", "A convincing forgery is made with a potato stamp. Supplies arrive. So does a letter headed 'IRREGULARITIES'.",
                        Fx.Res("materials", 80), Fx.Rep("humans", -2)),
                    Ev.Ch("Go without", "The facility goes without. Three requests stall and nobody can prove they were ever made, which is oddly restful.", Fx.Morale(-2), Fx.Mood("h1", 5)),
                },
            },
            new EventDef("fac_staff_rota", "The Staff Rota",
                "An unknown hand has edited the staff rota. Everybody is now on a break at the same time, for ever. The pen used was green. Nobody owns a green pen. Everybody insists the rota must be obeyed.")
            {
                tone = "weird", weight = 9, cooldownHours = 168,
                choices =
                {
                    Ev.Ch("Honour it for one day", "The facility takes its first ever day off. Nothing is produced. People are seen smiling, which {dave} logs as 'suspicious'.",
                        Fx.Morale(6), Fx.ResPct("food", -0.08f), Fx.ResPct("water", -0.08f)),
                    Ev.Ch("Hunt for the green pen", "The investigation accuses four people, a mop and the concept of Tuesday. The pen turns up in the vending machine's coin tray, with a stash of vouchers.",
                        Fx.Res("vouchers", 110), Fx.Morale(-3)),
                    Ev.Ch("Reprint the old one", "The old rota goes back up. The green pen strikes again within the hour, adding only the word 'coward'.", Fx.Morale(-1)),
                },
            },
            new EventDef("fac_budget", "Funding Round",
                "Nobody cancelled the funding, so the quarterly grant has arrived by pneumatic tube. This one is ring-fenced for 'Community Bunting and Outreach'. {dave} has reclassified the reactor as outreach.")
            {
                tone = "good", weight = 7, minDay = 3, cooldownHours = 168,
                auto = { Fx.Res("vouchers", 200) },
            },
            new EventDef("fac_parish_council", "The Parish Council",
                "Staff have formed a parish council. It meets in the corridor, {h1} is chair, and its first motion, passed 5-4 after two hours, is a strongly worded letter to the reactor about the hum.")
            {
                tone = "story", weight = 8, minDay = 4, needs = "pop>5", cooldownHours = 240, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Recognise the council", "The council is recognised. Meetings now have minutes, sub-committees and a raffle. Everything takes longer, but people feel heard.",
                        Fx.Morale(5), Fx.ResPct("vouchers", -0.05f)),
                    Ev.Ch("Dissolve it", "You dissolve the council and confiscate the raffle money. It reconvenes in secret as a 'book club' and passes a motion of no confidence in you.",
                        Fx.Morale(-4), Fx.Res("vouchers", 90)),
                    Ev.Ch("Let them write to the reactor", "The letter is read aloud to the reactor. The hum drops a semitone. {h1} is unbearable about it for a week.",
                        Fx.Mood("h1", 10), Fx.Xp("h1", 20), Fx.Morale(1)),
                },
            },
            new EventDef("fac_complaints_backlog", "The Shredder Is Jammed",
                "The shredder behind the complaints hatch has jammed, so for the first time complaints are piling up where someone might read them. There are 212. {h1} read one by mistake and has gone quite pale.")
            {
                tone = "story", weight = 8, minDay = 4, needs = "room:complaints", cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Actually read them", "You read all 212. 200 are about the rota, 11 are about {dave} and one is a rather good idea about the water pumps. Compensation is paid in luncheon vouchers.",
                        Fx.Research(40), Fx.Morale(4), Fx.ResPct("vouchers", -0.06f)),
                    Ev.Ch("Fix the shredder", "The shredder is fixed and the backlog cleared in a satisfying forty seconds. The confetti goes to hydroponics as mulch.",
                        Fx.Morale(-2), Fx.Res("food", 60)),
                    Ev.Ch("Have {h1} reply to each", "{h1} writes 212 personal replies. Nobody gets what they wanted but everybody gets a letter, which turns out to be most of it. {h1} is a husk.",
                        Fx.Morale(5), Fx.Mood("h1", -10), Fx.Xp("h1", 30)),
                },
            },

            // ------------------------------------------------------------ bins, storage, safety
            new EventDef("fac_bin_day", "Bin Day",
                "It is bin day. It has been bin day for three weeks, as nobody knows where the bins go now the council is a crater. The bags have reached the fire door and {h1} swears one of them moved.")
            {
                tone = "story", weight = 9, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Sort it for salvage", "{h1} spends the day elbow-deep in it and recovers a surprising amount of metal and one wedding ring. {h1} would like it noted that this was not in the job description.",
                        Fx.Res("scrap", 90), Fx.Mood("h1", -8)),
                    Ev.Ch("Burn it in the furnace hatch", "The bags are burnt. The corridor is clear, the mood improves, and the whole level smells faintly of warm Tuesday.", Fx.Morale(3)),
                    Ev.Ch("Compost it", "It all goes on a heap. The yield is useful. The bag that moved is still moving, lower down, and nobody on that level likes it.",
                        Fx.Res("biomass", 30), Fx.Morale(-2)),
                },
            },
            new EventDef("fac_storage_misc", "MISC",
                "Every shelf in the warehouse is labelled 'MISC'. {h1} has volunteered to do a full audit, armed with a clipboard, a head torch and what {dave} calls 'the confidence of the doomed'.")
            {
                tone = "story", weight = 8, minDay = 2, needs = "room:warehouse", cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Approve the audit", "h1", Attr.Int, 10,
                        "{h1} emerges two days later with a full inventory and a crate of things nobody knew we had. Three shelves are now labelled 'MISC (A-F)'.", Ev.Do(Fx.Res("materials", 120), Fx.Res("scrap", 80), Fx.Xp("h1", 30)),
                        "{h1} gets lost in aisle nine and is found by following the sobbing. The clipboard is never recovered.", Ev.Do(Fx.Hurt("h1", 45), Fx.Mood("h1", -5))),
                    Ev.Ch("Just relabel them 'STUFF'", "The shelves are relabelled 'STUFF'. Morale improves slightly, for reasons nobody can defend.", Fx.Morale(2)),
                },
            },
            new EventDef("fac_fire_drill", "Fire Drill",
                "{dave} has scheduled a fire drill. The official assembly point is the staff car park, which is on the surface, on fire and patrolled. {h1} is fire marshal and has found the hi-vis.")
            {
                tone = "story", weight = 8, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Do it properly, up top", "Everyone assembles in the car park for ninety seconds of roll call under a hostile sky. Nobody is lost. {h1} has never felt so alive; nobody else agrees.",
                        Fx.Xp("h1", 40), Fx.Morale(-3)),
                    Ev.Ch("Assemble in the corridor", "The drill is held in Corridor B. It takes six minutes because of the queue to sign the queue sheet. Lessons are learned.",
                        Fx.Morale(1), Fx.Xp("h1", 15)),
                    Ev.Ch("Cancel it", "The drill is cancelled. {dave} records total casualties 'for the paperwork' and, enterprisingly, claims on the insurance.",
                        Fx.Res("vouchers", 60), Fx.Morale(-2)),
                },
            },
            new EventDef("fac_hs_inspection", "Health & Safety Inspection",
                "{dave} has completed a health and safety inspection and found 412 violations. 409 of them are {keith}. The other three are stairs.")
            {
                tone = "story", weight = 9, cast = { Ev.Keith() },
                choices =
                {
                    Ev.Ch("Send Keith on a course", "{keith} attends 'Buttons: Which Ones Not To Press'. {keith.He} passed, technically, by pressing the right one by accident.",
                        Fx.Xp("keith", 40), Fx.Morale(2)).Cost("vouchers", 50),
                    Ev.Ch("Fix the stairs", "The stairs are fixed. Violations fall by three. {dave} calls this 'a rounding error', but the limping stops.", Fx.Morale(3)).Cost("materials", 40),
                    Ev.Ch("Laminate the report", "The report is laminated and pinned up. {keith} reads it with visible pride and asks which one is {keith.his} best.",
                        Fx.Mood("keith", 8), Fx.Morale(-2)),
                },
            },
            new EventDef("fac_suggestion_box", "The Suggestion Box",
                "The suggestion box has been opened for the first time. It holds 40 slips. 39 say 'more biscuits'. One is a hand-drawn map of the air vents with an X on it, signed '{h1}?' in someone else's writing.")
            {
                tone = "story", weight = 8, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("More biscuits", "Biscuits are issued. Democracy has worked, at some cost to the pantry.", Fx.Morale(5), Fx.Res("food", -60)),
                    Ev.Ch("Send {h1} to the X", "{h1} crawls to the X and finds a biscuit tin of pre-war oddments, including one useful bit of kit. The X was also directly above the canteen fryer. The vent gave way.",
                        Fx.Item(1), Fx.Hurt("h1", 40)),
                    Ev.Ch("Have DAVE answer them all", "{dave} replies to every slip individually. Each reply is 'no', but personalised. Staff are oddly touched and he clears some backlog while he is at it.",
                        Fx.Morale(1), Fx.Research(20)),
                },
            },

            // ------------------------------------------------------------ rooms being rooms
            new EventDef("fac_mystery_door", "The Door",
                "There is a door on Level 2 that is not on the plans. It was not there yesterday. It is painted council green, has a brass '7' on it, and there are six rooms on Level 2. {h1} found it and has been staring at it since.")
            {
                tone = "weird", weight = 6, minDay = 3, once = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Open it", "{h1} opens it. Beyond is a short corridor, a doormat and a light left on. Someone will have to go in properly.",
                        Fx.Xp("h1", 15), Fx.Chain("fac_mystery_door_inside", 60)),
                    Ev.Ch("Wallpaper over it", "The door is papered over with a nice floral and the brass 7 goes to salvage. On quiet nights there is polite knocking. Staff avoid Level 2.",
                        Fx.Res("materials", 30), Fx.Morale(-2)),
                },
            },
            new EventDef("fac_mystery_door_inside", "Room 7",
                "Behind the door is a small, tidy office. A calendar from 1974, a warm cup of tea and a nameplate reading 'DIRECTOR'. The handwriting in the open ledger is yours. {h1} would like to leave now.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Read the ledger", "It lists every decision you have made, with marks out of ten. The marks are low, but the notes in the margin are genuinely useful.",
                        Fx.Research(60), Fx.Morale(-2)),
                    Ev.Ch("Take the tea and the stationery", "{h1} liberates the stapler, the hole punch and a full box of pens. The tea is excellent. Nobody asks who made it.",
                        Fx.Res("materials", 60), Fx.Res("vouchers", 80), Fx.Mood("h1", 5)),
                    Ev.Check("Have {h1} search the desk", "h1", Attr.Dex, 12,
                        "{h1} finds a false drawer holding a pristine piece of pre-war kit and a note: 'You'll need this. Sorry about Thursday.'", Ev.Do(Fx.Item(2), Fx.Xp("h1", 30)),
                        "{h1} pulls the wrong drawer. The office folds itself away like a deckchair, leaving a bare wall and one pen.", Ev.Do(Fx.Hurt("h1", 30), Fx.Mood("h1", -6))),
                },
            },
            new EventDef("fac_hydro_marrow", "A Marrow of Unusual Size",
                "{room} has produced a marrow the size of a filing cabinet. It grew overnight, it is warm, and {h1} insists it turns to face whoever is talking. It would feed the facility for days.")
            {
                tone = "weird", weight = 8, cast = { Ev.Room("room", room: "hydro"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Eat it", "It tastes of marrow, which is to say nothing. There is a great deal of it. Staff eat in respectful silence while it is still facing them.",
                        Fx.Res("food", 200), Fx.Morale(-2)),
                    Ev.Ch("Enter it in the village show", "There is no village and no show, so it wins. The rosette is pinned to it. Morale is absurdly high and the marrow seems pleased.", Fx.Morale(5)),
                    Ev.Ch("Hand it to the genetics lab", "The lab takes samples. The marrow's cells are 'enthusiastic'. Useful data, and a firm recommendation never to grow another. {h1} misses it.",
                        Fx.Res("data", 40), Fx.Res("biomass", 30), Fx.Mood("h1", -5)),
                },
            },
            new EventDef("fac_water_tuesday", "Notes of Tuesday",
                "The {room} reports that the water has now been recycled so many times it has developed a vintage. Staff describe today's as 'confident, with notes of Tuesday and a long finish'. There is, at least, plenty of it.")
            {
                tone = "weird", weight = 7, cooldownHours = 120, cast = { Ev.Room("room", room: "water") },
                auto = { Fx.Res("water", 40) },
            },
            new EventDef("fac_thermostat", "The Thermostat",
                "{h1} and {h2} are at war over the corridor thermostat. It has been changed 61 times today. {dave} has privately informed you that it has not been connected to anything since 1987.")
            {
                tone = "story", weight = 9, cast = { Ev.H("h1"), Ev.H("h2") },
                choices =
                {
                    Ev.Ch("Tell them", "You tell them. A long silence. Both now agree on one thing, which is that they liked you better before.", Fx.Rel("h1", "h2", 12), Fx.Morale(-2)),
                    Ev.Ch("Say nothing", "You say nothing. The war continues and gives two people purpose. {dave} runs a book on it and cuts you in.",
                        Fx.Rel("h1", "h2", -10), Fx.Res("vouchers", 50)),
                    Ev.Ch("Fit a second fake thermostat", "Each now has a dial of their own. Both report the temperature is finally perfect. It has not changed.",
                        Fx.Morale(3), Fx.Rel("h1", "h2", 5)).Cost("scrap", 20),
                },
            },
            new EventDef("fac_lift_stuck", "Please Hold",
                "{h1} is stuck in the lift between Levels 1 and 2. The emergency button plays hold music and a voice saying {h1.his} confinement is important to us. {h1} is fourth in the queue. There is nobody else in the lift.")
            {
                tone = "bad", weight = 8, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Talk {h1} out via the hatch", "{h1} climbs out through the roof hatch like a much younger person and is briefly a hero. A shoulder was pulled. The hold music continues without {h1.him}.",
                        Fx.Xp("h1", 30), Fx.Hurt("h1", 25)),
                    Ev.Ch("Wait for the queue", "Two hours later {h1} reaches the front of the queue and is told to call back during office hours. The doors then open on their own.",
                        Fx.Mood("h1", -10)),
                    Ev.Ch("Have the doors forced", "The doors are crowbarred. {h1} is free and grateful; the lift now stops four inches short of every floor.",
                        Fx.Mood("h1", 5)).Cost("materials", 30),
                },
            },
            new EventDef("fac_pot_plant", "The Pot Plant",
                "The corridor pot plant, which has outlived three directors, has put out a new leaf. Staff gathered to look at it. {dave} notes that it is the most successful long-term project in the facility's history.")
            {
                tone = "good", weight = 7, cooldownHours = 168,
                auto = { Fx.Morale(2) },
            },
            new EventDef("fac_lab_fridge", "Whose Yoghurt Was This",
                "{h1} has eaten a yoghurt from the {room} fridge. It was not a yoghurt. It was labelled 'SAMPLE 14 - DO NOT', and the label stopped there because the last person to handle it also stopped there.")
            {
                tone = "bad", weight = 8, cast = { Ev.H("h1"), Ev.Room("room", room: "genelab") },
                choices =
                {
                    Ev.Ch("Observe for science", "{h1} is monitored for a day. Findings: mild luminescence, a new fondness for the dark, and excellent data.",
                        Fx.Res("data", 50), Fx.Hurt("h1", 60)),
                    Ev.Ch("Straight to bed with a bucket", "{h1} has a quiet afternoon and a loud night, and is fine by morning. Sample 14 is declared lost.",
                        Fx.Hurt("h1", 20), Fx.Mood("h1", -3)),
                    Ev.Ch("Relabel the whole fridge", "Every shelf is relabelled in full sentences, to general relief. {h1} is left to walk it off and reports that colours now have opinions.",
                        Fx.Morale(2), Fx.Mood("h1", -10)),
                },
            },
            new EventDef("fac_time_capsule", "The Time Capsule",
                "Excavation has struck a time capsule buried by Mudford Primary in 1994. Inside: a yo-yo, a cassette, a newspaper and thirty letters from children to 'the people of the future'. {h1} has started reading them out.")
            {
                tone = "story", weight = 6, minDay = 4, once = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Read them all out", "The letters ask whether we have hoverboards yet and whether everyone is nice now. There is a long pause. Then people go back to work with their jaws set.",
                        Fx.Morale(6)),
                    Ev.Ch("Archive it for research", "The capsule is catalogued. The newspaper yields useful pre-war maps; the cassette yields a recorder solo that {dave} calls 'a war crime'.",
                        Fx.Res("data", 50), Fx.Morale(-1)),
                    Ev.Ch("Bury a reply", "Staff bury a reply for whoever comes next. It says 'bring biscuits'. {h1} adds a map to the one vending machine that works.",
                        Fx.Morale(3), Fx.Xp("h1", 20)).Cost("materials", 20),
                },
            },
        };
    }
}
