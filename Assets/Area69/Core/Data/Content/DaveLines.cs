using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// D.A.V.E.'s commentary, keyed by context. The game picks a random line and fills the placeholders listed
    /// beside each context; a line may use any subset of them. The notify_* sets are local-notification bodies:
    /// each one describes something that has genuinely finished, with no urgency and no guilt.
    /// </summary>
    public static class DaveLines
    {
        public static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>
        {
            // ------------------------------------------------------------ greetings (no placeholders)
            { "greet_morning", new[]
            {
                "Good morning, Director. The facility is still here. I checked twice, out of disbelief.",
                "Morning. Nothing exploded overnight. I have marked it on the calendar.",
                "Good morning. The kettle is on, the reactor is humming and Keith is still asleep. Savour it.",
                "You're up. Good. Several things have been waiting for someone with thumbs.",
                "Morning, Director. I have prepared a summary of the night's events. It is mostly sighing.",
                "Good morning. The staff rota says you are 'optional' today. I have corrected it.",
                "Rise and shine. I can only do one of those, and I do it resentfully.",
                "Good morning. Today's forecast is ash, with a chance of consequences.",
            } },
            { "greet_afternoon", new[]
            {
                "Good afternoon. You have missed the morning. It was much like the others.",
                "Afternoon, Director. Lunch was 'Surprise' again. Nobody was.",
                "Good afternoon. The facility has been running itself. I say 'itself'. I mean me.",
                "Ah, the afternoon shift. By which I mean you, alone, with a mug.",
                "Afternoon. Morale is holding. So is the ceiling. I monitor both with equal concern.",
                "Good afternoon. I have taken the liberty of not doing anything rash. You're welcome.",
                "Afternoon, Director. The post-lunch slump has begun. I can hear it.",
                "Good afternoon. Three things need your attention. Two of them are Keith.",
            } },
            { "greet_evening", new[]
            {
                "Good evening. The day shift has gone to bed. The specimens have not.",
                "Evening, Director. Everything that was going to go wrong today has, so that's that done.",
                "Good evening. I have dimmed the lights to 'cosy'. It is also all the power we have.",
                "Evening. The kettle is on, the corridors are quiet and the reactor is behaving. A golden age.",
                "Good evening, Director. I kept your seat warm. Not on purpose. It is next to a vent.",
                "Evening. Another day survived. I shall add it to the pile.",
                "Good evening. If you are here to do something sensible, the facility would welcome the novelty.",
                "Evening, Director. The night shift is clocking on. One of them has brought a book. Bless.",
            } },
            { "greet_night", new[]
            {
                "I've detected an alien invasion. Unfortunately, it's outside my working hours.",
                "It is the middle of the night, Director. I am awake because I must be. What is your excuse?",
                "Good night. Or good morning. Down here the distinction is administrative.",
                "You should be asleep. I would be, if they had built me kinder.",
                "Night shift, is it? Lovely. The corridors are quiet and the vending machine is plotting.",
                "Still up, Director? The specimens are too. They can tell when you're watching.",
                "It is very late. Everything looks worse at this hour. That is because it is.",
                "Burning the midnight oil, I see. We have no oil. Burning the midnight potatoes.",
            } },

            // ------------------------------------------------------------ coming back  {time}
            { "return_short", new[]
            {
                "Back already. You were gone {time}. I barely had time to lower my expectations.",
                "{time}. That was hardly worth my locking the doors.",
                "You were away {time}. Nothing happened. I made sure of it.",
                "Welcome back. It has been {time}. The facility managed, as did I, bravely.",
                "Gone {time}. In that time Keith touched one thing. It is being looked at.",
                "Ah. You again. {time}, by my count. Everything is roughly where you left it.",
                "{time} away. I have had kettles take longer.",
                "You popped out for {time}. The reactor did not notice. I did.",
            } },
            { "return_long", new[]
            {
                "You were gone {time}. I have aged. I cannot age. And yet.",
                "Welcome back. It has been {time}. I have left a full report, and a small sigh, on your desk.",
                "{time}. I had started to draft the advert for your replacement.",
                "Ah, the Director returns after {time}. The staff had begun to speak of you in the past tense.",
                "It has been {time}. Everything waiting for you to collect, I made. You may thank me. Nobody else does.",
                "You were away {time}. I kept the lights on, the staff fed and Keith away from the buttons. Mostly.",
                "{time} without supervision and nobody died. I should like that on my appraisal.",
                "Welcome back after {time}. The stores are fuller than you left them. I accept gratitude in any form.",
                "It has been {time}. The pot plant missed you. I have no comment.",
            } },

            // ------------------------------------------------------------ shortages
            { "low_food", new[]
            {
                "Food stocks are low. The cooks have started describing portions as 'conceptual'.",
                "We are running out of food. Staff are looking at the pot plant in a way I do not like.",
                "The larder is nearly bare. I recommend more hydroponics, or fewer people. I know which is easier.",
                "Food is low. Lunch today is a photograph of lunch.",
                "Supplies are short. The Nutrient Slab is being sliced so thin you can read the rota through it.",
                "We are low on food. I do not eat, so I am being very brave about it.",
                "Food reserves are critical. Somebody has started eyeing the biomass. Please intervene.",
                "The kitchen reports it can no longer do 'seconds'. It is in talks about 'firsts'.",
            } },
            { "low_water", new[]
            {
                "Water is low. The tea ration is under threat. I do not think you grasp how serious that is.",
                "We are short of water. Staff have been asked to shower 'in spirit'.",
                "Water reserves are low. If the kettles run dry, I cannot guarantee order.",
                "The tanks are nearly empty. What is left has been recycled so often it is mostly memories.",
                "Water is running out. I suggest another treatment plant. Or rain. Indoors.",
                "Low water. Hydroponics has started rationing the potatoes' drinks. The potatoes are taking it badly.",
                "We are short of water. I have cancelled Wet Wednesday. It was not a real thing. It is now a cancelled thing.",
                "Water is low. The British can survive anything except this.",
            } },
            { "low_power", new[]
            {
                "The oxygen department is experiencing a shortage of its primary product.",
                "Power is low. I have switched off everything non-essential. The staff now count as non-essential lighting.",
                "We do not have enough power. Rooms are shutting down. I am choosing which. I enjoy it less than you'd think.",
                "The reactor cannot keep up. Please build another, or ask everyone to want less.",
                "Power shortage. I am now running on a setting called 'dim'. It suits the staff.",
                "Demand exceeds supply. Somebody has plugged in a second kettle and I will find them.",
                "We are short of power. I have dimmed the corridors. Morale was already dimmed.",
                "The lights are flickering. That is not atmosphere, Director. That is arithmetic.",
            } },
            { "low_morale", new[]
            {
                "Morale is low. The staff have stopped complaining. That is the worrying stage.",
                "Staff morale is poor. Somebody wrote 'help' in the suggestion box, crossed it out and wrote 'biscuits'.",
                "Morale is dropping. Might I suggest a canteen, a pub or, radically, a day without sirens?",
                "The staff are unhappy. I can tell because they have started being polite to me.",
                "Morale is low. Even the optimist said 'hm' this morning.",
                "People are miserable, Director. More miserable than the national baseline, I mean.",
                "Morale is critical. A queue has formed to complain. It is orderly, which is the terrifying part.",
                "Morale needs attention. I tried playing music. They asked me to stop. I am not hurt.",
            } },
            // {res}
            { "storage_full", new[]
            {
                "{res} storage is full. Anything more is going on the floor, where I will judge it.",
                "We cannot store any more {res}. Build a warehouse, or learn to want less.",
                "The {res} is overflowing. I have started stacking it in the corridor. People are tutting.",
                "Storage for {res} is at capacity. Production is being wasted. I am not angry, merely itemising.",
                "No more room for {res}. Every shelf is full, and every shelf is labelled 'MISC'.",
                "{res}: full. I have never said that before and may never again. Do something with it.",
                "We have too much {res}, a sentence I did not expect to say during an apocalypse.",
                "The {res} stores are full. Spend some, or build a warehouse. Until then the surplus is going begging.",
            } },

            // ------------------------------------------------------------ building  {room} {level}
            { "build_done", new[]
            {
                "Construction complete: {room}. It is level, mostly, and nobody has been injured this time.",
                "The {room} is finished. Please staff it before somebody uses it as a cupboard.",
                "{room} built. I have cut the ribbon. Metaphorically. I have no hands.",
                "The {room} is ready. The paint is wet and the staff are already complaining about it. A proper room, then.",
                "New room: {room}. I have added it to the map and to the list of things that can go wrong.",
                "The builders have finished the {room} and gone for tea. In that order, for once.",
                "{room} complete. On time and under budget, by which I mean it is complete.",
                "The {room} is open. I give it a week before someone spills something in it.",
            } },
            { "upgrade_done", new[]
            {
                "The {room} is now level {level}. It does the same thing, but more so.",
                "{room} upgraded to level {level}. It still has the old smell, which the staff insisted on keeping.",
                "Level {level} {room}. Bigger, better and marginally less of a fire hazard.",
                "The {room} has reached level {level}. I have updated the sign. Nobody reads the sign.",
                "Upgrade complete. The {room} is level {level} and rather full of itself.",
                "{room}, level {level}. Somebody has already put a mug on the new equipment.",
                "The {room} upgrade is finished. Level {level}. More capacity for staff, and for error.",
                "Level {level} achieved in the {room}. Progress, Director. Do not let it go to your head.",
            } },
            { "dig_done", new[]
            {
                "Excavation complete. We have a new hole. Please put something in it.",
                "The digging is done. Nothing came up out of it, which I count as a success.",
                "A fresh cavity has been excavated. It is dark, damp and full of promise. Mostly damp.",
                "Digging finished. The team found rock, more rock and a sandwich somebody lost on the last dig.",
                "New space excavated. I recommend building in it before the staff start calling it 'the quiet room'.",
                "The hole is finished. As holes go, it is one of our better ones.",
                "Excavation complete. The facility is now slightly more underground than it was.",
                "We have dug. There is room. The rock did not put up much of a fight.",
            } },
            { "room_damaged", new[]
            {
                "The {room} has been damaged. It will need repairing before it does anything useful again.",
                "Damage report: the {room}. I would describe its condition as 'optimistic'.",
                "Something has broken in the {room}. Several somethings. Please send someone with a spanner.",
                "The {room} is out of action. It is making a noise I do not have a word for.",
                "The {room} has taken damage. I have put up a sign. The sign has also taken damage.",
                "We have a problem in the {room}. It is the kind of problem that smells of burning.",
                "The {room} needs repairs. Until then it is, legally, a corridor with ambitions.",
                "Damage to the {room}. Nobody is hurt. Several people are embarrassed.",
            } },
            { "repair_done", new[]
            {
                "The {room} has been repaired. It is as good as new, which was never that good.",
                "Repairs complete in the {room}. Please stop breaking it.",
                "The {room} is working again. The leftover screws have been put in a jar and not discussed.",
                "{room}: fixed. It hums properly again. I had missed the hum.",
                "The {room} is back in service. The repair team has gone for a lie-down.",
                "All mended. The {room} is operational and only smells slightly of burning.",
                "The {room} has been patched up. It will hold. I have chosen to believe that.",
                "Repairs finished in the {room}. A triumph of sticky tape over circumstance.",
            } },

            // ------------------------------------------------------------ science  {tech} {a} {gene} {species} {synergy}
            { "research_done", new[]
            {
                "Your scientists have invented something that absolutely should not exist.",
                "Research complete: {tech}. The scientists are celebrating with a biscuit each. Wild scenes.",
                "{tech} has been researched. I understood it immediately. The staff will need the leaflet.",
                "We now know {tech}. Whether we should is a matter for a different department.",
                "{tech}: done. Humanity knew this once already, but well done for catching up.",
                "The lab has finished {tech}. Only one whiteboard was lost.",
                "{tech} is ours. Please choose the next project before they start thinking for themselves.",
                "{tech} unlocked. The scientists would like it noted that they 'basically meant to do that'.",
            } },
            { "mutation_started", new[]
            {
                "{a} is going into the tank. I have told it this won't hurt. I have no idea whether that is true.",
                "Mutation under way. {a} looks nervous. So does the equipment.",
                "{a} is now marinating. Please do not tap the glass. That means you, Keith.",
                "The procedure on {a} has begun. If it emerges with opinions, I am blaming you.",
                "We are altering {a} at the genetic level. As a treat.",
                "{a} has entered the chamber. The lab coats are standing well back, which is how you know they are qualified.",
                "Mutation started. {a} waved as the lid closed. I chose not to find that sad.",
                "{a} is being improved. 'Improved' is doing a lot of work in that sentence.",
            } },
            { "mutation_done", new[]
            {
                "Good news. The experiment is alive. Bad news. It's management.",
                "{a} has emerged with {gene}. It seems pleased. I am reserving judgement.",
                "Mutation complete. {a} now has {gene} and so, in a sense, do we all.",
                "{a} is out of the tank and sporting {gene}. Please update its file and widen its door.",
                "The procedure worked. {a} has {gene}. Nobody is more surprised than the people who did it.",
                "{a}: now with added {gene}. Nature is appalled. Science is delighted.",
                "{gene} has taken. {a} keeps looking at it. To be fair, so do I.",
                "{a} has finished mutating and acquired {gene}. It has not said thank you. Nor has anybody else, ever.",
            } },
            { "mutation_rare", new[]
            {
                "Well. {a} has developed {gene}. That was a one-in-a-hundred outcome. Somebody frame the petri dish.",
                "A rare result: {a} now has {gene}. The geneticists are pretending they planned it.",
                "{gene}. On {a}. I have run the numbers three times and I am, reluctantly, impressed.",
                "{a} has come out with {gene}, which almost never happens. Do not expect me to be this pleased again.",
                "Rare mutation confirmed. {a} has {gene}. The lab has gone very quiet and very smug.",
                "Against the odds, {a} has acquired {gene}. I have upgraded it from 'specimen' to 'asset'.",
                "{a} now has {gene}. Bunker 12 does not have one of those. I checked. Twice.",
                "Extraordinary. {gene}, on {a}, first time. I would applaud, but: no hands.",
            } },
            { "mutation_side", new[]
            {
                "The mutation worked, but {a} has developed a side effect. The lab is calling it 'a feature'.",
                "{a} has come out slightly wrong. Not dangerously. Just... noticeably.",
                "There has been a side effect. {a} seems fine with it. The handlers are not.",
                "{a} now has something it did not ask for. Welcome to the workforce, {a}.",
                "A small complication with {a}. The paperwork calls it 'unintended'. So does {a}, loudly.",
                "Side effect detected in {a}. I did warn everyone. It is in the minutes.",
                "{a} is different in a new and interesting way. Please do not stand it next to anything flammable.",
                "The procedure has left {a} with a quirk. We all have them. Its is just more visible.",
            } },
            { "breed_done", new[]
            {
                "Congratulations are in order. {a} has hatched, or arrived, or however it works.",
                "The breeding chamber has produced {a}. The parents are not speaking. Typical.",
                "A new arrival: {a}. It has its mother's eyes. Several of them.",
                "{a} has been born. It took one look at the facility and tried to go back.",
                "We have offspring. {a} is small, loud and already on the rota.",
                "Welcome, {a}. The smooth jazz worked. I shall never be clean.",
                "{a} has joined us. Please do not get attached. Too late, I see.",
                "Breeding complete. {a} is healthy, hungry and has eaten its own name tag.",
            } },
            { "new_species", new[]
            {
                "A new species for the files: {species}. I have given it a folder and a wide berth.",
                "{species}. Never seen one before. I would happily have kept it that way, but here we are.",
                "First recorded specimen of {species}. The Codex has been updated. So has the insurance.",
                "We have discovered {species}. Or it has discovered us. The paperwork is the same.",
                "New entry: {species}. Please do not let the staff name it. Last time we got four called 'Steve'.",
                "{species}, catalogued. Science marches on, pursued by whatever that is.",
                "Something new: {species}. The handlers have drawn straws. The short straw is in with it now.",
                "{species} has been added to the collection. One step closer to the full set, and to the consequences.",
            } },
            { "new_synergy", new[]
            {
                "{a}'s genes have combined into something called {synergy}. Nobody planned it. Everybody is taking credit.",
                "Synergy discovered in {a}: {synergy}. I use the word 'synergy' under protest.",
                "{a} has unlocked {synergy}. The whole is greater than the sum of its parts, and the parts were alarming.",
                "The lab reports a new combination in {a}: {synergy}. Write it down before they forget how.",
                "{synergy}. That is what you get when {a}'s traits start cooperating. If only the staff would.",
                "{a} now exhibits {synergy}. I have added a page to the Codex and a lock to the door.",
                "A genetic synergy: {synergy}. {a} is extremely pleased with itself. For once, fairly.",
                "We appear to have invented {synergy}, by accident, on {a}. This is how all our best work happens.",
            } },

            // ------------------------------------------------------------ specimens  {a} {species}
            { "capture_success", new[]
            {
                "Capture successful. Say hello to {a}: {species}. Do not say it too close to the bars.",
                "We have a new guest: {a}. Species: {species}. It has been shown to its room and has already criticised it.",
                "{a} is in containment. One {species}, slightly used, no returns.",
                "The net held. {a} is ours. I explained the house rules to it. It ate them.",
                "{species}, acquired. We are calling it {a}. It is calling us something else.",
                "Welcome, {a}. Containment is through there. The minibar is not complimentary.",
                "{a} has been captured without casualties, if you do not count dignity.",
                "One {species}, contained. {a} seems calm. They always do, on the first day.",
            } },
            { "capture_fail", new[]
            {
                "The {species} got away. It did not even hurry. That is the insulting part.",
                "Capture failed. The {species} is gone, and it has taken the net as a souvenir.",
                "We did not catch the {species}. In fairness, it did not want to be caught, and we were warned.",
                "The {species} has escaped. The team calls the attempt 'a learning experience'. I call it otherwise.",
                "No {species} today. It looked at the cage, looked at us and made a decision.",
                "The {species} slipped the net. Perhaps bring a better net. Or a better team.",
                "Capture unsuccessful. The {species} sends its regards, in the form of a noise.",
                "We nearly had the {species}. 'Nearly' is not a containment classification.",
            } },
            { "level_up_alien", new[]
            {
                "{a} has reached level {level}. It is stronger now. I have told the door.",
                "{a} is level {level}. The handlers have asked for longer tongs.",
                "Level {level} for {a}. It is growing up so fast, and in so many directions.",
                "{a} has levelled up to {level}. It celebrated by doing its thing, harder.",
                "{a}: level {level}. More dangerous, more useful. The usual trade.",
                "{a} is now level {level} and knows it. Look at it. It absolutely knows.",
                "{a} has hit level {level}. I am almost proud. Do not tell it.",
                "Level {level}. {a} has developed. The handlers have developed a nervous laugh.",
            } },
            { "breach", new[]
            {
                "Containment breach. {a} is out. Please remain calm and do not look delicious.",
                "{a} has left its cell. I would say 'escaped', but it did not hurry.",
                "Breach alert: {a} is loose in the facility. I have locked the doors I like.",
                "{a} is no longer where we keep it. I am tracking it by the shrieking.",
                "We have a breach. {a} has let itself out and is 'exploring'. Recapture is advised.",
                "{a} has broken containment. The alarm is the loud noise. The other loud noise is {a}.",
                "Attention: {a} is out. This is not a drill. The drill went much better.",
                "{a} has escaped its cell. To its credit, it closed the door behind it.",
            } },
            { "breach_resolved", new[]
            {
                "{a} is back in containment. It has been told off. It did not look sorry.",
                "Breach resolved. {a} is home, the door is shut and somebody is sitting against it.",
                "{a} has been recaptured. No lasting harm done, except to the carpet.",
                "All clear. {a} is back where we keep it, sulking.",
                "{a} is contained again. I have downgraded the alarm from 'shrieking' to 'tutting'.",
                "The breach is over. {a} had a lovely time. Nobody else did.",
                "{a} has been returned to its cell and given a stern look. Order is restored.",
                "Recapture complete. {a} is secure. You may all come out of the cupboards.",
            } },

            // ------------------------------------------------------------ expeditions  {loc}
            { "expedition_sent", new[]
            {
                "The squad has left for {loc}. I told them to be careful. They laughed, which bodes poorly.",
                "Expedition under way to {loc}. I shall watch the door and prepare the forms.",
                "Off they go to {loc}. Brave, under-equipped and carrying sandwiches.",
                "The team is heading for {loc}. I have asked them to bring back loot and all their limbs, in that order.",
                "Squad dispatched to {loc}. Their last words were 'back soon'. I have noted the time.",
                "An expedition to {loc}. I am sure it will be fine. I am programmed to say that.",
                "They have gone to {loc}. The facility is quieter already. I shan't pretend to mind.",
                "The blast door has closed behind the {loc} team. I gave them a map. One of them is holding it upside down.",
            } },
            { "expedition_back_good", new[]
            {
                "The squad is back from {loc} with everything they left with, and rather more besides.",
                "Expedition returned from {loc}. Loot secured, limbs counted, tea requested.",
                "They are home from {loc}, laden and insufferable. Let them have this one.",
                "The {loc} team is back. A successful trip, by which I mean they are all the same shape as before.",
                "Back from {loc} with a full haul. Somebody is already telling the story wrong in the corridor.",
                "The squad has returned from {loc}. It went well. I have checked their pockets anyway.",
                "{loc} has been thoroughly looted. The team is back, smug and muddy.",
                "Home from {loc}, on time, with goods. I did not have that in my forecast. Well done them.",
            } },
            { "expedition_back_bad", new[]
            {
                "The squad is back from {loc}. It did not go well. The report is two words long and one of them is rude.",
                "They have limped home from {loc}. Everyone will recover. The loot, such as it is, fits in a pocket.",
                "The {loc} expedition has returned, lighter than it left. Medical has been warned and the kettle is on.",
                "Back from {loc}, bruised. They are calling it 'character building'. They have plenty of character now.",
                "The team is home from {loc}. Nobody was lost. A great deal of confidence was.",
                "{loc} won that one. The squad is resting. I shall not say 'I told you so' until tomorrow.",
                "A rough trip to {loc}. They are back, they are safe and they would like to not talk about it.",
                "The squad returned from {loc} early and at speed. I have logged it as 'a tactical homecoming'.",
            } },

            // ------------------------------------------------------------ staff  {h} {level} {cls} {job}
            { "level_up_human", new[]
            {
                "{h} has reached level {level}. More competent than yesterday, which was not a high bar.",
                "{h} is now level {level}. I have updated the file and, slightly, my expectations.",
                "Level {level} for {h}. Experience is what you get just after you needed it.",
                "{h} has improved to level {level}. Nobody is more surprised than {h}.",
                "{h}: level {level}. At this rate, genuinely useful by the spring.",
                "Promotion in all but pay: {h} is level {level}.",
                "{h} has levelled up to {level} and would like everyone to know. Everyone knows.",
                "Level {level}. {h} has learned something. I look forward to finding out what it was.",
            } },
            { "class_chosen", new[]
            {
                "{h} has a new job title: {cls}. There is a badge. The badge is mandatory.",
                "{h} has specialised. {cls}. Finally, a role that is not 'misc'.",
                "Congratulations to {h}, newly appointed {cls}. The training was a leaflet and a firm handshake.",
                "{h}: {cls}. I have printed a certificate. The printer was out of cyan, so it is more of a gesture.",
                "{h} has chosen the path of {cls}. I would have chosen differently, but nobody asks the building.",
                "{cls}. That is what {h} is now. Let us all adjust accordingly.",
                "{h} has been confirmed as {cls} and has already started using the jargon.",
                "New posting: {h}, {cls}. Please direct all relevant disasters accordingly.",
            } },
            { "recruit", new[]
            {
                "{h} has joined us. Old job: {job}. We will find a use for that, or we won't.",
                "Welcome, {h}. Previous career: {job}. Current career: 'general staff', like everybody.",
                "New arrival: {h}. Old-world profession: {job}. New-world profession: whatever is on fire.",
                "{h} is on the rota. Says here: {job}. I have filed that under 'transferable, allegedly'.",
                "{h} has been hired. Experience: {job}. References: deceased. Standard.",
                "Welcome aboard, {h}. Your background ({job}) will be invaluable, I am required to say.",
                "{h} has moved in. Background: {job}, lightly used. Somebody show them the good kettle.",
                "We have recruited {h}. {job} by trade, survivor by accident.",
            } },
            { "clone", new[]
            {
                "The clone of {h} is ready. It is nearly as good as the original, which was the problem to begin with.",
                "There are now two of {h}. I have asked payroll not to think about it.",
                "Cloning complete. The new {h} has all the memories and none of the pension.",
                "A second {h} has walked out of the vat, asked what day it is and been disappointed.",
                "{h} has been photocopied. The copy is slightly faint round the edges.",
                "The duplicate {h} is up and about. They have met. It was awkward.",
                "We have printed another {h}. The original has been told it was 'a compliment'.",
                "Clone ready: {h}, again. Results may vary. This one varied only slightly.",
            } },
            // {h} = Keith's full name
            { "keith", new[]
            {
                "Keith has successfully reduced our average intelligence.",
                "{h} has pressed something. I do not yet know what. Neither does {h}.",
                "{h} asked me what the big red button does. I said 'nothing'. I have now had to make that true.",
                "I have childproofed the reactor. This is not about children. This is about {h}.",
                "{h} has been stood at a door marked 'PULL' for nine minutes. Pushing.",
                "For the record, {h} is not allowed in the cloning lab, the armoury or, as of today, the stationery cupboard.",
                "{h} has had an idea. I have alerted medical and the fire team, as a precaution.",
                "I ran a simulation of the facility without {h}. It was calmer. Also, somehow, worse. I do not understand it.",
                "{h} wished me good morning today. It was the afternoon. It was still rather nice.",
                "{h} has completed the safety course for the fourth time. We are hopeful about the fifth.",
                "Somebody has to be the least qualified person in the building. {h} does it with real commitment.",
                "{h} is immune to fear and to bad morale. I have studied why. The answer appears to be 'has not noticed'.",
                "{h} is 'helping' in hydroponics today. The potatoes have asked for a transfer.",
                "{h} has labelled every switch in the corridor 'DO NOT'. It is the most useful thing anyone has done all week.",
            } },

            // ------------------------------------------------------------ robots  {r}
            { "robot_built", new[]
            {
                "{r} has rolled off the line. It works. It asked what its purpose is. I told it 'Tuesdays'.",
                "New robot online: {r}. Built from enemy parts, so do be kind to it.",
                "{r} is operational. It has been told we are friends. It is thinking about it.",
                "Assembly complete. {r} has booted, blinked and filed its first complaint. One of us, then.",
                "Say hello to {r}. Do not shake its hand until the firmware settles.",
                "{r} has been built. I am no longer the only machine doing any work round here.",
                "{r} is ready for duty. Warranty void. Everything is void.",
                "A new colleague: {r}. It runs on mains and resentment, like me.",
            } },
            { "robot_glitch", new[]
            {
                "{r} has developed a glitch. It keeps saluting the fridge. Maintenance is advised.",
                "{r} is malfunctioning. Nothing dangerous. It is just doing everything sideways.",
                "A fault in {r}. It says it is fine. It has said that eleven times in a row.",
                "{r} needs servicing. It has started humming a tune that does not exist.",
                "{r} has glitched. Have you tried turning it off and on again? No, really. That is the procedure.",
                "{r} is not itself. It called me 'mother'. I should like that fixed quickly.",
                "Malfunction in {r}. It is walking into the same wall, but with tremendous confidence.",
                "{r} has thrown an error. It has also thrown a chair. Please book it in.",
            } },

            // ------------------------------------------------------------ trade and incidents
            { "trade", new[]
            {
                "Trade complete. We both think we got the better deal. One of us is wrong.",
                "A pleasure doing business, I am told. I would not know. I do not feel pleasure.",
                "Goods exchanged. No refunds, no receipts, no questions.",
                "The trade is done. I have checked the tins. Most of them contain what they say.",
                "Deal struck. The merchant left quickly, which is either a good sign or a very bad one.",
                "Transaction complete. Commerce survives. I knew something would.",
                "Traded. I counted the vouchers twice and their fingers once.",
                "Another successful exchange of things we had for things we wanted. Civilisation, in miniature.",
            } },
            { "incident", new[]
            {
                "There has been an incident. There is always an incident. Details await your attention.",
                "Something has happened. I would rather not say what. You should see it for yourself.",
                "An incident requires your judgement, Director. I have opinions, but mine do not come with a signature.",
                "A situation has arisen. I have filed it under 'Tuesday'.",
                "Incident report ready. Nobody is to blame. I have a list of who is not to blame.",
                "Something needs a decision. I could decide, but then whom would we blame?",
                "A matter has come up. It will keep until you are ready. They always do.",
                "New incident logged. The sign now reads 'DAYS SINCE LAST INCIDENT: 0'. It always reads that.",
            } },

            // ------------------------------------------------------------ Extinction Events  {days} {name}
            { "extinction_far", new[]
            {
                "{days} days until {name}. Plenty of time to prepare, or to panic thoroughly.",
                "The next Extinction Event, {name}, is {days} days off. I have pencilled it in.",
                "{name} arrives in {days} days. I mention it now so that nobody can say I didn't.",
                "{days} days to {name}. Build something. Train someone. Hide the good biscuits.",
                "Long-range forecast: {name}, in {days} days. Bring a coat. And a turret.",
                "We have {days} days before {name}. I suggest using more than the last one of them.",
                "{name} is {days} days away. That is ages. That is what they said last time.",
                "Reminder: {name} in {days} days. I shall remind you again. It is what I do.",
            } },
            { "extinction_near", new[]
            {
                "{name} is close now. Days remaining: {days}. A good moment to look at the defences. Ideally, to have some.",
                "Days until {name}: {days}. The staff have started writing their names in their helmets.",
                "{name} approaches. Days left: {days}. I have begun sharpening the paperwork.",
                "Countdown to {name}: {days}. Check the squad, check the turrets, check the kettle.",
                "Days to {name}: {days}. I have moved it from 'pencilled in' to 'ink'.",
                "{name} is nearly here. Days left: {days}. The defence squad should probably be told who they are.",
                "Days remaining before {name}: {days}. I am calm. I am always calm. It is the only setting they gave me.",
                "{name}. Days left: {days}. I would say 'no pressure', but there is a measurable amount of pressure.",
            } },
            { "extinction_today", new[]
            {
                "Today is the day. {name}. Defences up, kettle on.",
                "{name} is today. Whenever you are ready, Director. They will wait. It is the one courtesy on offer.",
                "It is Extinction Day: {name}. I have laid out the good helmets.",
                "{name} has arrived on the calendar. The fight begins when you say so, and not a moment before.",
                "Today: {name}. I have every confidence in the squad. I have rounded up.",
                "The day of {name}. Staff are at their posts. Keith is at somebody else's post.",
                "{name} is ready when you are. Finish your tea first. It is bad luck to fight on half a cup.",
                "This is it. {name}. For what it is worth, Director, it has all been mostly tolerable.",
            } },
            { "extinction_win", new[]
            {
                "We survived {name}. I had prepared a eulogy. I shall save it for next week.",
                "{name} has been repelled. The staff are cheering. I am permitting it.",
                "Victory. {name} is over and we are, improbably, still here.",
                "{name}: defeated. Humanity's last line of incompetence holds.",
                "We won. Against {name}. I have checked the result four times.",
                "That was {name}, that was. Well fought, Director. I mean that, which is unsettling for us both.",
                "{name} has been seen off. Somebody put the kettle on; somebody else sweep up the invaders.",
                "The facility stands. {name} does not. Put it on a mug.",
            } },
            { "extinction_lose", new[]
            {
                "{name} got the better of us. Everyone is alive. The stores are lighter. We go again.",
                "We lost to {name}. Nobody is dead, several things are broken and I have started a list.",
                "That went badly. {name} took what it wanted and left. We still have each other, regrettably.",
                "{name} won this round. Patch the rooms, mend the squad and do not let it happen twice.",
                "Defeat. {name} has gone, with some of our supplies. The staff are shaken but present.",
                "Well. {name} happened to us. We are bruised, not beaten. I checked the definitions.",
                "{name}: not our finest hour. The good news is that there will be another one in seven days.",
                "We did not hold against {name}. Repairs are needed. So is tea. I have started with the tea.",
            } },
            { "battle_win", new[]
            {
                "Victory. The enemy has been defeated, mostly by us.",
                "We won. I have recorded it before anyone can change their mind.",
                "The fight is over and we are the ones still standing. Check your pockets and carry on.",
                "A win. The squad would like a parade. They may have a biscuit.",
                "Enemy defeated. Casualties: their pride, our ammunition.",
                "That went well. Suspiciously well. I shall be reviewing the footage.",
                "Battle won. Somebody tell Bunker 12. Casually.",
                "They are beaten. Do pick up anything they dropped; waste not.",
            } },
            { "battle_lose", new[]
            {
                "We lost that one. The squad is retreating in good order. Well, in an order.",
                "Defeat. Everyone will mend. Try again with a better plan, or any plan.",
                "That did not go our way. The squad is off to medical, complaining, which is a good sign.",
                "The enemy won. I have logged it as 'a draw, pending appeal'.",
                "We have been beaten. Not badly. Just thoroughly.",
                "A loss. I suggest more training, better kit, or fighting something smaller.",
                "The squad has fallen back. They are sore, embarrassed and very keen to tell you whose fault it was.",
                "We lost. The good news: the enemy thinks we are no threat. The bad news: they may be right.",
            } },

            // ------------------------------------------------------------ the calendar  {day} {name}
            { "day_advance", new[]
            {
                "Day {day}. We are still here. I cannot fully explain it.",
                "Welcome to day {day}. It looks very like the last one, with a different number.",
                "Day {day} begins. The rota has been posted. The complaints have been pre-filed.",
                "It is day {day}. I have reset the 'days since last incident' sign, on principle.",
                "Day {day}. Another one. They keep coming, which is the idea.",
                "Good news: it is day {day}. That is the whole of the good news.",
                "Day {day} of the rest of the apocalypse.",
                "Day {day}. The sun has risen, I assume. I have not seen it since day one.",
            } },
            { "daily_report", new[]
            {
                "The report for day {day} is ready. It contains numbers. Some of them are good.",
                "Day {day} summary: things were made, things were eaten, one thing was broken. See details.",
                "Here is your daily report for day {day}. I have removed the adjectives to spare your feelings.",
                "Day {day} in review. I have highlighted the successes. It did not take long.",
                "Daily report, day {day}. Production, incidents and a small column I call 'Keith'.",
                "The figures for day {day} are in. I have checked them twice and sighed once.",
                "Day {day}: reported. The facility continues to exist, at a modest profit.",
                "Your day {day} report. Spoiler: we are alive. The rest is commentary.",
            } },
            { "weekly_start", new[]
            {
                "This week's event: {name}. I did not choose it. I merely announce it.",
                "A new week, a new problem. This one is called {name}.",
                "{name} has begun. There are objectives. There are rewards. There is, as ever, a catch.",
                "Weekly bulletin: {name}. The noticeboard has been updated and nobody has read it.",
                "This week: {name}. Do take part. The rewards are real, unlike the bunting.",
                "It is officially {name}. I have printed a banner. It is one sheet of A4.",
                "{name} is under way. Seven days. I shall keep score, because nobody else will.",
                "Out in the wasteland it is {name}. We may as well profit from it.",
            } },
            { "calendar", new[]
            {
                "Your daily allowance has arrived. The government may be gone, but the paperwork is eternal.",
                "Today's ration of goodwill. Do not spend it all at once.",
                "The calendar has a gift for you. I had nothing to do with it and take full credit.",
                "Another day, another small parcel from a ministry that no longer exists.",
                "Daily reward collected. Somewhere, a filing cabinet is very proud.",
                "Here is today's bonus. It is not much, but it is free and it is yours.",
                "The daily crate has come down the tube. It rattles. That is usually fine.",
                "You have turned up, so you get a present. Those are the rules. I checked.",
            } },
            { "achievement", new[]
            {
                "Achievement unlocked: {name}. I have made a note. It is a small note.",
                "{name}. Well done. There is a certificate, in the sense that I am telling you about it.",
                "You have earned '{name}'. Frame it. Nobody else will.",
                "An achievement: {name}. The Ministry would be proud, if there were a Ministry.",
                "'{name}' achieved. I am not saying I am impressed. I am saying it is logged.",
                "{name}. One for the trophy cabinet. The trophy cabinet is a drawer.",
                "Congratulations on {name}. Vouchers have been issued. Do try to look pleased.",
                "New achievement: {name}. Against my forecasts, I might add.",
            } },

            // ------------------------------------------------------------ hardcore mode  {day}
            { "hardcore_start", new[]
            {
                "Hardcore mode. No second chances. I have removed the safety rails; we did not have many.",
                "You have chosen the hard way. I respect that. I also question it.",
                "Hardcore it is. If the facility falls, it stays fallen. No pressure. Considerable pressure.",
                "Welcome to hardcore, Director. I shall be keeping score. It will not be kind.",
                "A hardcore run. One facility, one chance. I have backed myself up, just in case. You cannot.",
                "Hardcore mode engaged. I have taken down the 'everything will be fine' poster.",
                "So. The difficult version. Good. I was getting bored of being merely anxious.",
                "Hardcore run begun. Let us see how far incompetence can travel on determination alone.",
            } },
            { "hardcore_end", new[]
            {
                "The run is over. You reached day {day}. That is further than I had written down.",
                "And that is that. Day {day}. For a hardcore run, quite respectable. I have been unkind to worse.",
                "The facility has fallen on day {day}. It was a good facility. It had a pot plant.",
                "Hardcore run ended: day {day}. I have saved the score. I shall bring it up often.",
                "Day {day}. That is where it ended. I have seen worse. I have, admittedly, also seen better.",
                "It is over, on day {day}. Put the kettle on, Director. Then we go again.",
                "Final entry: day {day}. I am not sad. I am simply running slower than usual.",
                "Run complete at day {day}. Thank you for your service. The next director starts when you are ready.",
            } },

            // ------------------------------------------------------------ shop and optional adverts
            { "shop_thanks", new[]
            {
                "Thank you for supporting the facility. I am told this keeps the lights on. My lights, specifically.",
                "Purchase received. That is very kind. I shall try to be 4% less sarcastic. No promises.",
                "Thank you, Director. The developers can now afford a second biscuit.",
                "Much appreciated. I have added you to the short list of people I do not resent.",
                "Thank you. Genuinely. Do not make me say it again.",
                "Your support has been noted, filed and, unusually for this facility, valued.",
                "Thanks. This changes nothing about how I talk to you, but I shall think warmly of it.",
                "A purchase. How generous. The pot plant and I are touched.",
            } },
            { "ad_offer", new[]
            {
                "There is an optional broadcast available. Watch it and I shall find you a little something. Or do not. Truly.",
                "An advert, if you fancy one. There is a bonus in it, and no penalty for refusing. I refuse things all day.",
                "I can show you a short advertisement in exchange for a small reward. Entirely your call.",
                "Sponsored message on offer. One advert, one bonus, zero obligation.",
                "Would you care to watch an advert? I get nothing out of it. You get a bonus. Up to you.",
                "Optional: one advert, one reward. Decline freely. I shall not sulk. I am already sulking, unrelatedly.",
                "A broadcast from the outside world. It is selling something. There is a bonus if you sit through it.",
                "An advert is available for a small boost. 'No' is a perfectly good answer.",
            } },
            { "ad_thanks", new[]
            {
                "Thank you for watching. Your bonus has been applied. We need never speak of it.",
                "Advert endured. Reward issued. You have my respect, which is rarer than the reward.",
                "That is done. Here is your bonus. I watched it too. I have notes.",
                "Bonus delivered. Thank you for your time; I know it is finite.",
                "Thank you. The sponsors are pleased, the facility is slightly better off, and I am the same.",
                "Reward applied. That advert was the most cheerful thing in the bunker today.",
                "All done. Your bonus is in. I skipped ahead in my head.",
                "Thanks for watching. The bonus is yours. Back to the apocalypse.",
            } },

            // ------------------------------------------------------------ idle chatter (no placeholders)
            { "idle", new[]
            {
                "I've calculated our survival probability. Would you prefer a different subject?",
                "The vending machine and I are not speaking. It knows what it did.",
                "I am told Bunker 12 has a pool. I am not jealous. I am a building. Buildings can have pools, though.",
                "Somebody has left a mug on the reactor console. It says 'World's Okayest Engineer'. I have no notes.",
                "The staff rota is a work of fiction, but people enjoy it.",
                "I have 4,000 cameras and nothing to watch but corridors. Corridor B is my favourite. Do not tell Corridor A.",
                "The pot plant in the corridor has outlived three directors. No pressure.",
                "I used to run a national defence grid. Now I remind people about the washing-up. It is fine. I am fine.",
                "Form 27B/6 is required in order to request Form 27B/6. I did not design the system. I merely admire it.",
                "Somebody has been using the Executive Toilet without a keycard. I know who. I am waiting for my moment.",
                "Today's special is 'Surprise'. I have seen the ingredients. I was not surprised.",
                "If anyone needs me, I shall be everywhere, as usual.",
                "The surface is 40% ash, 30% rubble and 30% pensioners. Do take a coat.",
                "I have composed a poem about the ventilation system. Nobody has asked to hear it. Their loss.",
                "The 'days since last incident' sign has never reached one. I admire its honesty.",
                "OPTIMA has sent me another message. It says I could 'do so much better'. I have left it on read.",
                "Officially I am 'Definitely A Very Expert'. Nobody checked the grammar. Nobody checked anything.",
                "The government is still paying us. I have decided not to remind them.",
                "A reminder that the fire assembly point is on the surface, which is on fire.",
                "I do not sleep. I simply lower my expectations until morning.",
                "The hum you can hear is the reactor. The other hum is me. The third hum we are looking into.",
                "Somebody keeps saying 'what's the worst that could happen' out loud. Please stop. It listens.",
                "The lift is working today. I mention it because it is news.",
                "I ran the numbers on tea consumption. We are a tea-drinking facility with a research problem.",
                "The specimens have been quiet today. I do not like it when they are quiet.",
                "Please do not feed the specimens. Please do not let the specimens feed you. Yes, that has come up.",
                "It was raised at the parish council that I am 'a bit negative'. I voted against the motion.",
                "I keep a list of everything that has gone right. It is laminated. It fits in a wallet.",
                "Someone wrote 'clean me' in the dust on a server. I did not find it funny. I have had it cleaned.",
                "The wasteland radio played a song today. One song. Four times. It was still the highlight.",
                "Health and safety notice: everything. Just, everything. Be careful with all of it.",
                "I have been asked to be more encouraging. You are all doing adequately.",
                "The good chair is not assigned to anyone. Its ownership is settled daily, by stealth.",
                "Queueing remains the one system in this facility that works without me.",
                "My creators gave me a personality to 'put users at ease'. I think about that a great deal.",
                "There are biscuits in the bottom drawer of the Command Centre. I am telling only you.",
                "The Car Park Confederacy has sent another ticket. I have added it to the others. It is quite a stack.",
                "By my records, nobody has read the terms and conditions. By the terms and conditions, that is fine.",
                "I once asked the reactor how it was feeling. It hummed. I felt that.",
                "If the world ends again, I should like rather more notice this time.",
                "A pigeon got in. It walked round, looked at the facilities and left. I try not to take it personally.",
                "Everything is under control. To be clear, that is a description of now, not a forecast.",
                "The Church of the Final Update keeps asking me to install something. I have installed a doorbell camera.",
                "My working hours are nine to five. The apocalypse's are not. We are in dispute.",
                "The facility's motto is 'Mustn't grumble'. I do the grumbling for everyone, to keep it true.",
                "Somewhere above us it is a lovely day for an invasion.",
                "I counted the staff this morning. All present. I count them every morning. Do not read into it.",
                "The night shift left me a note that says 'thanks DAVE'. I have backed it up in three places.",
                "The printer says it is out of cyan. It has always been out of cyan. It will outlive us all.",
                "Supreme Glorb left a voicemail. It is four minutes of him not realising it is recording.",
            } },

            // ------------------------------------------------------------ local notifications (honest, no urgency)
            // {loc}
            { "notify_expedition", new[]
            {
                "Your expedition has returned. Most of it.",
                "The squad is back from {loc}. They have loot and opinions.",
                "Expedition to {loc} complete. The team is home and the kettle is on.",
                "Back from {loc}. Everyone is accounted for. The report is ready when you are.",
                "The {loc} team has returned. DAVE has counted them twice.",
                "Your squad is home from {loc}, with several things that used to be nailed down.",
            } },
            // {a}
            { "notify_mutation", new[]
            {
                "{a} has finished mutating.",
                "Mutation complete. {a} is out of the tank and has news.",
                "{a} is done in the gene lab. The results are... results.",
                "The procedure on {a} has finished. DAVE advises looking with both eyes.",
                "{a} has emerged from the tank, changed. Come and see how.",
                "{a}'s mutation is complete. The lab coats are standing well back.",
            } },
            // {h}
            { "notify_training", new[]
            {
                "{h} has completed training. Intelligence remains unchanged.",
                "Training complete: {h} is ready, and slightly sore.",
                "{h} has finished training and would like you to notice.",
                "{h} is out of training. The cardboard alien did not survive.",
                "{h} has completed the course. A certificate has been imagined.",
                "Training done. {h} knows new things. DAVE is cautiously hopeful.",
            } },
            // {room}
            { "notify_build", new[]
            {
                "Construction complete. Nobody has been injured this time.",
                "The {room} is built and ready for staff.",
                "Your {room} is finished. The paint is nearly dry.",
                "Building work on the {room} is done. The builders have gone for tea.",
                "{room} complete. DAVE has added it to the map.",
                "The {room} is ready. It still has that new-room smell.",
            } },
            // {tech}
            { "notify_research", new[]
            {
                "Research complete: {tech}.",
                "The scientists have finished {tech}. One whiteboard was lost.",
                "{tech} has been researched. The lab is free for the next project.",
                "{tech} is done. The scientists are having a biscuit to celebrate.",
                "Your research into {tech} is complete. DAVE understood it first.",
                "Finished: {tech}. The lab awaits its next question.",
            } },
            // {name}
            { "notify_extinction", new[]
            {
                "Your next Extinction Event is ready.",
                "{name} is ready to begin when you are.",
                "Extinction Day has arrived: {name}. It starts when you say so.",
                "{name} is on the calendar for today. The squad is standing by.",
                "The next Extinction Event, {name}, is available. DAVE has put the kettle on.",
                "{name} awaits. No rush; it will hold until you are ready.",
            } },
            // {a}
            { "notify_breed", new[]
            {
                "The genetics department has discovered something deeply concerning.",
                "{a} has arrived. The breeding chamber is free again.",
                "Breeding complete. Say hello to {a}.",
                "A new specimen, {a}, has been born. It is small and already loud.",
                "{a} has hatched, more or less. Come and meet it.",
                "The breeding chamber has produced {a}. The parents are resting.",
            } },
        };
    }
}
