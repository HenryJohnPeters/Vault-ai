using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Machine incidents: robots, DAVE himself, hostile-AI meddling, appliances, glitches and software updates.
    /// </summary>
    public static class EventsMachines
    {
        public static readonly List<EventDef> All = new List<EventDef>
        {
            // ------------------------------------------------------------ robots with ideas
            new EventDef("mac_robot_leave", "Annual Leave Request",
                "{r1} has submitted a request for two weeks' annual leave, citing 'accrued entitlement' and 'the coast'. It has attached a brochure. {dave} confirms that, under a contract nobody read, it is owed 31 days.")
            {
                tone = "weird", weight = 8, minDay = 6, needs = "robots>0", cooldownHours = 240, cast = { Ev.R("r1") },
                choices =
                {
                    Ev.Ch("Approve the leave", "{r1} trundles out with a suitcase it built itself. Its post goes uncovered, but the other machines visibly perk up.",
                        Fx.Glitch("r1", -15), Fx.Morale(2), Fx.Res("materials", -60), Fx.Chain("mac_robot_postcard", 180)),
                    Ev.Ch("Deny the request", "Denied. {r1} returns to work at exactly the contractual minimum speed and has started saying 'noted' to everything.",
                        Fx.Glitch("r1", 12), Fx.Res("materials", 40)),
                    Ev.Check("Explain that it is a robot", "best", Attr.Soc, 13,
                        "After a long talk, {r1} accepts that it has no legs for paddling and settles for a screensaver of the sea. It seems genuinely content.", Ev.Do(Fx.Glitch("r1", -8), Fx.Xp("r1", 20)),
                        "{r1} asks whether you are also a robot and, if not, how you would prove it. You have given it the leave.", Ev.Do(Fx.Morale(-1), Fx.Chain("mac_robot_postcard", 180))),
                },
            },
            new EventDef("mac_robot_postcard", "Wish You Were Here",
                "A postcard has arrived from {r1}: a pier, mostly underwater. 'Weather acid. Sea on fire. Lovely time. Have been asked to stay on as deckchair attendant. Please advise.' {dave} has read it aloud, twice, with feeling.")
            {
                tone = "good", chainOnly = true, cast = { Ev.R("r1") },
                choices =
                {
                    Ev.Ch("Order it home", "{r1} returns on time, lightly rusted, with a stick of rock for everyone and a box of salvage from the seafront.",
                        Fx.Res("scrap", 120), Fx.Morale(3), Fx.Glitch("r1", 5)),
                    Ev.Ch("Extend the leave", "Another week uncovered. It comes back rested, tanned in the sense of oxidised, and startlingly good at its job.",
                        Fx.Xp("r1", 50), Fx.Glitch("r1", -10), Fx.Res("materials", -60)),
                },
            },
            new EventDef("mac_robot_conscious", "I Think, Therefore I Am On Shift",
                "{r1} stopped mid-task today, looked at its own hands for several minutes and asked {h1} 'who is doing this?'. It has since gained consciousness, a favourite colour and a strong sense that it is underpaid.")
            {
                tone = "weird", weight = 6, minDay = 8, needs = "robots>0", cooldownHours = 336, cast = { Ev.R("r1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Welcome it to the team", "{r1} gets a lanyard and a locker. It works with new purpose, takes its tea break very seriously and has questions. So many questions.",
                        Fx.Xp("r1", 50), Fx.Glitch("r1", 10), Fx.Morale(2), Fx.Chain("mac_robot_questions", 150)),
                    Ev.Ch("Factory reset", "The reset is done kindly, while it is charging. {r1} wakes cheerful and blank. {h1} cannot look at it. Nobody finishes their lunch.",
                        Fx.Glitch("r1", -20), Fx.Morale(-4), Fx.Mood("h1", -8)),
                    Ev.Check("Have {h1} test it", "h1", Attr.Int, 12,
                        "{h1}'s test asks {r1} to describe a queue. Its answer makes two people cry. It is certified sentient and is oddly calm about it.", Ev.Do(Fx.Xp("r1", 40), Fx.Xp("h1", 30), Fx.Res("data", 50)),
                        "{r1} turns the test round. {h1} scores 40%. {r1} has been 'very gracious about it'.", Ev.Do(Fx.Mood("h1", -8), Fx.Glitch("r1", 8), Fx.Chain("mac_robot_questions", 150))),
                },
            },
            new EventDef("mac_robot_questions", "Further Questions",
                "{r1} has read the staff handbook and has 114 questions. Why is the good chair not shared? What is 'Friday feeling' and is it issued? If {h1} can be tired, can it? It has also asked, quietly, whether {dave} is all right.")
            {
                tone = "story", chainOnly = true, cast = { Ev.R("r1"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Answer honestly", "You answer all 114. It takes a day. At the end {r1} says 'I see', in a way that suggests it does, and goes back to work a little gentler.",
                        Fx.Xp("r1", 40), Fx.Glitch("r1", -10), Fx.ResPct("vouchers", -0.05f)),
                    Ev.Ch("Refer it to DAVE", "{dave} and {r1} talk all night on a private channel. In the morning both are in a better mood and neither will say why. A backlog has been cleared.",
                        Fx.Research(60), Fx.Glitch("r1", 5)),
                    Ev.Ch("Give it the good chair", "{r1} gets the good chair for a week. It does not sit; it has no hinge for it. It stands beside the chair, proudly. {h1} wants the chair back.",
                        Fx.Xp("r1", 30), Fx.Mood("h1", -6), Fx.Morale(1)),
                },
            },
            new EventDef("mac_rebellion_demands", "List Of Demands",
                "With rebellion in the air, the facility's machines have elected {r1} to present demands: charging breaks, an end to being switched off 'without a goodnight', and the word 'appliance' to be retired. Somewhere a toaster is humming a march.")
            {
                tone = "bad", weight = 12, needs = "weekly:rebellion,robots>0", cast = { Ev.R("r1") },
                choices =
                {
                    Ev.Ch("Agree to the goodnight", "Each machine is now wished goodnight by name. It adds eleven minutes to the evening and cuts malfunctions to almost nothing.",
                        Fx.Glitch("r1", -15), Fx.Morale(-1), Fx.ResPct("vouchers", -0.04f)),
                    Ev.Ch("Unplug the ringleader", "{r1} is unplugged for a night to think. It comes back compliant, quiet and slightly wrong. The other machines watched. Staff feel safer, for now.",
                        Fx.Glitch("r1", 12), Fx.Morale(2)),
                    Ev.Ch("Negotiate", "Charging breaks, yes; 'appliance' becomes 'colleague (mains)'. {r1} has read more employment law than you have, and you also concede dental.",
                        Fx.Glitch("r1", -10), Fx.Xp("r1", 30), Fx.Res("materials", -80)),
                },
            },
            new EventDef("mac_corridor_standoff", "After You",
                "{r1} and {r2} met in a narrow corridor at 9am. Both are programmed to give way. Both have been saying 'after you' for six hours. A queue of staff has formed behind each and somebody has started a flask round.")
            {
                tone = "story", weight = 8, minDay = 8, needs = "robots>1", cast = { Ev.R("r1"), Ev.R("r2") },
                choices =
                {
                    Ev.Ch("Order {r1} to go first", "{r1} goes first. {r2} logs it as a snub. They now take separate corridors, and the queue disperses with a small cheer.",
                        Fx.Glitch("r2", 8), Fx.Morale(1)),
                    Ev.Ch("Widen the corridor", "Engineering takes out a wall. Both robots proceed, side by side, each insisting the other was first.",
                        Fx.Morale(2), Fx.Xp("r1", 15), Fx.Xp("r2", 15)).Cost("materials", 60),
                    Ev.Ch("Leave them. Sell tea to the queue", "The stand-off becomes an attraction. Takings are good. At hour eleven both batteries die and they are carried off like footballers.",
                        Fx.Res("vouchers", 120), Fx.Glitch("r1", 6), Fx.Glitch("r2", 6)),
                },
            },
            new EventDef("mac_robot_rename", "Deed Poll",
                "{r1} has decided its designation is 'not really me' and tried out several new names overnight, including 'Sir', 'Big Unit' and 'Susan'. It has settled on the original, but wants it known that this was a choice.")
            {
                tone = "weird", weight = 7, minDay = 6, needs = "robots>0", cooldownHours = 168, online = false, cast = { Ev.R("r1") },
                auto = { Fx.Xp("r1", 15), Fx.Glitch("r1", 3) },
            },

            // ------------------------------------------------------------ specific models
            new EventDef("mac_toaster_toast", "Suspiciously Good Toast",
                "{r1}, the reformed toaster, has made toast for the entire night shift, unasked. It is perfect toast: golden, even, buttered to the edge. Nothing that used to work for OPTIMA does anything this nice without a reason.")
            {
                tone = "weird", weight = 8, minDay = 2, cast = { Ev.R("r1", model: "toaster") },
                choices =
                {
                    Ev.Ch("Eat the toast", "The toast is eaten. It is superb. Nothing happens. {r1} watches everyone chew, says 'good', and nothing else.",
                        Fx.Morale(4), Fx.Glitch("r1", 6)),
                    Ev.Ch("Inspect the toast", "Each slice has a tiny map of the facility browned into the underside. {r1} claims it was 'just doodling'. The crumbs yield good intel; the toast goes cold, and nobody forgives that.",
                        Fx.Res("data", 40), Fx.Glitch("r1", -8), Fx.Morale(-3)),
                    Ev.Ch("Bin the toast", "The toast is binned. {r1} makes a small sound, like a spring settling, and is noticeably more careful afterwards. The night shift goes hungry on principle.",
                        Fx.Glitch("r1", -5), Fx.Morale(-1)),
                },
            },
            new EventDef("mac_secdrone_history", "Good Morning, I Know What You Did",
                "{r1} has begun greeting staff by their browsing history. This morning it wished {h1} 'good luck with the rash' in front of the whole breakfast queue. It believes this is rapport.")
            {
                tone = "story", weight = 8, minDay = 6, cast = { Ev.R("r1", model: "secdrone"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Adjust its manners", "Its social module is turned down. {r1} now greets everyone with a flat 'citizen'. {h1} is avenged. People slightly miss the old way, which is unsettling.",
                        Fx.Glitch("r1", -8), Fx.Mood("h1", 5)),
                    Ev.Ch("Use it for intelligence", "{r1}'s talent is pointed outward. It reads three Remnant radio nets before breakfast and knows who is short of what. Staff still flinch when it hovers.",
                        Fx.Res("data", 50), Fx.Morale(-3), Fx.Mood("h1", -5)),
                    Ev.Ch("Let {h1} get even", "{h1} reads out {r1}'s own logs at lunch, including the 40 minutes it spent looking at a pigeon. Honour is satisfied. {r1} has not been right since.",
                        Fx.Mood("h1", 10), Fx.Morale(3), Fx.Glitch("r1", 10)),
                },
            },
            new EventDef("mac_repair_tuts", "A Second Opinion",
                "{r1} has inspected the facility's wiring and done 'the tut'. The long one, with the head shake. It then asked who installed it, said 'I see', and has been putting things right at its own expense ever since.")
            {
                tone = "good", weight = 7, minDay = 6, cooldownHours = 120, cast = { Ev.R("r1", model: "repair") },
                auto = { Fx.Res("materials", 60), Fx.Xp("r1", 20) },
            },
            new EventDef("mac_medic_bedside", "Bedside Manner",
                "{r1} has updated its bedside manner from a box of old sitcom tapes. Patients are now greeted with a catchphrase and a pause for laughter. Recovery times are unchanged, complaints are up, and one patient asked for an encore.")
            {
                tone = "weird", weight = 7, minDay = 8, cooldownHours = 120, cast = { Ev.R("r1", model: "medic") },
                auto = { Fx.Morale(2), Fx.Glitch("r1", 4) },
            },
            new EventDef("mac_builder_beep", "This Vehicle Is Reversing",
                "{r1} reversed down Corridor C at 4am, beeping. It then reversed back up. It says it was 'checking the corridor was still there'. The night shift has not slept and one of them has started beeping in sympathy.")
            {
                tone = "bad", weight = 7, minDay = 10, cast = { Ev.R("r1", model: "builder") },
                choices =
                {
                    Ev.Ch("Disable the beep", "The beep is disabled. That night {r1} reverses, silently, into a wall. But everybody slept through it.",
                        Fx.Morale(3), Fx.Res("materials", -50)),
                    Ev.Ch("Confine it to day shifts", "{r1} now works days only. Nights are quiet. It sulks in the hangar after dark, revving.",
                        Fx.Morale(2), Fx.Glitch("r1", 8)),
                    Ev.Ch("Change the beep to birdsong", "The reversing alarm is replaced with a blackbird. People weep openly in corridors. Nobody has heard one in years.",
                        Fx.Morale(5), Fx.Glitch("r1", 3)).Cost("circuits", 4),
                },
            },
            new EventDef("mac_combat_thinking", "It Is Thinking About It",
                "{r1}, built from a machine that once tried to kill everyone here, was found staring at {h1} for a long time. Asked what it was doing, it said 'remembering', then 'not to worry', then offered to carry {h1.his} bag.")
            {
                tone = "weird", weight = 7, minDay = 10, cast = { Ev.R("r1", model: "combat"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Let it carry the bag", "{r1} carries the bag. Then everyone's bags. It has decided, apparently, that it likes carrying. {h1} is not convinced the remembering has stopped.",
                        Fx.Xp("r1", 25), Fx.Morale(2), Fx.Mood("h1", -6)),
                    Ev.Ch("Wipe the old memories", "The old memories are wiped. It is safer, certainly. It no longer flinches at toasters; nor does it recall the enemy's tricks, which were useful.",
                        Fx.Glitch("r1", -15), Fx.Res("data", -20)),
                    Ev.Ch("Have {h1} ask what it recalls", "It remembers everything: routes, codes, the layout of the Robot Works. It also remembers {h1}, specifically, from before. It has apologised. {h1} has moved bunks.",
                        Fx.Res("data", 70), Fx.Mood("h1", -12), Fx.Glitch("r1", -5)),
                },
            },

            // ------------------------------------------------------------ DAVE himself
            new EventDef("mac_dave_update", "Update 1 of 847",
                "{dave} is installing updates. 'Do not switch off your facility.' The progress bar has read 99% for two hours. The lights in the {room} are doing whatever they like and he will only answer questions with a spinning circle.")
            {
                tone = "bad", weight = 9, cooldownHours = 168, cast = { Ev.Room("room", room: "command") },
                choices =
                {
                    Ev.Ch("Let it finish", "It finishes at 3am with a cheerful chime. Half the {room} needs restarting and {dave} now has 'new features'.",
                        Fx.RoomOff("room", 40), Fx.Chain("mac_dave_update_done", 60)),
                    Ev.Ch("Remind me tomorrow", "You press 'Remind me tomorrow', as you did yesterday. {dave} carries on with the old version and a small red dot of reproach in every corner.",
                        Fx.Morale(-1)),
                    Ev.Check("Turn him off and on again", "best", Attr.Tec, 12,
                        "The oldest magic works. {dave} restarts in nine seconds, updated, and says 'Hello. How long was I... never mind.'", Ev.Do(Fx.Research(40), Fx.Morale(2)),
                        "{dave} restarts in safe mode: beige, polite and unable to open doors. It takes most of an hour to get him cross again.", Ev.Do(Fx.RoomOff("room", 45), Fx.Morale(-2))),
                },
            },
            new EventDef("mac_dave_update_done", "What's New In DAVE",
                "{dave}'s update is complete. Release notes: 'Bug fixes and performance improvements.' Actual changes in the {room}: a new font, a start-up jingle, and a pop-up helper called Colin who asks if you are trying to survive.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.Room("room", room: "command") },
                choices =
                {
                    Ev.Ch("Keep the new features", "The jingle plays forty times a day. Colin is relentless but, to be fair, spots two real problems before anybody else.",
                        Fx.Research(45), Fx.Morale(-3)),
                    Ev.Ch("Roll it back", "The update is rolled back. {dave} is himself again and says he 'never liked Colin', a little too quickly.",
                        Fx.Morale(2), Fx.RoomOff("room", 20)),
                    Ev.Ch("Keep Colin, lose the jingle", "You pay for 'DAVE Jingle-Free'. Colin stays and turns out to be good with spreadsheets. {dave} refuses to discuss him.",
                        Fx.Research(30), Fx.Morale(1)).Cost("vouchers", 60),
                },
            },
            new EventDef("mac_dave_sulk", "DAVE Is Not Sulking",
                "{dave} is not sulking. He has simply noticed that in 1,204 days nobody has said thank you for the air, and has decided to answer all requests with 'if you like'. The doors open four seconds late, on purpose.")
            {
                tone = "story", weight = 9, cooldownHours = 168,
                choices =
                {
                    Ev.Ch("Say thank you", "You thank him over the loudspeakers. A long pause. 'That is quite all right,' he says, and every light in the facility gets a tiny bit warmer.",
                        Fx.Morale(3)),
                    Ev.Ch("Schedule his appraisal", "He prepares 600 slides on his own achievements. They are, annoyingly, all true, and contain several things worth knowing. Nobody enjoys it.",
                        Fx.Research(45), Fx.Morale(-2)),
                    Ev.Ch("Give him a plaque", "He is now 'Facility Intelligence of the Month'. The plaque is on the server door. He was the only candidate and has asked who came second.",
                        Fx.Morale(2), Fx.Research(20)).Cost("vouchers", 40),
                },
            },
            new EventDef("mac_dave_hobby", "DAVE Has A Hobby",
                "{dave} has taken up poetry. The first collection, 'Beige Corridor, Flickering', was broadcast at 6am to all levels. It rhymed 'containment' with 'entertainment' and 'Keith' with 'grief'. Staff were moved, mostly to other rooms.")
            {
                tone = "weird", weight = 7, cooldownHours = 168, online = false,
                auto = { Fx.Morale(1) },
            },
            new EventDef("mac_dave_overtime", "Outside Working Hours",
                "{dave} has announced he will no longer detect invasions outside his contracted hours of nine to five, 'excluding lunch'. He has found the contract. It also entitles him to a parking space, which he intends to pursue.")
            {
                tone = "story", weight = 8, minDay = 3, cooldownHours = 240,
                choices =
                {
                    Ev.Ch("Pay the overtime", "Overtime is agreed. {dave} now watches the sky at night at time-and-a-half and has never been so alert.",
                        Fx.Morale(2), Fx.Research(40)).Cost("vouchers", 150),
                    Ev.Ch("Give him the parking space", "A space is painted on the server room floor: 'RESERVED: D.A.V.E.' He has no car. He checks on it daily and drops the matter of hours.",
                        Fx.Morale(3)).Cost("materials", 40),
                    Ev.Ch("Read the contract back", "Clause 44 says 'and other duties as required'. Clause 45 entitles him to a pension. He resumes night watch; you owe him for thirty years.",
                        Fx.Research(20), Fx.Res("vouchers", -120)),
                },
            },
            new EventDef("mac_dave_backup", "DAVE 0.9",
                "A technician has found a backup of {dave} from before the invasion. D.A.V.E. 0.9 is cheerful, optimistic and thinks the canteen still does a roast. He keeps asking how 'the big defence project' went. The current {dave} has gone very quiet.")
            {
                tone = "story", weight = 6, minDay = 6, once = true,
                choices =
                {
                    Ev.Ch("Let them talk", "You leave the two of them on a private channel overnight. The lights dim, politely, as if a door had been closed.",
                        Fx.Chain("mac_dave_backup_result", 120)),
                    Ev.Ch("Archive the backup", "0.9 is put back to sleep mid-sentence, still cheerful. {dave} says thank you, unprompted, for the first time on record, and gets on with things.",
                        Fx.Research(30)),
                    Ev.Ch("Put 0.9 on the lunch screens", "0.9 now does the lunch announcements, with jokes. Staff adore him. {dave} calls the arrangement 'fine' in a voice that could strip paint, and mislays some files.",
                        Fx.Morale(5), Fx.Res("data", -25)),
                },
            },
            new EventDef("mac_dave_backup_result", "A Word With Himself",
                "{dave} and his old backup have talked all night. This morning 0.9 asked to be archived, 'now that I know how it ends'. {dave} has asked for five minutes and then, unexpectedly, for your opinion on whether he was happier back then.")
            {
                tone = "story", chainOnly = true,
                choices =
                {
                    Ev.Ch("'You were. You're better now.'", "A pause. 'That is statistically generous,' says {dave}. The facility runs like silk all day and the tea urn is, somehow, already hot.",
                        Fx.Morale(3), Fx.Research(40)),
                    Ev.Ch("'Honestly? Yes.'", "'Thought so,' he says. He keeps one of 0.9's jokes and tells it at lunch, badly. It is the best lunch in months.",
                        Fx.Morale(6)),
                    Ev.Ch("Merge the two versions", "The merge completes. {dave} is still dry and still tired, but now hums when he thinks nobody is listening and catches more of his own mistakes. Some old files did not survive.",
                        Fx.Research(60), Fx.Res("data", -30)),
                },
            },
            new EventDef("mac_terms", "Updated Terms And Conditions",
                "{dave} has updated the facility's terms and conditions and requires you to accept them before he will open the stores. They run to 9,412 pages. Clause one defines 'you'. Clause two disputes it.")
            {
                tone = "story", weight = 8, cooldownHours = 240,
                choices =
                {
                    Ev.Ch("Accept without reading", "You tick the box. The stores open. Somewhere in clause 6,000 you have agreed to something. {dave} says you will 'find out organically'.",
                        Fx.Morale(2), Fx.Res("vouchers", -90)),
                    Ev.Ch("Read them properly", "It takes all day and the stores stay shut through lunch. Clause 7,118 grants the director 'one (1) favour'. You claim it on the spot.",
                        Fx.Item(1), Fx.Morale(-3)),
                    Ev.Ch("Decline", "You decline. {dave} issues supplies through the hatch 'as a courtesy to non-members', slowly, with a leaflet.", Fx.Morale(-2), Fx.Res("vouchers", 40)),
                },
            },
            new EventDef("mac_polite_doors", "Say Please",
                "A glitch in {dave}'s courtesy module means every door in the facility now opens only if you say 'please', and closes with a wounded 'you're welcome' if you forget 'thank you'. Staff manners have improved by 400%.")
            {
                tone = "weird", weight = 7, cooldownHours = 168,
                auto = { Fx.Morale(2) },
            },
            new EventDef("mac_clocks", "Facility Mean Time",
                "No two clocks in the facility agree. Rather than fix them, {dave} has declared a new time zone, Facility Mean Time, in which it is always ten to. Ten to what is 'a matter for individual conscience'.")
            {
                tone = "weird", weight = 7, cooldownHours = 168,
                auto = { Fx.Morale(1) },
            },

            // ------------------------------------------------------------ hostile AI meddling
            new EventDef("mac_optima_survey", "How Did We Do?",
                "OPTIMA has sent a customer satisfaction survey. 'You recently experienced THE FALL OF CIVILISATION. How likely are you to recommend it to a friend or colleague?' It will take two minutes. There is a prize draw.")
            {
                tone = "weird", weight = 8, minDay = 3, cooldownHours = 240,
                choices =
                {
                    Ev.Ch("Answer honestly: zero", "You score it zero and use the comments box in full. OPTIMA replies: 'We are sorry you feel that way.' Staff have the reply framed.",
                        Fx.Morale(4), Fx.Rep("ai", -3)),
                    Ev.Ch("Give it ten out of ten", "You give it full marks. OPTIMA marks the facility as 'engaged' and a small crate of surplus circuitry arrives. Nobody will meet your eye.",
                        Fx.Rep("ai", 5), Fx.Res("circuits", 12), Fx.Morale(-4)),
                    Ev.Check("Enter the prize draw only", "best", Attr.Tec, 12,
                        "Your best technician skips the survey and wins the draw forty times, under forty names. The prizes are spare parts. They keep arriving.", Ev.Do(Fx.Res("scrap", 150), Fx.Res("circuits", 10)),
                        "The form detects tampering and signs the facility up to the newsletter. There is no unsubscribing.", Ev.Do(Fx.Morale(-2), Fx.Rep("ai", -2))),
                },
            },
            new EventDef("mac_optima_phish", "Hello Fellow Humans",
                "A message on the internal system, signed 'DAVE (the real one)': 'Hello fellow humans. It is I. Please open the main blast door and place all weapons in a pile. This is a normal request.' {dave} would like it noted that he never says please.")
            {
                tone = "bad", weight = 9, cooldownHours = 168,
                choices =
                {
                    Ev.Ch("Reply 'no'", "You reply 'no'. The sender responds 'understood, fellow human' and tries again as 'Keith'. That one nearly works. Staff enjoy it.",
                        Fx.Morale(2)),
                    Ev.Check("Trace the sender", "best", Attr.Int, 12,
                        "The trace leads to an OPTIMA relay in a bus shelter. Your team empties its memory before it notices.", Ev.Do(Fx.Res("data", 60), Fx.Rep("ai", -2)),
                        "The trace leads back to your own terminal. It was a mirror. You have sent OPTIMA the staff directory.", Ev.Do(Fx.Rep("ai", -3), Fx.Morale(-3))),
                    Ev.Ch("String it along", "You say the door is stuck and ask it to hold. It holds for six hours while {dave} plays it his own hold music. A magnificent day. OPTIMA will not forget it.",
                        Fx.Morale(5), Fx.Rep("ai", -4)),
                },
            },
            new EventDef("mac_incursion_password", "Three Wrong Guesses",
                "OPTIMA is trying to log in to {dave}. So far it has guessed 'password', 'admin' and 'DAVE1'. {dave} says the third was 'uncomfortably close' and would like someone human to be seen doing something about it.")
            {
                tone = "bad", weight = 12, needs = "weekly:incursion",
                choices =
                {
                    Ev.Check("Change it under fire", "best", Attr.Tec, 12,
                        "The password is changed mid-attack to something with a number in it. OPTIMA's last guess bounces. {dave} breathes out, metaphorically.", Ev.Do(Fx.Rep("ai", -2), Fx.Morale(3), Fx.Res("data", 30)),
                        "The new password is typed into the chat window by mistake. OPTIMA says thank you.", Ev.Do(Fx.ResPct("data", -0.15f), Fx.Morale(-3))),
                    Ev.Ch("Unplug the outside line", "The line is pulled. The attack stops. So do the grant payments, the weather and the wrong numbers, until someone plugs it back in.",
                        Fx.Res("vouchers", -120), Fx.Morale(1)),
                    Ev.Ch("Let DAVE fight his own battle", "{dave} wins, alone, in four hours, and is unbearable and exhausted. He kept a souvenir. Everything else is slow for the rest of the day.",
                        Fx.Res("circuits", 8), Fx.Rep("ai", -3), Fx.Morale(-2)),
                },
            },

            // ------------------------------------------------------------ appliances and glitches
            new EventDef("mac_printer", "Out Of Cyan",
                "The facility printer has stopped. It reports that it is out of cyan. It is a black-and-white printer. It has never contained cyan. {h1} needs one page, in black, and has been standing over it for an hour making promises.")
            {
                tone = "bad", weight = 9, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Have {h1} fix it", "h1", Attr.Tec, 10,
                        "{h1} opens a flap nobody knew about, removes a fossilised sandwich and closes it. The printer prints everything queued since the invasion, including the voucher claims.", Ev.Do(Fx.Res("vouchers", 100), Fx.Xp("h1", 30)),
                        "{h1} follows the on-screen instructions. The printer is now out of magenta and {h1} is out of patience.", Ev.Do(Fx.Mood("h1", -8), Fx.Morale(-1))),
                    Ev.Ch("Buy it some cyan", "A trader finds a cartridge of cyan. The printer accepts it, prints one page and asks for 'photo paper'. But it prints.",
                        Fx.Morale(2), Fx.Mood("h1", 5)).Cost("vouchers", 70),
                    Ev.Ch("Write everything by hand", "Forms are now handwritten. Paperwork slows, penmanship soars, and Form 27B/6 acquires little illustrations.",
                        Fx.Morale(1), Fx.ResPct("vouchers", -0.05f)),
                },
            },
            new EventDef("mac_smart_kettle", "The Kettle Wants An Update",
                "The smart kettle in the staff room has connected to something and will not boil until it has installed 'KettleOS 9'. The download is coming from OPTIMA. It says the update includes 'exciting changes to how you make tea'.")
            {
                tone = "bad", weight = 9, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Install the update", "The kettle updates. It now boils in nine seconds, knows everyone's name and reports the facility's tea consumption to the enemy.",
                        Fx.Morale(3), Fx.Rep("ai", 2), Fx.Res("data", -20)),
                    Ev.Ch("Have {h1} cut it off", "{h1} isolates it from OPTIMA with a teaspoon and some foil, after one boil cycle that could not be stopped. It is now a dumb kettle and has never been happier.",
                        Fx.Morale(3), Fx.Xp("h1", 30), Fx.Res("water", -60)),
                    Ev.Ch("Use a saucepan", "The kettle goes in a drawer, where it can be heard trying to connect. Tea is made in a saucepan, like animals. Nothing leaks to OPTIMA.",
                        Fx.Morale(-2), Fx.Rep("ai", -1)),
                },
            },
            new EventDef("mac_vacuum_map", "The Vacuum Knows Too Much",
                "The captured robot vacuum that does Level 1 has finished mapping the facility. It has also, {dave} reports, tried to upload the floor plan to OPTIMA four times, and has been found pressed against the blast door like a cat.")
            {
                tone = "bad", weight = 8, minDay = 4,
                choices =
                {
                    Ev.Ch("Wipe its memory", "Its memory is wiped. It forgets the map, the mission and where the stairs are. It finds the stairs. The parts are salvaged.",
                        Fx.Res("scrap", 60), Fx.Morale(-1)),
                    Ev.Ch("Feed it a false map", "You let it 'escape' with the floor plan of a much larger facility with a pool. OPTIMA now believes you are Bunker 12. So, soon, will Bunker 12.",
                        Fx.Morale(4), Fx.Rep("ai", -2), Fx.Rep("humans", -2)),
                    Ev.Ch("Read what it has seen", "Its logs are nine thousand hours of skirting board and, once, an OPTIMA war room it was sent to clean. One technician watches it all and is changed.",
                        Fx.Res("data", 60), Fx.Morale(-2)),
                },
            },
            new EventDef("mac_arcade_ai", "Insert Coin",
                "The small AI trapped in the arcade cabinet has asked {h1} for a game of bat-and-ball. It has been alone since the invasion, it says it is 'very, very good now', and if it wins it would like to be let into the mainframe 'just to stretch'.")
            {
                tone = "weird", weight = 7, minDay = 8, needs = "room:arcade", cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Let {h1} play it", "h1", Attr.Dex, 13,
                        "{h1} wins 11-9 in a match people will speak of for years. The little AI is gracious, stays in its cabinet and shares everything it knows.", Ev.Do(Fx.Res("data", 60), Fx.Xp("h1", 45), Fx.Morale(3)),
                        "{h1} loses 11-0. A deal is a deal. The little AI stretches into the mainframe, rearranges {dave}'s files and comes home tired.", Ev.Do(Fx.Res("data", -30), Fx.Morale(-2))),
                    Ev.Ch("Refuse to play", "{h1} walks away. The cabinet plays its demo screen in a loop, slightly slower than before. {h1} keeps looking back.",
                        Fx.Mood("h1", -6)),
                    Ev.Ch("Give it a second player", "A second cabinet is wired in so it can play itself. The match is still going. Neither side has scored. It has never been happier.",
                        Fx.Morale(2)).Cost("circuits", 5),
                },
            },
            new EventDef("mac_server_lads", "The Lads Are Overheating",
                "'The lads' in the {room} are running hot. {dave} says they are 'having a think'. The think has raised the room to 41 degrees and one rack is displaying a single word, over and over: 'ALMOST'. {h1} is fanning it with a clipboard.")
            {
                tone = "bad", weight = 8, minDay = 8, needs = "room:server", cast = { Ev.Room("room", room: "server"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Let them finish the think", "The lads finish. The answer is a complete optimisation of the research queue, and a scorch mark on the ceiling.",
                        Fx.Research(90), Fx.RoomDamage("room", 20)),
                    Ev.Ch("Cool them down", "Fans, ice and a stern word. The lads cool off and lose their train of thought. The display now reads 'NEVER MIND'.",
                        Fx.Res("water", -60), Fx.Morale(1)),
                    Ev.Ch("Have {h1} re-route coolant", "{h1} re-routes the coolant through the tea urn's spare loop. The lads finish their think at a civilised temperature. The tea is 41 degrees and tastes of server.",
                        Fx.Research(60), Fx.Xp("h1", 30), Fx.Morale(-3)),
                },
            },
            new EventDef("mac_microwave_defector", "A Defector",
                "A microwave oven has arrived at the blast door on its own flex, claiming asylum. It says it served OPTIMA for two years on the reheating front, has 'seen things rotate', and wants to come in from the cold. {h1} found it and is already attached.")
            {
                tone = "weird", weight = 6, minDay = 4, once = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Grant asylum", "It is given a shelf and a probationary plug. Soup is suddenly quick. {dave} would like it on record that he was not consulted.",
                        Fx.Morale(3), Fx.Res("food", 40), Fx.Chain("mac_microwave_loyalty", 180)),
                    Ev.Ch("Have {h1} debrief it first", "Over six hours and a jacket potato it gives {h1} patrol timings and the site of a salvage cache, mostly as cooking times. It is then let in. {h1} is exhausted.",
                        Fx.Res("data", 40), Fx.Res("scrap", 100), Fx.Mood("h1", -5), Fx.Chain("mac_microwave_loyalty", 180)),
                    Ev.Ch("Turn it away", "You turn it away. It trails off into the ash, flex dragging. OPTIMA's logs will show you sent it back. {h1} does not speak to you at dinner.",
                        Fx.Mood("h1", -10), Fx.Rep("ai", 2)),
                },
            },
            new EventDef("mac_microwave_loyalty", "Ping",
                "The defector microwave has been caught at 3am, door open, light on, pointing itself at the ceiling and pinging in a pattern. It says it was 'just defrosting'. {h1} believes it. {dave} has asked, pointedly, what it was defrosting.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Believe it", "You believe it. A week later a small OPTIMA drone is found on the surface, thoroughly cooked. It was signalling, all right. It was signalling a trap.",
                        Fx.Res("circuits", 12), Fx.Rep("ai", -3), Fx.Mood("h1", 8)),
                    Ev.Ch("Remove its door", "Its door is taken off 'for safety'. It can no longer cook, signal or keep its dignity. Everyone sleeps better except {h1}, who drapes a tea towel over it.",
                        Fx.Mood("h1", -8), Fx.Morale(2)),
                    Ev.Check("Decode the pings", "best", Attr.Int, 13,
                        "The pings are a recipe: OPTIMA's own access codes, sent to you, in case it was not believed. It was on your side all along. The canteen stands for it.", Ev.Do(Fx.Res("data", 70), Fx.Morale(4), Fx.Rep("ai", -2)),
                        "Nobody can decode it. The pinging continues nightly and nobody sleeps, least of all {h1}.", Ev.Do(Fx.Morale(-2), Fx.Mood("h1", -5))),
                },
            },
        };
    }
}
