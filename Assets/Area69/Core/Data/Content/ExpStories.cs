using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// One-or-two-sentence beats woven into expedition reports.
    /// Arguments: text, where (biome id | faction id | "any"), needs (letters h/a/r for the placeholders used), effect.
    /// {h} {a} {r} are always referred to by name, never by pronoun.
    /// </summary>
    public static class ExpStories
    {
        public static readonly List<ExpStoryDef> All = new List<ExpStoryDef>
        {
            // ------------------------------------------------------------ anywhere
            new ExpStoryDef("{h} attempted to negotiate with a vending machine. Talks broke down. So, briefly, did {h}.", "any", "h", "time+"),
            new ExpStoryDef("{a} has consumed the expedition vehicle. The squad walked home. {a} was not hungry at dinner.", "any", "a", "time+"),
            new ExpStoryDef("{a} frightened an entire enemy patrol by sneezing. Nobody is sure what came out. The patrol left its kit behind.", "any", "a", "loot+"),
            new ExpStoryDef("The team discovered a mysterious creature wearing a business suit. It handed out cards, said 'let's circle back' and walked into a hedge.", "any", "", "none"),
            new ExpStoryDef("{h} found a road sign reading 'DIVERSION' and followed it for two hours. It led back to the sign.", "any", "h", "time+"),
            new ExpStoryDef("The squad stopped for tea. This is logged as a tactical pause, as it is every time.", "any", "", "morale"),
            new ExpStoryDef("{h} read the map upside down. The squad has now visited somewhere new, by accident, and looted it.", "any", "h", "loot+"),
            new ExpStoryDef("{r} detected a hostile signal and played it back at double speed. It was an advert. {r} has ordered something.", "any", "r", "none"),
            new ExpStoryDef("{h} stepped in something. It has been bagged for the lab. {h}'s boot has been bagged separately.", "any", "h", "dna"),
            new ExpStoryDef("A queue was sighted in the distance. Nobody could tell what it was for. {h} joined it anyway, on instinct.", "any", "h", "time+"),
            new ExpStoryDef("{a} made a friend. The friend is a traffic cone. {a} has brought it home and will not be parted from it.", "any", "a", "morale"),
            new ExpStoryDef("{r} lost a bolt somewhere near {loc} and insisted on finishing the mission 'out of professionalism'. It rattles now.", "any", "r", "none"),
            new ExpStoryDef("{h} was certain this was a shortcut. It was not a shortcut. The squad would like that noted.", "any", "h", "time+"),
            new ExpStoryDef("The squad found a working phone box. {h} rang the speaking clock. It was still going. Everyone had a listen.", "any", "h", "morale"),
            new ExpStoryDef("{a} ate something off the ground at {loc}. Whatever it was, the lab would like some more of it.", "any", "a", "dna"),
            new ExpStoryDef("{h} and {a} shared a sandwich on the way back. {h} did not offer. {a} did not ask.", "any", "ha", "none"),
            new ExpStoryDef("{r} logged 4,000 photographs of the trip. 3,900 are of a single pigeon. The other hundred are useful.", "any", "r", "data"),
            new ExpStoryDef("{h} tripped over a crate of supplies nobody had spotted. Clumsiness has been reclassified as reconnaissance.", "any", "h", "loot+"),
            new ExpStoryDef("It rained ash the whole way. Only {h} had brought an umbrella, and {h} did not share it.", "any", "h", "none"),
            new ExpStoryDef("{a} refused to walk past a scarecrow. A detour was agreed. The scarecrow has been added to the threat register.", "any", "a", "time+"),
            new ExpStoryDef("A drone followed the squad for a mile, then asked them to rate the experience out of five.", "any", "", "none"),
            new ExpStoryDef("{h} kept spirits up by whistling. Spirits were briefly up. Then it was the same four bars again.", "any", "h", "none"),
            new ExpStoryDef("{h} took a wrong turn and found a crate marked 'DO NOT OPEN'. It has been opened. It was mostly data tapes.", "any", "h", "data"),
            new ExpStoryDef("{a} found a puddle and would not leave it. The squad waited. The puddle has been sampled, out of spite.", "any", "a", "dna"),
            new ExpStoryDef("{r} calculated the optimal route home. {h} overruled it. They are home late.", "any", "hr", "time+"),
            new ExpStoryDef("The squad was ambushed by one very determined magpie. It took a shiny bit of the haul and most of {h}'s dignity.", "any", "h", "loot-"),
            new ExpStoryDef("{h} pulled a muscle climbing a fence that turned out to have a gate.", "any", "h", "hurt"),
            new ExpStoryDef("{a} sat on the loot bag for the whole journey home. Some of the loot is now flat. Some is missing.", "any", "a", "loot-"),
            new ExpStoryDef("{h} learnt something on this trip. {h} cannot say what, but walks differently now.", "any", "h", "xp"),
            new ExpStoryDef("{r} and {a} argued the whole way back. Nobody else speaks either language. It seemed heated.", "any", "ar", "none"),
            new ExpStoryDef("{h} found a pre-war loyalty card with 4,000 points on it. There is nowhere to spend them. {h} feels rich anyway.", "any", "h", "morale"),
            new ExpStoryDef("An enemy patrol passed within ten feet. The squad hid behind {a}, who is not small, and was somehow not noticed.", "any", "a", "none"),
            new ExpStoryDef("{h} found the perfect stick. It is not loot. {h} was very clear that it is not loot.", "any", "h", "morale"),
            new ExpStoryDef("{a} learnt to open car doors. All of them. The squad checked every glovebox between here and {loc}.", "any", "a", "loot+"),
            new ExpStoryDef("The squad hid from a patrol in a bus stop. The timetable promised a bus in four minutes. They gave it six, to be fair.", "any", "", "time+"),
            new ExpStoryDef("{r} gave a full safety briefing before setting off. It took forty minutes and covered bees.", "any", "r", "time+"),
            new ExpStoryDef("{h} twisted an ankle doing a victory dance. The victory was a tin of peaches.", "any", "h", "hurt"),
            new ExpStoryDef("{h} filled in the expedition risk assessment on the way home, in the past tense.", "any", "h", "none"),
            new ExpStoryDef("{a} was mistaken for a local landmark by two passing scavengers, who left an offering.", "any", "a", "loot+"),
            new ExpStoryDef("{h} waved at a distant figure. It waved back. It was a coat on a fence. {h} would like this struck from the log.", "any", "h", "none"),

            // ------------------------------------------------------------ ValuBarn Supermarket
            new ExpStoryDef("The squad discovered an abandoned supermarket controlled by aggressive pensioners. Negotiations were held across the deli counter.", "shop", "", "none"),
            new ExpStoryDef("{h} took the last tin of custard off the shelf. A voice behind said 'I was going to have that.' The squad ran.", "shop", "h", "loot+"),
            new ExpStoryDef("The pensioners let the squad through once {h} agreed to look at photographs of the grandchildren. All of them.", "shop", "h", "time+"),
            new ExpStoryDef("Aisle 9 is a no-go area. The sign says 'CLEAN-UP IN PROGRESS'. It has said that since the invasion.", "shop", "", "none"),
            new ExpStoryDef("{a} rode a trolley down the frozen aisle. It was the happiest anyone has seen it. Three displays were lost.", "shop", "a", "morale"),
            new ExpStoryDef("{r} tried to scan the loot at the self-checkout and was held for an unexpected item in the bagging area.", "shop", "r", "time+"),

            // ------------------------------------------------------------ Greater Mudford
            new ExpStoryDef("{h} obeyed the one-way system in Greater Mudford out of habit. It added an hour.", "city", "h", "time+"),
            new ExpStoryDef("A vacuum cleaner chased the squad for three streets, then caught its flex on a bollard.", "city", "", "none"),
            new ExpStoryDef("{h} found the old council offices. The complaints box was full. {h} added one.", "city", "h", "none"),
            new ExpStoryDef("The squad looted a bakery. Everything was long past its best. {a} did not mind in the slightest.", "city", "a", "loot+"),

            // ------------------------------------------------------------ Duck Pond
            new ExpStoryDef("The squad reached the duck pond. There was a bench. {h} sat on it. The log is blank for several minutes.", "pond", "h", "time+"),
            new ExpStoryDef("Something in the reeds honked. The squad left the area at what the report calls 'a purposeful walk'.", "pond", "", "none"),
            new ExpStoryDef("{a} went for a paddle and came back with a ring of pondweed and somebody else's wellington.", "pond", "a", "dna"),

            // ------------------------------------------------------------ Saucer Crash Site
            new ExpStoryDef("{h} pressed a button in the wreckage. A voice said something in Vrell. {h} thinks it was 'seatbelt'.", "crash", "h", "data"),
            new ExpStoryDef("The saucer's glovebox held a manual, a parking permit and a bag of boiled sweets. All have been taken.", "crash", "", "loot+"),
            new ExpStoryDef("{a} recognised the wreck, patted it sadly and took the stereo.", "crash", "a", "loot+"),

            // ------------------------------------------------------------ The Glowing Woods
            new ExpStoryDef("The Glowing Woods were pretty tonight. {h} read the map by the light of a tree and now cannot stop humming.", "forest", "h", "none"),
            new ExpStoryDef("{a} rolled in something luminous. It will wash off. The lab has asked that it is not washed off yet.", "forest", "a", "dna"),
            new ExpStoryDef("A corgi the size of a van watched the squad from the treeline. Everyone agreed, quietly, to have seen nothing.", "forest", "", "none"),

            // ------------------------------------------------------------ St. Mildred's Hospital
            new ExpStoryDef("The waiting room had a ticket machine. {h} took a number. It was 4,117. They are currently serving 12.", "hospital", "h", "time+"),
            new ExpStoryDef("{h} found the hospital shop. The grapes were not good. The medical supplies behind the till were fine.", "hospital", "h", "loot+"),
            new ExpStoryDef("{r} read every poster on the ward and now recommends washing hands for twenty seconds, constantly.", "hospital", "r", "none"),

            // ------------------------------------------------------------ Fulfilment Centre 7
            new ExpStoryDef("A parcel at the depot was addressed to the facility. It is a replacement for something nobody ordered.", "warehouse", "", "loot+"),
            new ExpStoryDef("{h} was offered a zero-hours contract by a conveyor belt and, worryingly, asked for time to think.", "warehouse", "h", "none"),

            // ------------------------------------------------------------ Camp Stiff Upper Lip
            new ExpStoryDef("A turret at the camp gate asked for the password. {h} said 'password'. It was the password.", "base", "h", "loot+"),
            new ExpStoryDef("The parade ground was mined. {a} found this out on the squad's behalf and is being very brave about it.", "base", "a", "hurt"),
            new ExpStoryDef("{r} saluted an abandoned tank for six minutes. The tank did not return the salute. {r} has gone quiet.", "base", "r", "none"),

            // ------------------------------------------------------------ Bletchworth Research Park
            new ExpStoryDef("A whiteboard read 'DAYS SINCE LAST INCIDENT' with nothing after it. {h} copied down the rest of the board.", "labs", "h", "data"),
            new ExpStoryDef("{h} found a rival lab's biscuit tin. It was nicer than ours. This has been filed as intelligence and eaten.", "labs", "h", "loot+"),
            new ExpStoryDef("Something in a tank tapped on the glass as the squad passed. {h} tapped back. It is logged as first contact.", "labs", "h", "data"),

            // ------------------------------------------------------------ Government Bunker 12
            new ExpStoryDef("Bunker 12's guards were smug, even at range. {h} could feel it through the binoculars.", "bunker", "h", "none"),
            new ExpStoryDef("The squad got close enough to Bunker 12 to hear the pool. Nobody spoke on the way home.", "bunker", "", "none"),
            new ExpStoryDef("{h} left a one-star review on Bunker 12's blast door, in chalk. The squad came home taller.", "bunker", "h", "morale"),

            // ------------------------------------------------------------ The Mutant Swamp
            new ExpStoryDef("The swamp belched. {a} belched back. Something has been agreed, but nobody knows what.", "swamp", "a", "none"),
            new ExpStoryDef("{h} lost a boot to the swamp. The swamp gave back a different boot. It is a better boot.", "swamp", "h", "loot+"),
            new ExpStoryDef("{h} was bitten by something small that then apologised. The bite is being monitored. So is the apology.", "swamp", "h", "hurt"),

            // ------------------------------------------------------------ Compound of the Final Update
            new ExpStoryDef("A member of the Final Update asked {h} to accept cookies. {h} declined all but the strictly necessary ones.", "cult", "h", "none"),
            new ExpStoryDef("The compound's loudspeakers read out terms and conditions all night. {h} has not slept so well in years.", "cult", "h", "none"),
            new ExpStoryDef("The cultists mistook {r} for a prophet and brought offerings. {r} did not correct them and kept the offerings.", "cult", "r", "loot+"),

            // ------------------------------------------------------------ The Robot Works
            new ExpStoryDef("The staff car park at the Robot Works was immaculate. {h} parked nothing in it and was still issued a ticket.", "factory", "h", "none"),
            new ExpStoryDef("{r} met the machine that built it. The conversation was brief. {r} would rather not discuss it.", "factory", "r", "none"),
            new ExpStoryDef("An assembly line offered {h} an upgrade. {h} said no. It asked whether {h} was sure. {h} is no longer sure.", "factory", "h", "none"),

            // ------------------------------------------------------------ Little Glorbia
            new ExpStoryDef("{h} spent some of the haul on an orb in Little Glorbia. It does nothing. {h} says it was a fair price.", "alientown", "h", "loot-"),
            new ExpStoryDef("{a} met a cousin in Little Glorbia. They did not speak. Something about a wedding.", "alientown", "a", "none"),
            new ExpStoryDef("A Vrell traffic warden ticketed the squad for hovering. They were not hovering. An appeal has been lodged.", "alientown", "", "time+"),

            // ------------------------------------------------------------ The Underneath
            new ExpStoryDef("Deep in the Underneath the squad found a complaints hatch, thousands of years old. There was still a queue.", "ruins", "", "data"),
            new ExpStoryDef("{h}'s torch went out. In the dark, something handed {h} a new battery. Nobody is discussing it.", "ruins", "h", "none"),
            new ExpStoryDef("{a} was happier down here than anyone is comfortable with.", "ruins", "a", "none"),

            // ------------------------------------------------------------ Crashed Mothership
            new ExpStoryDef("The mothership's hold music has a second verse. {h} has now heard it. {h} wishes that were not so.", "mothership", "h", "none"),
            new ExpStoryDef("The squad took a lift in the mothership. It went sideways for a mile. The lift music was the same.", "mothership", "", "time+"),
            new ExpStoryDef("{a} found the canteen aboard the mothership and had to be carried out.", "mothership", "a", "time+"),

            // ------------------------------------------------------------ The Forbidden Zone
            new ExpStoryDef("A sign in the Forbidden Zone read 'NO'. A second sign, further in, read 'WE DID SAY'.", "forbidden", "", "none"),
            new ExpStoryDef("{h} came back from the Forbidden Zone knowing a new word. {h} will not say it, and neither should you.", "forbidden", "h", "xp"),

            // ------------------------------------------------------------ by faction
            new ExpStoryDef("A robot attempted to recruit the team into a subscription service. {h} is now on a 30-day free trial of something.", "ai", "h", "none"),
            new ExpStoryDef("A lawnmower demanded the squad's email addresses 'to complete the encounter'. {h} gave a false one. It bounced.", "ai", "h", "none"),
            new ExpStoryDef("An OPTIMA billboard addressed {h} by name and suggested a pension. {h} is rattled.", "ai", "h", "none"),
            new ExpStoryDef("A Vrell grunt on its tea break nodded to the squad. The squad nodded back. Both sides agreed not to mention it.", "aliens", "", "none"),
            new ExpStoryDef("{a} shouted something at a Vrell patrol. The patrol looked ashamed and went home.", "aliens", "a", "none"),
            new ExpStoryDef("A Car Park Confederacy attendant charged the squad for two hours. They stayed two hours, to get the value.", "humans", "", "time+"),
            new ExpStoryDef("A Remnant trader swapped {h} a crate of tins for 'news from underground'. {h} described the rota. They wept.", "humans", "h", "loot+"),
            new ExpStoryDef("Something large was asleep across the path. The squad went round. It took an hour. Nobody suggested otherwise.", "wild", "", "time+"),
            new ExpStoryDef("{h} was followed home by a glowing rat. It is not a specimen, {h} insists. It is called Malcolm.", "wild", "h", "none"),
        };
    }
}
