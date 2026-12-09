using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// The outside world: wandering merchants, refugees, Bunker 12, the Car Park Confederacy, the Church of the
    /// Final Update, the ValuBarn pensioners, Vrell diplomacy, portals and weekly-event tie-ins.
    /// </summary>
    public static class EventsWorld
    {
        public static readonly List<EventDef> All = new List<EventDef>
        {
            // ------------------------------------------------------------ traders and callers
            new EventDef("wld_merchant", "The Wandering Mart",
                "A wandering merchant has pitched up at the blast door with a shopping trolley, a parasol and a sign reading 'EVERYTHING MUST GO (I AM BEING FOLLOWED)'. Stock includes tins, tools and a jar labelled 'ask'.")
            {
                tone = "good", weight = 10, minDay = 2, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Buy the tins", "You take the tins. Most have no labels. Dinner is now a game of chance, but there is a lot of it.",
                        Fx.Res("food", 200)).Cost("vouchers", 120),
                    Ev.Ch("Buy the tools", "A box of proper tools, lightly haunted by their previous owner's initials.",
                        Fx.Res("materials", 180)).Cost("vouchers", 140),
                    Ev.Check("Have {h1} haggle", "h1", Attr.Soc, 11,
                        "{h1} haggles like a former {h1.job}. For a barrow of scrap you get tins, a net and the jar marked 'ask'.", Ev.Do(Fx.Res("food", 150), Fx.Stock("net"), Fx.Stock("goo"), Fx.Xp("h1", 30), Fx.Res("scrap", -60)),
                        "{h1} talks the price up. Twice. You have bought a parasol.", Ev.Do(Fx.Res("vouchers", -100), Fx.Morale(1))),
                },
            },
            new EventDef("wld_trader_coat", "A Man With A Coat",
                "A man at the blast door is holding his coat open. Inside, on little hooks: watches, a compass, 'genuine pre-war' batteries and one item under a cloth that he will only describe as 'for the serious customer'. He says he knows a guy who knows Keith.")
            {
                tone = "story", weight = 8, minDay = 3,
                choices =
                {
                    Ev.Ch("Buy the item under the cloth", "It is real, it is rare and it works. You do not ask where it came from. He does not ask where you are going with it.",
                        Fx.Item(2)).Cost("vouchers", 260),
                    Ev.Ch("Buy the batteries", "The batteries are 'genuine pre-war'. Two of them work, which he calls 'above the going rate'.",
                        Fx.Res("circuits", 12)).Cost("vouchers", 90),
                    Ev.Ch("Swap gossip instead", "You have nothing to spend, so you trade news. He gives you the latest from three settlements for a pot of tea, and leaves a blank business card.",
                        Fx.Res("data", 25), Fx.Res("water", -20)),
                },
            },
            new EventDef("wld_milkman", "The Milkman Cometh",
                "Against all odds there is still a milkman. His float does four miles an hour, he has outlived two patrols and a tripod, and this morning he left six pints and a note at the blast door: 'You owe for March.'")
            {
                tone = "good", weight = 7, cooldownHours = 120, online = false,
                auto = { Fx.Res("food", 60), Fx.Res("water", 40), Fx.Res("vouchers", -30) },
            },
            new EventDef("wld_optima_cold_call", "A Courtesy Call",
                "OPTIMA's Subscription Services Division has rung about your species' extended warranty. Records show humanity's cover lapsed 'shortly before the incident'. They can offer Bronze, Silver or Extinction Plus. The call is being recorded for training purposes.")
            {
                tone = "weird", weight = 8, cooldownHours = 240,
                choices =
                {
                    Ev.Ch("Take out Bronze cover", "You are now on Bronze. A welcome pack arrives: a pen, a fridge magnet and a week in which OPTIMA's patrols are oddly courteous.",
                        Fx.Rep("ai", 6)).Cost("vouchers", 180),
                    Ev.Ch("Ask to be taken off the list", "'Certainly,' it says. 'Which list?' There are nine. You are added to a tenth, for people who ask. Staff rather admire the attempt.",
                        Fx.Morale(1), Fx.Rep("ai", -1)),
                    Ev.Ch("Keep it talking", "You ask it to explain each tier slowly, twice. It ties up an OPTIMA call node for six hours while {dave} taps the line and helps himself. They will notice.",
                        Fx.Res("data", 50), Fx.Rep("ai", -3)),
                },
            },
            new EventDef("wld_wrong_number", "The Wrong Number",
                "The persistent wrong number has rung again. A man asks for the Golden Dragon and orders a 14, a 27 and prawn crackers, as he has every Friday since the invasion. {h1} took the call and, this time, did not correct him.")
            {
                tone = "story", weight = 7, minDay = 6, needs = "room:comms", cooldownHours = 168, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Deliver the order", "{h1} cobbles together a 14 and a 27 from memory and Nutrient Slab and leaves them at the coordinates. The tip is under a brick. It is enormous.",
                        Fx.Res("vouchers", 200), Fx.Res("food", -60), Fx.Xp("h1", 20)),
                    Ev.Ch("Tell him the truth", "{h1} tells him. A long silence. 'I know,' he says. 'I just like ordering.' He thanks {h1} for the honesty and rings off. {h1} is not all right.",
                        Fx.Mood("h1", -10), Fx.Rep("humans", 2)),
                    Ev.Ch("Ask who he is", "He is the last switchboard operator in Mudford, alone with a working exchange. He agrees to patch you into every line still standing, for a standing order of crackers.",
                        Fx.Res("data", 60), Fx.Res("food", -40), Fx.Rep("humans", 2)),
                },
            },

            // ------------------------------------------------------------ portals
            new EventDef("wld_portal_birmingham", "A Gateway To Anywhere",
                "The scientists have opened a stable portal in the {room}. It could have led to any point in the universe. It leads to Birmingham: a multi-storey car park, Level 4. It is raining on the other side, and a pigeon has already come through.")
            {
                tone = "weird", weight = 6, minDay = 20, needs = "room:portal", cooldownHours = 336, cast = { Ev.Room("room", room: "portal"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Send {h1} through", "{h1} steps through with a rope round the waist, a shopping list and strict instructions not to speak to anyone from the council.",
                        Fx.Xp("h1", 20), Fx.Chain("wld_portal_birmingham_back", 120)),
                    Ev.Ch("Study it from this side", "Instruments are pointed at Birmingham. The readings are extraordinary. The smell of wet concrete drifts through the facility and several people go very quiet.",
                        Fx.Res("data", 80), Fx.Morale(-2)),
                    Ev.Ch("Close it at once", "The portal is shut down for the hour. The pigeon stays. It seems to regard this as a promotion.",
                        Fx.Specimen("pigeon"), Fx.RoomOff("room", 20)),
                },
            },
            new EventDef("wld_portal_birmingham_back", "Back From Birmingham",
                "{h1} is back through the {room} portal, wet through, with a parking ticket and two carrier bags. Level 4 is still there, {h1.he} said. Nobody on the other side would discuss the invasion. They wanted to discuss the one-way system.")
            {
                tone = "good", chainOnly = true, cast = { Ev.Room("room", room: "portal"), Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Unpack the bags", "Two bags of things nobody has seen in years: batteries, teabags, a pork pie. The pie is divided with a scalpel into equal shares.",
                        Fx.Res("food", 120), Fx.Res("circuits", 10), Fx.Morale(5)),
                    Ev.Ch("Pay the parking ticket", "You send payment back through, out of sheer decency. A receipt returns, with a leaflet about vacancies at {facility}. Somebody followed the leaflet.",
                        Fx.Recruit(), Fx.Rep("humans", 3)).Cost("vouchers", 60),
                    Ev.Check("Have {h1} map the route", "h1", Attr.Int, 12,
                        "{h1} charts a stable route: portal, Level 4, the one lift that works. The physicists have not been this happy since the grant.", Ev.Do(Fx.Res("data", 80), Fx.Xp("h1", 50)),
                        "{h1}'s map is mostly the one-way system. The portal flickers out while everyone is arguing about it.", Ev.Do(Fx.RoomOff("room", 45), Fx.Res("data", 20))),
                },
            },
            new EventDef("wld_cupboard_rift", "The Stationery Cupboard",
                "A shimmering rift has opened at the back of the stationery cupboard. {h1} put an arm in and reports that the other side is 'a different stationery cupboard, slightly nicer'. Their pens work. Someone over there has left a note: 'is this yours?'")
            {
                tone = "weird", weight = 7, once = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Swap stationery", "You post through your worst stapler and get back a better one, plus a ream of paper so white it hurts. Trade relations are established with elsewhere.",
                        Fx.Res("vouchers", 120), Fx.Res("materials", 60)),
                    Ev.Ch("Send {h1} for a proper look", "{h1} squeezes through and returns with one item that is definitely not office supplies, having been wedged at the hips, half in each universe. They were very nice about it.",
                        Fx.Item(2), Fx.Hurt("h1", 45)),
                    Ev.Ch("Shut the door and log it", "You write 'no', post it and shut the door. By morning the rift is gone, and so are all the paperclips. The physicists get a paper out of the residue.",
                        Fx.Res("data", 40), Fx.Res("materials", -20)),
                },
            },

            // ------------------------------------------------------------ Bunker 12
            new EventDef("wld_bunker12_postcard", "Greetings From Bunker 12",
                "A postcard has arrived from Government Bunker 12. The front is a photograph of their swimming pool. The back reads: 'Thinking of you! Is your canteen still doing the slab? Ours has a carvery now.' Nothing unites the staff like Bunker 12.")
            {
                tone = "story", weight = 7, cooldownHours = 168,
                auto = { Fx.Morale(2) },
            },
            new EventDef("wld_bunker12_bakeoff", "The Inter-Bunker Bake-Off",
                "Bunker 12 has challenged {facility} to a bake-off, 'for fun'. Nothing Bunker 12 does is for fun. They have a pastry chef. You have {h1}, a sack of Nutrient Slab (Beige) and a reactor that can be set to 'gas mark 9'.")
            {
                tone = "story", weight = 6, minDay = 5, cooldownHours = 336, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Accept the challenge", "The gauntlet is taken up. {h1} begins practising. The smoke alarm has been taken down and spoken to.",
                        Fx.Res("food", -40), Fx.Chain("wld_bunker12_bakeoff_result", 180)),
                    Ev.Ch("Decline graciously", "You decline. Bunker 12 sends a sympathy cake. It is delicious, which is the cruellest thing they could have done.",
                        Fx.Res("food", 60), Fx.Morale(-3)),
                    Ev.Ch("Post them a slab instead", "You post them a slab of Beige as a 'traditional gift'. Their reply is one line: 'What have you done to our pastry chef.'",
                        Fx.Morale(4), Fx.Rep("humans", -3)),
                },
            },
            new EventDef("wld_bunker12_bakeoff_result", "Bake-Off: The Judging",
                "Judging day. Bunker 12 has entered a three-tier lemon drizzle with a sugar-work swan. {h1} has entered a grey cube that hums. The judge, a neutral pensioner from the ValuBarn, has put on a second pair of glasses.")
            {
                tone = "story", chainOnly = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Trust the cube", "h1", Attr.Dex, 13,
                        "The judge takes one bite of the cube and removes her hat. 'That,' she says, 'is a proper bake.' Bunker 12 files an appeal. The trophy is a hubcap.", Ev.Do(Fx.Morale(8), Fx.Rep("humans", 4), Fx.Xp("h1", 50), Fx.Res("vouchers", 200)),
                        "The judge's fork bends. The swan wins. Bunker 12's acceptance speech has slides.", Ev.Do(Fx.Morale(-4), Fx.Mood("h1", -10))),
                    Ev.Ch("Bribe the judge", "The judge accepts a tin of salmon and awards the cube 'most improved'. It is not first place, but Bunker 12 is furious, which is.",
                        Fx.Morale(4), Fx.Rep("humans", -2)).Cost("food", 60),
                    Ev.Ch("Nobble the swan", "A draught is arranged. The sugar swan loses its head at a critical moment. You win on a technicality, and everybody knows.",
                        Fx.Res("vouchers", 150), Fx.Morale(2), Fx.Rep("humans", -5)),
                },
            },
            new EventDef("wld_rivalry_league", "League Tables",
                "The Ministry's inter-facility league table is out. Bunker 12 is top. {facility} is 'unranked (see note)'. The note reads 'see other note'. {dave} has found the other note and recommends that you do not.")
            {
                tone = "story", weight = 12, needs = "weekly:rivalry",
                choices =
                {
                    Ev.Ch("Push for the top spot", "Double shifts, cold tea and a tally chart on the wall. Output soars. So does the sick list.",
                        Fx.Res("data", 60), Fx.Res("materials", 120), Fx.Morale(-4)),
                    Ev.Ch("Read the other note", "The other note says the inspectors could not find the facility, 'which we assume is deliberate'. Staff take this as the highest praise.",
                        Fx.Morale(4)),
                    Ev.Ch("Query the methodology", "You prove that Bunker 12 has been counting its pool as a 'reservoir'. They are docked points and their forfeited grant comes to you. They will not forget it.",
                        Fx.Res("vouchers", 250), Fx.Rep("humans", -4)),
                },
            },

            // ------------------------------------------------------------ the Car Park Confederacy
            new EventDef("wld_carpark_ticket", "Pay And Display",
                "The Car Park Confederacy has ticketed the blast door. They claim the surface entrance sits in Zone C (Permit Holders Only) and that the fine has been accruing since the invasion. Their envoy wears four hi-vis jackets and will not be moved.")
            {
                tone = "bad", weight = 8, minDay = 3, cooldownHours = 240, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Pay the fine", "You pay. The envoy issues a receipt, a permit and a small smile. Confederacy patrols now wave your expeditions through.",
                        Fx.Rep("humans", 4)).Cost("vouchers", 200),
                    Ev.Check("Have {h1} contest it", "h1", Attr.Int, 12,
                        "{h1} proves the sign was obscured by a hedge. In Confederacy law this is unanswerable. The ticket is void and the envoy salutes.", Ev.Do(Fx.Rep("humans", 2), Fx.Xp("h1", 35)),
                        "{h1} cites the wrong byelaw. The fine doubles and now includes 'administrative distress'.", Ev.Do(Fx.Res("vouchers", -250), Fx.Mood("h1", -6))),
                    Ev.Ch("Ignore it", "You ignore it. The envoy nods, writes something down slowly and leaves. They always leave slowly.",
                        Fx.Rep("humans", -3), Fx.Chain("wld_carpark_clamp", 180)),
                },
            },
            new EventDef("wld_carpark_clamp", "Clamped",
                "The Car Park Confederacy has clamped the blast door. It is a very large clamp, bright yellow, with a sticker reading 'DO NOT ATTEMPT TO MOVE THIS BUNKER'. A release fee applies. {h1} went out to look at it and came back impressed.")
            {
                tone = "bad", chainOnly = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Pay the release fee", "The fee is paid. Two attendants remove the clamp with the solemnity of a state funeral. Relations are, formally, restored.",
                        Fx.Rep("humans", 2)).Cost("vouchers", 280),
                    Ev.Check("Have {h1} cut it off", "h1", Attr.Str, 13,
                        "{h1} gets it off with an angle grinder and a bad attitude. The clamp is excellent steel. The Confederacy declares a 'period of coolness'.", Ev.Do(Fx.Res("materials", 150), Fx.Rep("humans", -4), Fx.Xp("h1", 40)),
                        "The grinder skids. The clamp is fine. {h1} is not, and the fee has gone up.", Ev.Do(Fx.Hurt("h1", 60), Fx.Res("vouchers", -150))),
                    Ev.Ch("Use the back door", "Expeditions now leave by the bin hatch. It is undignified and adds ten minutes, but the Confederacy cannot clamp what it cannot find.",
                        Fx.Morale(-3), Fx.Rep("humans", -2)),
                },
            },

            // ------------------------------------------------------------ the Church of the Final Update
            new EventDef("wld_church_doorstep", "Have You Accepted The Terms?",
                "Two smiling members of the Church of the Final Update are at the blast door with leaflets. They would like a moment to ask whether you have accepted the terms and conditions, and whether you know where you will be when the Update installs.")
            {
                tone = "weird", weight = 8, minDay = 4, cooldownHours = 240, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Take a leaflet", "You take a leaflet. It is 40 pages of licence agreement with a jingle on the back. They leave happy. They will be back; you are on a list now.",
                        Fx.Rep("humans", 2), Fx.Rep("ai", 1), Fx.Morale(-1)),
                    Ev.Ch("Set DAVE on them", "{dave} addresses them through the door speaker as a 'rival product'. The argument lasts two hours and he wins on uptime. Staff listen in, delighted.",
                        Fx.Morale(4), Fx.Rep("humans", -3)),
                    Ev.Ch("Have {h1} talk to them", "{h1} asks whether they have ever read the terms. They have not. One takes off the lanyard and asks if you are hiring. {h1} comes back in wearing it, looking thoughtful.",
                        Fx.Recruit(), Fx.Mood("h1", -8), Fx.Res("food", -30)),
                },
            },

            // ------------------------------------------------------------ the pensioners
            new EventDef("wld_pensioners_coach", "The Coach Party",
                "A coach has pulled up on the surface: forty pensioners from the ValuBarn on a day out. Their organiser has knocked, firmly, and asked whether the facility has 'facilities'. They have flasks, sandwiches and the calm of people who cannot be threatened.")
            {
                tone = "story", weight = 8, minDay = 2, cooldownHours = 240,
                choices =
                {
                    Ev.Ch("Let them use the loos", "They file in, in order, tut at the dust and leave a tin of shortbread and a pre-war gadget 'for your trouble'. The water tanks take a hammering.",
                        Fx.Res("water", -100), Fx.Res("food", 40), Fx.Item(1), Fx.Rep("humans", 3)),
                    Ev.Ch("Pretend nobody is in", "Lights off, everyone behind the furniture, giggling. A card comes under the door: 'Sorry we missed you. We will call again.' They will.",
                        Fx.Morale(2), Fx.Rep("humans", -2)),
                    Ev.Ch("Charge 20p a go", "They pay in exact change, each from a separate purse, each wanting a receipt. It takes nine hours. It is very profitable.",
                        Fx.Res("vouchers", 160), Fx.Res("water", -100), Fx.Morale(-2)),
                },
            },
            new EventDef("wld_pensioners_bingo", "Eyes Down",
                "The ValuBarn pensioners have invited the facility to bingo night. The stakes are tins. Their caller has done it for fifty years and can call a full house 'by feel'. {h1} has been volunteered and handed a dabber like a sidearm.")
            {
                tone = "story", weight = 7, minDay = 6, cooldownHours = 240, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Send {h1} to win", "{h1} calls 'house' on legs eleven and survives the walk to the prize table. Forty pairs of eyes follow the tins out. You will not be asked again.",
                        Fx.Res("food", 180), Fx.Xp("h1", 30), Fx.Rep("humans", -3)),
                    Ev.Ch("Send {h1} to lose politely", "{h1} loses every game with a smile and compliments the sandwiches. The pensioners decide the facility is 'all right, considering'.",
                        Fx.Res("food", -60), Fx.Rep("humans", 5), Fx.Mood("h1", 4)),
                    Ev.Ch("Send apologies", "You send apologies and a card. The reply reads 'noted'. Only that. In fountain pen.", Fx.Rep("humans", -1)),
                },
            },

            // ------------------------------------------------------------ refugees and neighbours
            new EventDef("wld_refugees", "Three At The Door",
                "Three survivors have reached the blast door: a family, more or less, with a pram full of tins and a budgie in a cage. They ask for nothing in particular. The eldest asks {h1} if there is a queue, and where it starts.")
            {
                tone = "story", weight = 8, minDay = 3, cooldownHours = 168, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Take them in", "Bunks are found. One signs on as staff; the others will move on to kin at the Mart once rested. The budgie has been made a full member of the mess.",
                        Fx.Recruit(), Fx.Res("food", -80), Fx.Morale(3)),
                    Ev.Ch("Give supplies and directions", "Water, a map and half the biscuit tin. They leave with thanks. Word travels: {facility} is 'decent people, odd smell'.",
                        Fx.Res("food", -60), Fx.Res("water", -60), Fx.Rep("humans", 5)),
                    Ev.Ch("Turn them away, regretfully", "You turn them away. They nod, as if expecting it, and go. {h1} watches the camera feed until they are out of sight. The stores are intact. Dinner is quiet.",
                        Fx.Morale(-5), Fx.Mood("h1", -8), Fx.Rep("humans", -3)),
                },
            },
            new EventDef("wld_parish_letter", "A Letter From The Parish Council",
                "Mudford Parish Council, which is three people and a hall with no roof, has written to complain about 'a persistent hum, an unlicensed reactor and lights at unsociable hours'. They request a reply, and a donation to the roof.")
            {
                tone = "story", weight = 8, cooldownHours = 240,
                choices =
                {
                    Ev.Ch("Donate to the roof", "A donation goes off. The minutes record {facility} as 'a credit to the parish, noise notwithstanding'. A jar of chutney arrives.",
                        Fx.Rep("humans", 5), Fx.Res("food", 30)).Cost("materials", 80),
                    Ev.Ch("Write a firm reply", "Your reply runs to four pages and uses 'notwithstanding' six times. The council is thrilled; nobody has written to them in years. The correspondence will never end.",
                        Fx.Rep("humans", 2), Fx.Morale(-1)),
                    Ev.Ch("Invite them for a tour", "Three councillors tour the facility in cagoules. They ask about the hum, pat the reactor and stay for tea. One of them stays for good.",
                        Fx.Recruit(), Fx.Res("food", -50), Fx.Morale(-1)),
                },
            },
            new EventDef("wld_distress_call", "Mayday, Sort Of",
                "A distress call, very faint: a survey team pinned down in a bus shelter two miles off by 'a goose, possibly two'. They sound embarrassed. {h1} has a coat on already and is looking at you.")
            {
                tone = "bad", weight = 7, minDay = 4, cooldownHours = 168, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Send {h1} out", "h1", Attr.Sur, 12,
                        "{h1} walks them home through the drains. One of them stays on, and all of them leave their kit.", Ev.Do(Fx.Recruit(), Fx.Res("scrap", 80), Fx.Xp("h1", 45), Fx.Rep("humans", 3)),
                        "{h1} reaches the bus shelter. There are now more people pinned down in the bus shelter. They get back at dawn, pecked.", Ev.Do(Fx.Hurt("h1", 90), Fx.Rep("humans", 1))),
                    Ev.Ch("Talk them out by radio", "{dave} talks them out, turn by turn, in the voice of a satnav that has given up. They make it, and send a thank-you card and a parcel. {h1} takes the coat off.",
                        Fx.Rep("humans", 2), Fx.Res("materials", 60), Fx.Mood("h1", -4)),
                },
            },
            new EventDef("wld_revenue_letter", "Final Reminder",
                "A brown envelope has arrived from the Revenue, which has apparently survived everything. {facility} owes tax on 'undeclared luncheon vouchers, one (1) alien workforce and a benefit-in-kind, viz. not being dead'. Payment is due within 28 days.")
            {
                tone = "bad", weight = 7, minDay = 5, cooldownHours = 336,
                choices =
                {
                    Ev.Ch("Pay it", "You pay. A receipt arrives, and with it a rebate for a year the facility did not exist: one pallet of government-issue supplies. Nobody questions this.",
                        Fx.Res("materials", 200), Fx.Rep("humans", 2)).Cost("vouchers", 250),
                    Ev.Ch("Claim specimens as dependants", "Your claim for 'dependants (misc.)' is accepted. The Revenue now owes you money, and would like to interview the dependants. One eats the inspector's pen.",
                        Fx.Res("vouchers", 200), Fx.Rep("humans", -4)).Needs("aliens>0"),
                    Ev.Ch("Return to sender", "You write 'NOT KNOWN AT THIS ADDRESS' on it and post it back. Staff cheer. A second envelope arrives the next day. It is redder.",
                        Fx.Morale(2), Fx.Rep("humans", -2)),
                },
            },
            new EventDef("wld_jury_service", "Jury Service",
                "{h1} has been summoned for jury service at Mudford Crown Court, which is a crater. The summons warns that failure to attend is an offence. {h1} has ironed a shirt, 'in case', and asked {dave} about bus times. There are none.")
            {
                tone = "weird", weight = 7, cooldownHours = 168, cast = { Ev.H("h1") },
                auto = { Fx.Mood("h1", 4), Fx.Xp("h1", 10) },
            },
            new EventDef("wld_weather", "The Outlook For Today",
                "{dave}'s surface forecast: 'Ash, clearing to light ash by lunch. Saucers in the west, moving east. A 40% chance of geese. Tonight: dark, as a precaution.' Staff are advised to take a coat, and not to go.")
            {
                tone = "story", weight = 7, cooldownHours = 120,
                auto = { Fx.Morale(1) },
            },

            // ------------------------------------------------------------ the Vrell Concordat
            new EventDef("wld_vrell_envoy", "A Diplomatic Incident",
                "A Vrell envoy has arrived under a flag of truce (a tea towel; they have studied us). It brings greetings from Supreme Glorb, who is attending by hologram and is on mute. The envoy would like to discuss 'the noise' and has brought a form.")
            {
                tone = "weird", weight = 7, minDay = 6, cooldownHours = 336, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Receive the envoy formally", "Tea is served. The envoy eats the cup. Views are exchanged, nothing is agreed, and a further meeting is pencilled in with a pencil the envoy also eats.",
                        Fx.Rep("aliens", 4), Fx.Res("food", -40), Fx.Chain("wld_vrell_reply", 180)),
                    Ev.Check("Have {h1} fill in the form", "h1", Attr.Int, 12,
                        "{h1} completes the Vrell form flawlessly, including the section that must be screamed. The envoy is visibly moved and leaves a gift.", Ev.Do(Fx.Rep("aliens", 6), Fx.Stock("goo"), Fx.Xp("h1", 35), Fx.Chain("wld_vrell_reply", 180)),
                        "{h1} ticks the box marked 'surrender (provisional)'. It takes an hour of shouting to un-tick it.", Ev.Do(Fx.Rep("aliens", -2), Fx.Morale(-2))),
                    Ev.Ch("Tell Glorb he's on mute", "You tell him. He unmutes mid-rant, hears himself and hangs up, livid. The envoy thanks you privately: it has wanted to say that for years.",
                        Fx.Morale(4), Fx.Rep("aliens", -3)),
                },
            },
            new EventDef("wld_vrell_reply", "The Concordat Replies",
                "The Vrell Concordat has replied, care of {h1}. The reply is a formal noise complaint about your reactor, an offer to 'invade more quietly' on alternate Thursdays, and an invoice for one tea cup, eaten, which they contest.")
            {
                tone = "weird", chainOnly = true, cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Ch("Agree to quiet Thursdays", "A historic accord. On alternate Thursdays the invasion is conducted at a respectful volume. Staff sleep through two patrols. The Remnant calls it collaboration.",
                        Fx.Rep("aliens", 5), Fx.Morale(3), Fx.Rep("humans", -3)),
                    Ev.Ch("Send a counter-complaint", "You complain about their saucers idling over the car park. It is received, stamped and filed. For the Vrell, this is practically an embrace.",
                        Fx.Rep("aliens", 2), Fx.Res("dna", 20)),
                    Ev.Ch("Have {h1} bill them back", "{h1} invoices the Concordat for 'emotional damage to crockery'. Astonishingly they pay, in samples, and then set their legal caste on you.",
                        Fx.Res("dna", 50), Fx.Xp("h1", 30), Fx.Rep("aliens", -3)),
                },
            },
            new EventDef("wld_vrell_picket", "Local 7 Is On Strike",
                "The Vrell Infantry Union (Local 7) is picketing its own invasion. Forty grunts are stood round a brazier outside the blast door with placards reading 'NO CONQUEST WITHOUT OVERTIME'. Their steward asks if you have any biscuits, in solidarity.")
            {
                tone = "weird", weight = 7, minDay = 8, cooldownHours = 336,
                choices =
                {
                    Ev.Ch("Send out biscuits", "Biscuits go out. A grateful steward hands over a bag of 'spare samples' and advises you, off the record, to stay in on the fourteenth.",
                        Fx.Res("dna", 40), Fx.Rep("aliens", 4)).Cost("food", 60),
                    Ev.Ch("Sell them tea at a markup", "Tea is sold through the hatch at wartime prices. The grunts pay in scrip. They respect it; it is what Glorb would do.",
                        Fx.Res("vouchers", 180), Fx.Res("water", -60), Fx.Rep("aliens", -1)),
                    Ev.Ch("Report them to Glorb", "You grass. Glorb's office thanks you for your 'loyalty to the chain of command' and sends a hamper. Your own union rep will not look at you.",
                        Fx.Res("food", 100), Fx.Res("circuits", 10), Fx.Rep("aliens", 3), Fx.Morale(-5)),
                },
            },
            new EventDef("wld_orb_merchant", "Orbs",
                "A Vrell orb merchant has set up outside. It sells orbs. Large orbs, small orbs, an orb 'for the office'. Asked what the orbs do, it says 'orb'. Prices are steep. Several staff are at the camera, pondering.")
            {
                tone = "weird", weight = 7, minDay = 5, cooldownHours = 240,
                choices =
                {
                    Ev.Ch("Buy an orb for the office", "The orb is installed in reception. It does nothing. Staff ponder it on their breaks and return to work serene. Nobody can explain the figures.",
                        Fx.Morale(6)).Cost("vouchers", 200),
                    Ev.Ch("Buy the 'special' orb", "The merchant produces it from under the counter. It is a void shard with the price tag still on. The lab is delighted.",
                        Fx.Stock("voidshard"), Fx.Rep("aliens", 1)).Cost("vouchers", 280),
                    Ev.Ch("Just browse", "You browse for an hour, take notes and buy nothing. The merchant says 'orb', flatly. You feel judged.", Fx.Res("data", 20)),
                },
            },

            // ------------------------------------------------------------ weekly-event tie-ins
            new EventDef("wld_debris_shower", "It Came Through The Car Park",
                "A piece of mothership the size of a bus has come down in the surface car park. It is still warm, still playing hold music, and the Car Park Confederacy has already put a ticket on it. {h1} wants to get to it before the pensioners do.")
            {
                tone = "good", weight = 12, needs = "weekly:debris", cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Send {h1} to strip it", "h1", Attr.Tec, 12,
                        "{h1} has the good panels off in twenty minutes and is home before the ticket is dry.", Ev.Do(Fx.Res("circuits", 20), Fx.Res("scrap", 150), Fx.Xp("h1", 40)),
                        "{h1} opens the wrong hatch. The hold music gets louder. Something inside asks {h1.him} to continue holding.", Ev.Do(Fx.Hurt("h1", 60), Fx.Res("scrap", 60))),
                    Ev.Ch("Split it with the Confederacy", "A deal: they keep the hull and the parking rights, you get the insides. Everyone signs. The ticket is torn up, ceremonially.",
                        Fx.Res("circuits", 10), Fx.Res("scrap", 80), Fx.Rep("humans", 3)),
                    Ev.Ch("Leave it for science", "Instruments are trained on it from a safe distance for a week, until the pensioners take it away in forty tartan trolleys.",
                        Fx.Res("data", 60)),
                },
            },
            new EventDef("wld_radstorm_washing", "Outlook: Glowing",
                "The radioactive storm has passed directly over the facility. Damage is minimal, although someone left a tea towel on the surface vent and it now glows, hums and knows things. It has been put in a drawer and the lab has been told.")
            {
                tone = "weird", weight = 10, needs = "weekly:radstorm", cooldownHours = 96,
                auto = { Fx.Res("data", 25) },
            },
            new EventDef("wld_outbreak_sighting", "Something On The Roof",
                "With rare specimens turning up everywhere this week, one has turned up here: on the roof of the entrance, sunning itself and eating the aerial. {h1} has a net, a ladder and a look that says the ladder was not {h1.his} idea.")
            {
                tone = "good", weight = 12, needs = "weekly:outbreak", cast = { Ev.H("h1") },
                choices =
                {
                    Ev.Check("Send {h1} up the ladder", "h1", Attr.Sur, 12,
                        "{h1} nets it cleanly on the first swing and carries it down under one arm like a furious handbag.", Ev.Do(Fx.Specimen(), Fx.Xp("h1", 40)),
                        "{h1} nets the aerial. The specimen leaves. The ladder leaves separately.", Ev.Do(Fx.Hurt("h1", 45), Fx.Res("scrap", -40))),
                    Ev.Ch("Lure it with treats", "A trail of treats leads from the roof to a cage. It eats the trail, the cage door and then, thoughtfully, goes in anyway.",
                        Fx.Specimen()).Cost("biomass", 30),
                    Ev.Ch("Just take photographs", "The lab gets forty superb photographs and a shed scale. The specimen finishes the aerial and flies off.",
                        Fx.Res("data", 40), Fx.Res("dna", 20)),
                },
            },
            new EventDef("wld_science_week", "National Science Week",
                "It is National Science Week. The Ministry has sent posters, a wallchart and a sachet of 'Fun Crystals (Do Not Eat)'. The posters feature a cartoon test tube called Dr Bubbles. He is the only cheerful thing in the lab.")
            {
                tone = "good", weight = 10, needs = "weekly:science", cooldownHours = 96,
                auto = { Fx.Res("data", 40), Fx.Morale(1) },
            },
        };
    }
}
