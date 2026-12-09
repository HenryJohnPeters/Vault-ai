using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Staff incidents: Keith, rivalries, friendships, romance, mentoring, traits, complaints, clones, recruits and HR.
    /// Pronoun placeholders are only ever followed by past-tense or modal verbs so that "they" reads correctly too.
    /// </summary>
    public static class EventsPeople
    {
        public static readonly List<EventDef> All = new List<EventDef>
        {
            // ------------------------------------------------------------ Keith
            new EventDef("ppl_keith_second_sun", "Keith Has Invented A Second Sun",
                "{keith} was asked to change a bulb in the storeroom. There is now a second sun in the storeroom. It is the size of a grapefruit, it is very much on, and {keith} would like to know where the old bulb goes.")
            {
                tone = "weird", weight = 6, minDay = 4, once = true, cast = { Ev.Keith() },
                choices =
                {
                    Ev.Ch("Study it", "Scientists observe it through welding masks. The data is priceless. {keith}, who stood closest, now glows gently and is thrilled.",
                        Fx.Res("data", 70), Fx.Trait("keith", "glows"), Fx.Chain("ppl_keith_sun_sets", 180)),
                    Ev.Check("Switch it off", "best", Attr.Tec, 13,
                        "Your best engineer finds the switch. It was the light switch. The sun goes out. {keith} is asked to step away from all bulbs.", Ev.Do(Fx.Xp("keith", 20), Fx.Morale(3)),
                        "The switch turns it up. The storeroom is now a beach and several shelves are a puddle.", Ev.Do(Fx.ResPct("materials", -0.10f), Fx.Chain("ppl_keith_sun_sets", 120))),
                    Ev.Ch("Dry the washing by it", "The washing is dry in four seconds. So is the washing line. Staff sunbathe in shifts and morale is tropical.",
                        Fx.Morale(6), Fx.Res("water", -60), Fx.Chain("ppl_keith_sun_sets", 180)),
                },
            },
            new EventDef("ppl_keith_sun_sets", "Sunset in the Storeroom",
                "{keith}'s second sun is going down. It has shrunk to a marble and started to hum, and {dave} says it will either wink out quietly or 'do something memorable'. {keith} has named it Little Keith.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.Keith() },
                choices =
                {
                    Ev.Ch("Let it set", "It sets with a small 'pop' and leaves a perfect glass bead. {keith} keeps it in a pocket. It is still warm, always.",
                        Fx.Mood("keith", 10), Fx.Memory("keith", "Invented a second sun. Kept the bead.")),
                    Ev.Ch("Bottle it for the reactor", "It is coaxed into a flask and fed to the reactor, which burps and runs hot for hours. {keith} is inconsolable until someone finds {keith.him} a new bulb.",
                        Fx.Research(60), Fx.Mood("keith", -10)),
                    Ev.Ch("Ask Keith to do it again", "{keith} changes another bulb, behind lead, under supervision. It becomes a changed bulb. Science weeps, takes notes anyway and treats one burnt thumb.",
                        Fx.Res("data", 30), Fx.Xp("keith", 30), Fx.Hurt("keith", 20)),
                },
            },
            new EventDef("ppl_keith_button", "Keith Has Pressed A Button",
                "{keith} has pressed a button. It was under a cover, behind a sign, inside a locked box. Nobody knows what it did. Somewhere deep in the facility, something large has started to turn.")
            {
                tone = "bad", weight = 10, cast = { Ev.Keith() },
                choices =
                {
                    Ev.Ch("Have Keith press it again", "{keith} presses it again. The turning stops, a hatch opens on a pallet of forgotten supplies, and the canteen is now on a slight slope. {keith} takes a bow.",
                        Fx.Res("materials", 100), Fx.Mood("keith", 8), Fx.Morale(-3)),
                    Ev.Ch("Find out what it does", "Three hours with the manuals reveal that the button rotates the car park. The car park is rubble. It rotates beautifully.",
                        Fx.Res("data", 25)),
                    Ev.Ch("Remove the button", "The button is removed and locked in your desk. Staff relax. {keith} looks at the drawer the way a dog looks at a closed door.",
                        Fx.Mood("keith", -10), Fx.Morale(2)),
                },
            },
            new EventDef("ppl_keith_deputy", "Deputy Director Keith",
                "A clerical error by {dave} ('I will not be discussing it') has made {keith} Deputy Director. {keith} has a lanyard, a swivel chair and, as of nine minutes ago, opinions on strategy.")
            {
                tone = "weird", weight = 6, minDay = 5, once = true, cast = { Ev.Keith() },
                choices =
                {
                    Ev.Ch("Let Keith have the day", "{keith} is Deputy Director until further notice. {keith.He} asked where the big buttons are kept, and has been told 'nowhere'.",
                        Fx.Mood("keith", 12), Fx.Chain("ppl_keith_decree", 120)),
                    Ev.Ch("Correct the error", "The error is corrected with Form 27B/6 in triplicate. {keith} hands back the lanyard like a flag at a funeral. Staff breathe out.",
                        Fx.Mood("keith", -12), Fx.Morale(2)),
                    Ev.Ch("Promote Keith sideways", "{keith} is made Director of Special Projects: a title, a desk and no connection to anything. {keith.He} could not be happier. The desk was not cheap.",
                        Fx.Mood("keith", 8)).Cost("vouchers", 60),
                },
            },
            new EventDef("ppl_keith_decree", "The First Decree",
                "Deputy Director {keith} has issued a decree. From today every door is to be propped open 'so they don't get tired', and Wednesday is cancelled. Half the staff think it is a joke. The other half have propped the doors.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.Keith() },
                choices =
                {
                    Ev.Ch("Uphold the decree", "The doors are propped. The facility is draughty and oddly sociable. Wednesday is skipped, along with Wednesday's vouchers. Nobody misses it.",
                        Fx.Morale(5), Fx.Res("vouchers", -100)),
                    Ev.Ch("Quietly overrule Keith", "You close the doors behind {keith.him}, one by one, all day. {keith} assumes they got their rest and feels vindicated. Staff feel the draught of authority.",
                        Fx.Mood("keith", 4), Fx.Morale(-1)),
                    Ev.Check("Ask Keith to explain", "keith", Attr.Soc, 13,
                        "{keith} explains that tired doors stick, and sticking doors trap people. Engineering checks. The hinges were about to go. Nobody says anything.", Ev.Do(Fx.Xp("keith", 50), Fx.Morale(3), Fx.Res("materials", 40)),
                        "{keith} explains for forty minutes. Three more people now believe the doors are tired.", Ev.Do(Fx.Morale(-2))),
                },
            },
            new EventDef("ppl_keith_idea", "Keith Has Had An Idea",
                "{keith} has had an idea. It is written on a napkin and the napkin is being passed round in silence. It involves the water tanks, forty metres of hose and the phrase 'what's the worst that could happen', underlined.")
            {
                tone = "story", weight = 9, cast = { Ev.Keith() },
                choices =
                {
                    Ev.Check("Have the maths checked", "best", Attr.Int, 11,
                        "Checked, corrected and built by adults, the idea works: a gravity-fed tap on every level. {keith} tells everyone the napkin was 'mostly there'.", Ev.Do(Fx.Res("water", 150), Fx.Xp("keith", 30)),
                        "The maths was checked on the same napkin. The worst that could happen has now been established.", Ev.Do(Fx.ResPct("water", -0.15f), Fx.Morale(-2))),
                    Ev.Ch("Let Keith build it", "{keith} builds it alone. It is not what was on the napkin. It is, somehow, a working fountain in the corridor. People throw coins in.",
                        Fx.Morale(4), Fx.Res("water", -80), Fx.Res("vouchers", 40)),
                    Ev.Ch("Frame the napkin", "The napkin is framed and hung up as a warning. {keith} thinks it is an award.", Fx.Mood("keith", 6)),
                },
            },

            // ------------------------------------------------------------ rivalries, friendships, romance
            new EventDef("ppl_rivalry_start", "The Mug",
                "{h1} and {h2} both claim the mug with the cartoon owl on it. It began with notes. It is now a full rivalry, with rival notes, a rival rota and rival owls on the whiteboard. Work near the kettle has stopped.")
            {
                tone = "story", weight = 10, cast = { Ev.H("h1"), Ev.H("h2") },
                choices =
                {
                    Ev.Check("Mediate", "best", Attr.Soc, 11,
                        "Mediation concludes that the owl mug belongs to the facility. They are united at last, in resentment of you.", Ev.Do(Fx.Rel("h1", "h2", 15), Fx.Morale(1)),
                        "Mediation uncovers a second grievance, concerning a stapler. This will run and run.", Ev.Do(Fx.Rel("h1", "h2", -10), Fx.Chain("ppl_rivalry_escalates", 120))),
                    Ev.Ch("Let them sort it out", "You let nature take its course. Nature, it turns out, is petty.",
                        Fx.Rel("h1", "h2", -12), Fx.Chain("ppl_rivalry_escalates", 90)),
                    Ev.Ch("Confiscate the mug", "The mug goes in your desk. Both now drink from jam jars with terrible dignity and work twice as hard to spite you.",
                        Fx.Mood("h1", -6), Fx.Mood("h2", -6), Fx.Research(30)),
                },
            },
            new EventDef("ppl_rivalry_escalates", "The Mug: Escalation",
                "The feud between {h1} and {h2} has spread. The facility has split into two teams, with badges. Nobody remembers the mug. There is talk of settling it 'the old way', which turns out to mean a sack race.")
            {
                tone = "story", chainOnly = true, cast = { Ev.H("h1"), Ev.H("h2") },
                choices =
                {
                    Ev.Ch("Hold the sack race", "Corridor B hosts the first annual sack race. {h1} wins by a nose. {h2} turns an ankle and demands a rematch. Everyone else has the best day since the invasion.",
                        Fx.Morale(6), Fx.Rel("h1", "h2", 8), Fx.Hurt("h2", 20)),
                    Ev.Ch("Channel it into output", "Each team is told the other is ahead. Output leaps. So does the bitterness.",
                        Fx.Res("materials", 100), Fx.Res("food", 80), Fx.Rel("h1", "h2", -15), Fx.Morale(-2)),
                    Ev.Ch("Smash the mug", "You smash the owl mug in front of both teams. Silence. Then {h1} and {h2} are seen sweeping up together, speaking quietly of what they have lost.",
                        Fx.Rel("h1", "h2", 25), Fx.Morale(-3)),
                },
            },
            new EventDef("ppl_tea_friendship", "Two Sugars",
                "{h1} has started making {h2} a cup of tea without being asked, and getting it right. In a sealed bunker at the end of the world, this is the highest form of friendship on offer.")
            {
                tone = "good", weight = 9, cooldownHours = 96, cast = { Ev.H("h1"), Ev.H("h2") },
                auto = { Fx.Rel("h1", "h2", 15), Fx.Mood("h1", 4), Fx.Mood("h2", 4) },
            },
            new EventDef("ppl_romance_rota", "Rota Irregularities",
                "{dave} has flagged that {h1} and {h2} have swapped onto the same shift eleven times running, and that their 'stock checks' of the supply cupboard average forty minutes. The cupboard contains four mops.")
            {
                tone = "good", weight = 7, minDay = 3, cooldownHours = 168, cast = { Ev.H("h1"), Ev.H("h2") },
                choices =
                {
                    Ev.Ch("Wish them well", "You tell {dave} to stop flagging it. He files it under 'Human Nonsense, Pleasant'. The stock checks get longer and the mops are left in peace.",
                        Fx.Romance("h1", "h2"), Fx.Rel("h1", "h2", 20), Fx.Res("materials", -40)),
                    Ev.Ch("Issue Form 27B/6 (Relationships)", "They complete the form together, in triplicate, giggling. It is the most romantic thing either has ever done. HR is satisfied and collects the filing fee.",
                        Fx.Romance("h1", "h2"), Fx.Res("vouchers", 60), Fx.Mood("h1", -4), Fx.Mood("h2", -4)),
                    Ev.Ch("Separate the shifts", "They are moved to opposite shifts. Productivity improves; the supply cupboard has never been so thoroughly resented.",
                        Fx.Mood("h1", -8), Fx.Mood("h2", -8), Fx.Res("materials", 60)),
                },
            },
            new EventDef("ppl_mentor", "Under The Wing",
                "{h1}, formerly a {h1.job}, has decided that {h2} 'has potential' and begun mentoring {h2.him} without warning. So far the lessons are: how to look busy, where the good chair is, and one actually useful thing.")
            {
                tone = "good", weight = 9, cast = { Ev.H("h1"), Ev.H("h2") },
                choices =
                {
                    Ev.Ch("Make it official", "A formal apprenticeship, with paid study leave. {h2} learns fast. {h1} has started saying 'in my day' about last Tuesday.",
                        Fx.Xp("h2", 45), Fx.Rel("h1", "h2", 15), Fx.Mood("h1", 5)).Cost("vouchers", 60),
                    Ev.Ch("Have {h1} teach a class", "{h1} holds an evening class and half the facility attends. Forty minutes are on the good chair. There is now a queue for the good chair, but the useful thing spreads.",
                        Fx.Xp("h1", 30), Fx.Xp("h2", 20), Fx.Morale(-1)),
                    Ev.Ch("Leave them to it", "You leave them to it. {h2} picks up the useful thing and all of {h1}'s bad habits.", Fx.Xp("h2", 25), Fx.Rel("h1", "h2", 8)),
                },
            },
            new EventDef("ppl_optimist_pessimist", "Glass Half Something",
                "{h1} (relentless optimist) and {h2} (seasoned pessimist) are on the same shift. {h1} says the invasion has 'really brought people together'. {h2} has asked to be transferred to the reactor core.")
            {
                tone = "story", weight = 8, cast = { Ev.H("h1", trait: "optimist"), Ev.H("h2", trait: "pessimist") },
                choices =
                {
                    Ev.Ch("Keep them together", "By Friday {h2} has smiled once, by accident, and {h1} has described something as 'a bit much'. Both deny it.",
                        Fx.Rel("h1", "h2", 18), Fx.Mood("h2", -5), Fx.Mood("h1", -3)),
                    Ev.Ch("Separate them", "{h2} gets a quiet corner. {h1} gets a new audience. The new audience would like a word.", Fx.Mood("h2", 8), Fx.Morale(-2)),
                    Ev.Ch("Make them write a newsletter", "The first staff newsletter is the most balanced document ever produced: every headline ends '(or not)'. People love it. The authors are not speaking.",
                        Fx.Morale(4), Fx.Rel("h1", "h2", -8)),
                },
            },
            new EventDef("ppl_whistler", "The Same Four Bars",
                "{h1} has whistled the same four bars of something for nine days. Nobody can place the tune. {h2} says that if it is not identified or stopped by Friday, {h2.he} will 'do a thing'.")
            {
                tone = "story", weight = 8, cast = { Ev.H("h1", trait: "whistler"), Ev.H("h2") },
                choices =
                {
                    Ev.Ch("Ask {h1} to stop", "{h1} stops whistling and starts humming it instead, which is technically compliance.", Fx.Mood("h1", -8), Fx.Mood("h2", 4)),
                    Ev.Ch("Identify the tune", "It takes the whole facility a day. It is the old hold music from the gas board. The relief is indescribable. {h1} and {h2} whistle the ending together.",
                        Fx.Morale(3), Fx.Rel("h1", "h2", 15), Fx.ResPct("materials", -0.05f)),
                    Ev.Ch("Issue earplugs", "Earplugs are issued. Peace reigns. Two safety announcements are missed, with consequences for a shelf.",
                        Fx.Mood("h2", 6), Fx.Res("materials", -40)),
                },
            },

            // ------------------------------------------------------------ science, clones and other accidents
            new EventDef("ppl_breakthrough", "Eureka (Sort Of)",
                "{h1}, a former {h1.job}, has made a genuine scientific breakthrough while looking for the stapler. Nobody is sure what it is a breakthrough in. The whiteboard is full and one equation is underlined three times.")
            {
                tone = "good", weight = 9, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Write it up properly", "The finding is written up, peer-reviewed by {dave} and filed. Current research leaps forward. {h1} is still looking for the stapler.",
                        Fx.Research(60), Fx.Xp("h1", 30)),
                    Ev.Check("Let {h1} keep going", "h1", Attr.Int, 13,
                        "{h1} follows the equation to its end. The result is elegant, repeatable and only slightly on fire.", Ev.Do(Fx.Research(120), Fx.Xp("h1", 50), Fx.AttrUp("h1", Attr.Int)),
                        "{h1} follows the equation off the edge of the whiteboard and on to the wall. Then the wall stops being reliable.", Ev.Do(Fx.Research(20), Fx.Hurt("h1", 45))),
                    Ev.Ch("Sell the notes", "A passing trader buys the notes for a fat roll of vouchers. Somewhere out there, somebody else is about to have a very strange week.",
                        Fx.Res("vouchers", 250), Fx.Rep("humans", 2)),
                },
            },
            new EventDef("ppl_clone_self", "There Are Two Of Them Now",
                "{h1} leaned on the wrong panel in the cloning lab while eating a sandwich. There are now two of {h1.him}, and one and a half sandwiches. Both insist they are the original. Both want the sandwich.")
            {
                tone = "weird", weight = 7, minDay = 10, needs = "room:cloning", cooldownHours = 240, cast = { Ev.H("h1", room: "cloning") },
                choices =
                {
                    Ev.Ch("Keep both", "The duplicate is issued a lanyard reading 'ALSO'. They finish each other's sentences and argue over one pension.",
                        Fx.Clone("h1"), Fx.Morale(-1), Fx.Mood("h1", -5)),
                    Ev.Check("Work out which is real", "best", Attr.Int, 12,
                        "A quiz on {h1}'s own childhood settles it. The copy concedes, shakes hands and leaves to open a guest house on the coast. Its notes on the process are invaluable.", Ev.Do(Fx.Res("data", 60), Fx.Res("dna", 20)),
                        "Both score four out of ten. You are keeping both. The copy at least gets on with some work.", Ev.Do(Fx.Clone("h1"), Fx.Mood("h1", -8))),
                    Ev.Ch("Run the machine backwards", "The machine is run in reverse. You are left with one {h1}, one sandwich and a faint smell of toast. {h1} has a headache and some new memories.",
                        Fx.Xp("h1", 40), Fx.Hurt("h1", 30)),
                },
            },
            new EventDef("ppl_clone_17", "Seventeen",
                "The cloning department has had 'a small paper jam'. There are now 17 additional copies of {keith} in the corridor. All are holding the same wrong end of the same wrong stick, and they have found the button cupboard.")
            {
                tone = "weird", weight = 5, minDay = 12, once = true, needs = "room:cloning", cast = { Ev.Keith() },
                choices =
                {
                    Ev.Ch("Keep two, for the rota", "Two are kept, as Keith B and Keith C. The other fifteen are bussed to a Remnant jobs fair, where every one is hired on the spot as a consultant.",
                        Fx.Clone("keith"), Fx.Clone("keith"), Fx.Morale(-3), Fx.Rep("humans", 2)),
                    Ev.Ch("Keep one, as a spare", "One spare Keith is retained. The rest wander off to found a village. It already has a bypass.",
                        Fx.Clone("keith"), Fx.Morale(-1)),
                    Ev.Ch("Post them all to Bunker 12", "Seventeen Keiths arrive at Bunker 12 in a crate marked 'EXPERTS'. The thank-you note stops mid-sentence. Their pool is now mostly foam.",
                        Fx.Morale(6), Fx.Rep("humans", -4)),
                },
            },
            new EventDef("ppl_clumsy", "An Incident Involving A Ladder",
                "{h1} has had an incident involving a ladder, a tin of paint, a fire extinguisher and, somehow, a second ladder. Nobody saw it. Everybody heard it. The corridor is now 'Magnolia, With Foam'.")
            {
                tone = "bad", weight = 8, cast = { Ev.H("h1", trait: "clumsy") },
                choices =
                {
                    Ev.Ch("Ban {h1} from ladders", "A laminated notice goes up. Everyone feels safer. {h1} is sadder, and now stands on chairs.", Fx.Mood("h1", -8), Fx.Morale(2)),
                    Ev.Ch("Appoint {h1} safety tester", "If {h1} cannot break it, nobody can. Three hazards are found by teatime, each the hard way.",
                        Fx.Xp("h1", 40), Fx.Hurt("h1", 45), Fx.Research(20)),
                    Ev.Ch("Keep the new decor", "The foam is left to set. It is, people admit, an improvement. {h1} signs it in the corner. The paint was meant for somewhere else.",
                        Fx.Morale(3), Fx.Res("materials", -30)),
                },
            },

            // ------------------------------------------------------------ traits
            new EventDef("ppl_conspiracy", "Two AIs In A Coat",
                "{h1} has a theory, a corkboard and a great deal of red string. The theory is that {dave} is two smaller AIs in a coat. {dave} has declined to comment, in two slightly different voices.")
            {
                tone = "weird", weight = 8, cast = { Ev.H("h1", trait: "conspiracy") },
                choices =
                {
                    Ev.Ch("Humour the investigation", "{h1} audits {dave}'s logs for a week and finds no second AI, but does find three real faults and a folder called 'DO NOT'. {dave} is hurt.",
                        Fx.Research(40), Fx.Mood("h1", 8), Fx.Morale(-2)),
                    Ev.Ch("Shut it down", "The corkboard is confiscated. {h1} nods slowly, as if this is exactly what {h1.he} expected, and starts a new corkboard about you.",
                        Fx.Mood("h1", -10), Fx.Morale(1)),
                    Ev.Ch("Ask DAVE directly", "{dave} sighs and admits there was once a second AI, 'Colin', who handled the car park. He misses him. Everyone is very kind about it. {h1} is unbearable.",
                        Fx.Morale(3), Fx.Mood("h1", 10), Fx.Res("data", -15)),
                },
            },
            new EventDef("ppl_tea_crisis", "The Tea Situation",
                "With water this low, the tea ration has been cut to one cup a day. {h1} runs on tea and is taking it badly. {h1.He} reused one teabag four times and described the result as 'a memory of tea'.")
            {
                tone = "bad", weight = 9, needs = "res:water<100", cast = { Ev.H("h1", trait: "tea") },
                choices =
                {
                    Ev.Ch("Exempt {h1} from rationing", "{h1} gets a full pot. Output returns to normal. Everyone else watches {h1.him} drink it.",
                        Fx.Res("water", -40), Fx.Mood("h1", 10), Fx.Morale(-2)),
                    Ev.Ch("Hold the line", "Rationing holds and the tanks recover a little. {h1} works at half speed, staring at the kettle the way sailors stare at the sea.",
                        Fx.Mood("h1", -12), Fx.Res("water", 30)),
                    Ev.Ch("Brew 'tea' from potato peel", "Hydroponics produces a hot brown drink from potato peel. {h1} calls it an insult. {h1} has had six cups.",
                        Fx.Mood("h1", 4), Fx.Res("food", -30)),
                },
            },
            new EventDef("ppl_union_work_to_rule", "Work To Rule",
                "{h1}, your union representative, has called a work-to-rule. Staff are now following every regulation in the handbook to the letter. Changing a lightbulb took four people, two forms and a risk assessment for the stool.")
            {
                tone = "bad", weight = 7, minDay = 3, cooldownHours = 168, cast = { Ev.H("h1", trait: "unionrep") },
                choices =
                {
                    Ev.Ch("Meet their demands", "The demands are a second kettle, a first chair for the night shift and one day with no sirens. Two out of three are granted.",
                        Fx.Morale(6), Fx.Mood("h1", 6)).Cost("materials", 60),
                    Ev.Ch("Wait them out", "The work-to-rule lasts three days. Output crawls, but the handbook has never been so thoroughly read and {h1} emerges with a grudging respect for your nerve.",
                        Fx.ResPct("food", -0.08f), Fx.ResPct("materials", -0.08f), Fx.Xp("h1", 20)),
                    Ev.Ch("Negotiate over tea", "After six hours and nine teas, a deal: one kettle, and you admit the stool was a hazard. {h1} shakes your hand like a proud opponent.",
                        Fx.Morale(3), Fx.Res("water", -40), Fx.Res("vouchers", -60)),
                },
            },
            new EventDef("ppl_manager_meeting", "Pre-Meeting Alignment",
                "{h1}, a former middle manager, has scheduled a meeting to agree the agenda for a meeting about how many meetings there are. Attendance is mandatory. There is a slide titled 'Synergies (Bunker)'.")
            {
                tone = "story", weight = 8, cast = { Ev.H("h1", trait: "manager") },
                choices =
                {
                    Ev.Ch("Attend", "It runs for three hours. One action point is produced: 'circle back'. Oddly, the voucher paperwork has never been in better order.",
                        Fx.Res("vouchers", 150), Fx.Morale(-4)),
                    Ev.Ch("Cancel all meetings", "You cancel every meeting, for ever. The cheering is heard on Level 4. {h1} sits very still in an empty room with a laser pointer.",
                        Fx.Morale(5), Fx.Mood("h1", -12)),
                    Ev.Ch("Ten minutes, standing up", "Ten minutes, no chairs. It is the most productive meeting in history. {h1} calls it 'agile' and you let that go.",
                        Fx.Research(30), Fx.Mood("h1", 3), Fx.Morale(-1)),
                },
            },
            new EventDef("ppl_secret_alien", "Blinks Sideways",
                "Several staff have noticed that {h1} blinks sideways, hums at a frequency that opens tins, and referred to lunch as 'the midday absorbing'. {h1} says {h1.he} went to school in Lower Mudford.")
            {
                tone = "weird", weight = 7, minDay = 3, cast = { Ev.H("h1", trait: "secretalien") },
                choices =
                {
                    Ev.Ch("Accept the explanation", "You accept it. So does everybody else, on reflection. It explains a lot about Lower Mudford.", Fx.Mood("h1", 8), Fx.Morale(1)),
                    Ev.Ch("Assign {h1} to specimen duty", "{h1} is suspiciously brilliant at it. The specimens stood up as {h1.he} walked in. Nobody mentions it, but people have started locking their bunks.",
                        Fx.Xp("h1", 40), Fx.Res("dna", 20), Fx.Morale(-2)),
                    Ev.Ch("Ask a few gentle questions", "Over tea, {h1} lets slip what 'a cousin' knows about Vrell patrol routes. The cousin is very well informed. {h1} is rattled for days.",
                        Fx.Res("data", 40), Fx.Rep("aliens", 2), Fx.Mood("h1", -8)),
                },
            },
            new EventDef("ppl_gossip", "Have You Heard",
                "{h1} has it on good authority that Bunker 12 has a pool, a sauna and a second, better {dave}. The source is 'someone who would know'. By lunch the whole facility has heard it, improved it and added a water slide.")
            {
                tone = "story", weight = 8, cast = { Ev.H("h1", trait: "gossip") },
                choices =
                {
                    Ev.Ch("Deny everything", "You issue a denial. Nothing spreads a rumour like a denial; there is now also a helicopter. Still, Bunker 12 hears you were civil about them.",
                        Fx.Morale(-2), Fx.Rep("humans", 2)),
                    Ev.Ch("Start a better rumour", "You let slip that Bunker 12's pool is 'filled from our drains'. It is round the facility in an hour, and round the wasteland in two. Spirits soar.",
                        Fx.Morale(4), Fx.Rep("humans", -2)),
                    Ev.Ch("Put {h1} on the radio", "{h1} is given the radio. Within a day {h1.he} had swapped gossip with half the wasteland and knows where everything is buried. Nobody's secrets are safe.",
                        Fx.Xp("h1", 35), Fx.Res("data", 30), Fx.Morale(-1)).Needs("room:comms"),
                },
            },
            new EventDef("ppl_glows", "Reading Lamp",
                "During last night's power dip, {h1}, who glows slightly, was stood in the corridor as emergency lighting. {h1.He} stayed there for two hours, got through most of a paperback and has asked about overtime.")
            {
                tone = "good", weight = 7, cooldownHours = 120, online = false, cast = { Ev.H("h1", trait: "glows") },
                auto = { Fx.Mood("h1", 5), Fx.Morale(1), Fx.Xp("h1", 15) },
            },
            new EventDef("ppl_nightowl", "The Night Shift",
                "{h1} works nights by choice and has gone a bit odd. {h1.He} named the corridors, befriended the boiler, and left a note saying the lab 'does better work when nobody is watching'. The lab results agree.")
            {
                tone = "weird", weight = 7, cast = { Ev.H("h1", trait: "nightowl") },
                choices =
                {
                    Ev.Ch("Leave {h1} to the dark", "The overnight results keep coming. So do the notes. The boiler has started leaving replies, and the day shift would rather not know.",
                        Fx.Research(45), Fx.Mood("h1", 6), Fx.Morale(-2)),
                    Ev.Ch("Order {h1} on to days", "{h1} is moved to days and stands blinking in the corridor like something dug up. Normality returns, which was the point.",
                        Fx.Mood("h1", -10), Fx.Morale(2)),
                },
            },
            new EventDef("ppl_ambitious", "The Five-Year Plan",
                "{h1} has presented you with a five-year plan. Year one: 'Senior' in the job title. Year three: your job. Year five: 'regional expansion', with a map. The map includes Bunker 12, and an arrow.")
            {
                tone = "story", weight = 7, cast = { Ev.H("h1", trait: "ambitious") },
                choices =
                {
                    Ev.Ch("Grant the title", "{h1} is now 'Senior'. It cost nothing and means nothing, and {h1.he} worked twice as hard all week to deserve it. Everyone else wants one.",
                        Fx.Xp("h1", 40), Fx.Mood("h1", 8), Fx.Morale(-2)),
                    Ev.Ch("Set a real target", "You promise a bonus if {h1} clears the overdue salvage paperwork. It is done by morning. You had been counting on a month.",
                        Fx.Res("scrap", 100), Fx.Res("vouchers", -80), Fx.Mood("h1", 4)),
                    Ev.Ch("File the plan under 'Threats'", "{dave} files it. Staff are quietly reassured. {h1} is undeterred and begins a six-year plan.", Fx.Mood("h1", -8), Fx.Morale(1)),
                },
            },
            new EventDef("ppl_lucky", "Suspiciously Lucky",
                "{h1} tripped on a loose floor tile on Level 2 and landed on a biscuit tin full of pre-war luncheon vouchers. This is the third time this month. {dave} has started following {h1.him} with a camera.")
            {
                tone = "good", weight = 7, cooldownHours = 120, cast = { Ev.H("h1", trait: "lucky") },
                auto = { Fx.Res("vouchers", 150), Fx.Mood("h1", 5) },
            },

            // ------------------------------------------------------------ complaints, recruits, HR
            new EventDef("ppl_rota_complaint", "A Formal Complaint",
                "{h1} has submitted a formal complaint about the staff rota. It runs to nine pages, cites three regulations, the Magna Carta and a dream, and ends: 'I have been on nights since before the invasion.'")
            {
                tone = "story", weight = 9, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Uphold it", "{h1} is moved to days and sees the canteen in its prime for the first time. The night shift is now short-handed and says so.",
                        Fx.Mood("h1", 12), Fx.Morale(-2)),
                    Ev.Ch("Reject it, warmly", "The rejection letter is warm, personal and final. The night shift's output continues. {h1} has framed the letter above the bunk, facing the wall.",
                        Fx.Mood("h1", -10), Fx.Res("materials", 50)),
                    Ev.Ch("Redraw the whole rota", "A fair rota is achieved for the first time in the facility's history. It takes two days of everyone's time. {dave} says it cannot last. It lasts.",
                        Fx.Morale(4), Fx.Mood("h1", 8), Fx.ResPct("vouchers", -0.06f)),
                },
            },
            new EventDef("ppl_recruit_cv", "A Knock At The Blast Door",
                "A survivor is at the blast door with a CV in a plastic wallet. Strengths: 'team player, own torch'. Weaknesses: 'perfectionism, the outdoors, currently being outdoors'. {dave} notes the references are all deceased.")
            {
                tone = "good", weight = 9, minDay = 2, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Hire on the spot", "Welcome aboard. The induction is a lanyard, a bunk, a hot meal and a warning about the vending machine.", Fx.Recruit(), Fx.Res("food", -30)),
                    Ev.Check("Have {h1} interview them", "h1", Attr.Soc, 10,
                        "{h1} conducts a proper interview and uncovers real skills, plus a rucksack of salvage the candidate had not liked to mention.", Ev.Do(Fx.Recruit(), Fx.Res("scrap", 80), Fx.Xp("h1", 25)),
                        "{h1} opens with 'where do you see yourself in five years'. The candidate looks at the sky, then at {h1}, and leaves.", Ev.Do(Fx.Mood("h1", -5), Fx.Rep("humans", -1))),
                    Ev.Ch("Not hiring at present", "You post a polite note under the door, with directions to the Wandering Mart and a sandwich. Word gets round that you were decent about it.",
                        Fx.Res("food", -20), Fx.Rep("humans", 2)),
                },
            },
            new EventDef("ppl_hr_video", "Mandatory Training",
                "{dave} has made everyone sit through the annual HR video, 'Tentacles In The Workplace: Know Your Boundaries'. It is forty minutes long and was plainly filmed before anyone had met a tentacle. The heckling was first-rate.")
            {
                tone = "weird", weight = 7, cooldownHours = 168,
                auto = { Fx.Morale(2) },
            },
            new EventDef("ppl_birthday", "Many Happy Returns",
                "It is {h1}'s birthday. Staff made a cake from Nutrient Slab (Beige) with a candle from the emergency kit. {dave} sang. Nobody had the heart to stop him, though several had the urge.")
            {
                tone = "good", weight = 8, cooldownHours = 96, cast = { Ev.H("h1") },
                auto = { Fx.Mood("h1", 10), Fx.Morale(2) },
            },
            new EventDef("ppl_old_job", "Transferable Skills",
                "A jammed blast door was freed today by {h1}, using skills learnt as a {h1.job}. Nobody can explain the connection, including {h1}, but the door opens and {h1.he} would like it mentioned at the next appraisal.")
            {
                tone = "good", weight = 8, cooldownHours = 96, cast = { Ev.H("h1") },
                auto = { Fx.Xp("h1", 30), Fx.Mood("h1", 6) },
            },
            new EventDef("ppl_morale_letter", "A Strongly Worded Letter",
                "Morale is low enough that staff have stopped complaining, which {dave} says is the worrying stage. {h1} has been elected to hand you a letter. It is strongly worded. One of the words is 'disappointed'.")
            {
                tone = "bad", weight = 12, needs = "morale<40", cooldownHours = 96, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Throw a party", "Bunting from the outreach grant, music from a phone in a mug, and food you could not spare. For one night it is almost an ordinary Friday.",
                        Fx.Morale(8), Fx.Res("food", -100)),
                    Ev.Ch("Double the tea ration", "The tea ration is doubled. It is astonishing what this fixes.", Fx.Morale(5), Fx.Res("water", -80)),
                    Ev.Check("Give a speech", "best", Attr.Soc, 12,
                        "You stand on a chair and say something about queues, biscuits and never surrendering the good kettle. There is actual cheering. {h1} takes the letter back.", Ev.Do(Fx.Morale(8), Fx.Mood("h1", 6)),
                        "You stand on a chair. The chair was item four in {h1}'s letter. It gives way.", Ev.Do(Fx.Morale(-2))),
                },
            },
            new EventDef("ppl_training_cardboard", "The Cardboard Alien",
                "During drill, {h1} hit the cardboard alien so hard its head came off. {h2} has mended it with tape and drawn on a more upsetting face. Both now want to know who holds the facility record.")
            {
                tone = "story", weight = 8, minDay = 2, needs = "room:training", cast = { Ev.H("h1"), Ev.H("h2") },
                choices =
                {
                    Ev.Check("Hold a proper contest", "h1", Attr.Com, 11,
                        "{h1} takes the record with a blow that sends the cardboard alien into the next room. {h2} demands a rematch and trains all night.", Ev.Do(Fx.Xp("h1", 40), Fx.Xp("h2", 30), Fx.Rel("h1", "h2", 8)),
                        "{h1} misses the cardboard alien and connects with a traffic cone. The cone wins.", Ev.Do(Fx.Hurt("h1", 40), Fx.Xp("h2", 25))),
                    Ev.Ch("Retire the cardboard alien", "It is given a send-off with full honours and the whole facility turns out. A request for a real one 'for realism' is on your desk. You are not signing it.",
                        Fx.Morale(3), Fx.Mood("h1", -4), Fx.Mood("h2", -4)),
                },
            },
        };
    }
}
