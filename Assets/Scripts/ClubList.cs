using UnityEngine;

// The clubs in the game, league by league, in the order team select shows
// them. Made from Clubs.xlsx in the project folder (one tab per league,
// the tab's name being the league's): change a club there and have it
// turned into this list again (or edit an entry here). Each entry:
//
//   new Club("NAME", "ABC", stars,
//       home: new Kit(shirt, shorts, socks),
//       away: new Kit(shirt, shorts, socks)),
//
// stars: 1 is the easiest computer opponent, 5 the hardest.
// Badge (drawn by ClubBadge from the home kit colours):
//   badge: new Badge(BadgeShape.Shield, BadgeEmblem.Star)
// Ground (built round the pitch when the club is at home): main stand,
// opposite stand, left end, right end, then optionally
//   ground: new Ground(StandType.TwoTier, StandType.SingleTier,
//       StandType.Terrace, StandType.CoveredTerrace, filledCorners: true,
//       name: "THE OLD GROUND")
// Without one, the club gets a plain ground (Ground.Plain).
// Sleeves a different colour from the shirt: new Kit(...) { sleeves = White }
// Stripes, hoops or halves: new Kit(...) { pattern = KitPattern.Stripes, second = White }
// The away kit is worn when the two shirts would clash. Without one, the
// club changes into a plain white, navy or black kit instead.
public static partial class Clubs
{
    static League[] BuiltIn()
    {
        return new[]
        {
            new League("PREMIER LEAGUE",

                // Red with white sleeves, white shorts, red socks. Away: all navy.
                new Club("NORTH LONDON", "NLO", 5,
                    home: new Kit(Red, White, Red) { sleeves = White },
                    away: new Kit(Navy, Navy, Navy),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Tower),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.TwoTier, StandType.TwoTier, filledCorners: true)),

                // Claret with sky blue sleeves, sky blue shorts and socks. Away: all black.
                new Club("ASTON", "AST", 4,
                    home: new Kit(Claret, SkyBlue, SkyBlue) { sleeves = SkyBlue },
                    away: new Kit(Black, Black, Black),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Crown),
                    ground: new Ground(StandType.ThreeTier, StandType.TwoTier, StandType.TwoTier, StandType.TwoTier)),

                // Red and black stripes, black shorts and socks. Away: white, black shorts, white socks.
                new Club("BOSCOMBE", "BOS", 4,
                    home: new Kit(Red, Black, Black) { pattern = KitPattern.Stripes, second = Black },
                    away: new Kit(White, Black, White),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Sun),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Red and white stripes, black shorts, red socks. Away: yellow, black shorts, yellow socks.
                new Club("BRENTFORD", "BRE", 4,
                    home: new Kit(Red, Black, Red) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Yellow, Black, Yellow),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Blue and white stripes, blue shorts, white socks. Away: all black.
                new Club("BRIGHTON", "BRI", 4,
                    home: new Kit(Blue, Blue, White) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Black, Black, Black),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Royal blue, royal blue shorts, white socks. Away: white, white shorts, blue socks.
                new Club("WEST LONDON", "WLO", 4,
                    home: new Kit(RoyalBlue, RoyalBlue, White),
                    away: new Kit(White, White, Blue),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Stars),
                    ground: new Ground(StandType.ThreeTier, StandType.TwoTier, StandType.TwoTier, StandType.TwoTier, filledCorners: true)),

                // Sky blue, white shorts, sky blue socks. Away: all black.
                new Club("COVENTRY", "COV", 3,
                    home: new Kit(SkyBlue, White, SkyBlue),
                    away: new Kit(Black, Black, Black),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Sun),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Red and blue stripes, blue shorts and socks. Away: white, white shorts, blue socks.
                new Club("SOUTH LONDON", "SLO", 4,
                    home: new Kit(Red, Blue, Blue) { pattern = KitPattern.Stripes, second = Blue },
                    away: new Kit(White, White, Blue),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Star),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.TwoTier, StandType.SingleTier)),

                // Royal blue, white shorts and socks. Away: yellow, blue shorts, yellow socks.
                new Club("MERSEYSIDE BLUE", "MSB", 3,
                    home: new Kit(RoyalBlue, White, White),
                    away: new Kit(Yellow, Blue, Yellow),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Ball),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.BigSingleTier, StandType.TwoTier, filledCorners: true)),

                // White, black shorts, white socks. Away: red, black shorts, red socks.
                new Club("FULHAM", "FUL", 3,
                    home: new Kit(White, Black, White),
                    away: new Kit(Red, Black, Red),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Ball),
                    ground: new Ground(StandType.SingleTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier)),

                // Amber and black stripes, black shorts, amber socks. Away: white, black shorts, white socks.
                new Club("HULL", "HUL", 3,
                    home: new Kit(Amber, Black, Amber) { pattern = KitPattern.Stripes, second = Black },
                    away: new Kit(White, Black, White),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Blue, white shorts, blue socks. Away: red, white shorts, red socks.
                new Club("IPSWICH", "IPS", 3,
                    home: new Kit(Blue, White, Blue),
                    away: new Kit(Red, White, Red),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Star),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.TwoTier, StandType.TwoTier)),

                // All white. Away: yellow, blue shorts, yellow socks.
                new Club("LEEDS", "LEE", 3,
                    home: new Kit(White, White, White),
                    away: new Kit(Yellow, Blue, Yellow),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Crown),
                    ground: new Ground(StandType.SingleTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // All red. Away: all white.
                new Club("MERSEYSIDE REDS", "MSR", 5,
                    home: new Kit(Red, Red, Red),
                    away: new Kit(White, White, White),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Star),
                    ground: new Ground(StandType.ThreeTier, StandType.TwoTier, StandType.BigSingleTier, StandType.TwoTier)),

                // Sky blue, white shorts, sky blue socks. Away: all black.
                new Club("MANCHESTER BLUE", "MCB", 5,
                    home: new Kit(SkyBlue, White, SkyBlue),
                    away: new Kit(Black, Black, Black),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Sun),
                    ground: new Ground(StandType.ThreeTier, StandType.ThreeTier, StandType.ThreeTier, StandType.ThreeTier, filledCorners: true)),

                // Red, white shorts, black socks. Away: all white.
                new Club("MANCHESTER RED", "MCR", 4,
                    home: new Kit(Red, White, Black),
                    away: new Kit(White, White, White),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.SingleTier, StandType.ThreeTier, StandType.TwoTier, StandType.TwoTier, filledCorners: true)),

                // Black and white stripes, black shorts and socks. Away: blue, orange shorts, blue socks.
                new Club("NEWCASTLE", "NEW", 4,
                    home: new Kit(Black, Black, Black) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Blue, Orange, Blue),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Stars),
                    ground: new Ground(StandType.ThreeTier, StandType.SingleTier, StandType.TwoTier, StandType.ThreeTier, filledCorners: true)),

                // Red, white shorts, red socks. Away: yellow, navy shorts, yellow socks.
                new Club("EAST MIDLANDS FC", "EMF", 3,
                    home: new Kit(Red, White, Red),
                    away: new Kit(Yellow, Navy, Yellow),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Crown),
                    ground: new Ground(StandType.SingleTier, StandType.TwoTier, StandType.TwoTier, StandType.SingleTier)),

                // Red and white stripes, black shorts, red socks. Away: navy, navy shorts, yellow socks.
                new Club("SUNDERLAND", "SUN", 3,
                    home: new Kit(Red, Black, Red) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Navy, Navy, Yellow),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Star),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.TwoTier, filledCorners: true)),

                // White, navy shorts, white socks. Away: purple, navy shorts, purple socks.
                new Club("HARINGEY", "HAR", 4,
                    home: new Kit(White, Navy, White),
                    away: new Kit(Purple, Navy, Purple),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.ThreeTier, StandType.ThreeTier, StandType.BigSingleTier, StandType.ThreeTier, filledCorners: true))),

            new League("CHAMPIONSHIP",

                // Royal blue, white shorts, royal blue socks. Away: all white.
                new Club("WEST MIDLAND BLUES", "WMB", 3,
                    home: new Kit(RoyalBlue, White, RoyalBlue),
                    away: new Kit(White, White, White),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Crown),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Blue and white halves, white shorts, blue socks. Away: yellow, black shorts, yellow socks.
                new Club("BLACKBURN", "BLA", 2,
                    home: new Kit(Blue, White, Blue) { pattern = KitPattern.Halves, second = White },
                    away: new Kit(Yellow, Black, Yellow),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Tower),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.TwoTier, StandType.TwoTier, filledCorners: true)),

                // White, navy shorts, white socks. Away: yellow, navy shorts, yellow socks.
                new Club("BOLTON", "BOL", 2,
                    home: new Kit(White, Navy, White),
                    away: new Kit(Yellow, Navy, Yellow),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Stars),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Red, white shorts, red socks. Away: black, black shorts, turquoise socks.
                new Club("BRISTOL SOUTH", "BRS", 2,
                    home: new Kit(Red, White, Red),
                    away: new Kit(Black, Black, Turquoise),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.BigSingleTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Claret with sky blue sleeves, white shorts, claret socks. Away: white, claret shorts, white socks.
                new Club("BURNLEY", "BUR", 3,
                    home: new Kit(Claret, White, Claret) { sleeves = SkyBlue },
                    away: new Kit(White, Claret, White),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Crown),
                    ground: new Ground(StandType.SingleTier, StandType.TwoTier, StandType.TwoTier, StandType.SingleTier)),

                // All blue. Away: red, black shorts, red socks.
                new Club("CARDIFF", "CAR", 2,
                    home: new Kit(Blue, Blue, Blue),
                    away: new Kit(Red, Black, Red),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Star),
                    ground: new Ground(StandType.SingleTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Red, white shorts, red socks. Away: all black.
                new Club("SOUTH LONDON ATHLETIC", "SLA", 3,
                    home: new Kit(Red, White, Red),
                    away: new Kit(Black, Black, Black),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Ball),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.CoveredTerrace, filledCorners: true)),

                // White, black shorts, white socks. Away: yellow, black shorts, yellow socks.
                new Club("DERBY", "DER", 2,
                    home: new Kit(White, Black, White),
                    away: new Kit(Yellow, Black, Yellow),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Tower),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Red and white stripes, black shorts, red socks. Away: all black.
                new Club("LINCOLN IMPS", "LIN", 3,
                    home: new Kit(Red, Black, Red) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Black, Black, Black),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Ball),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Red, white shorts, red socks. Away: blue, black shorts, blue socks.
                new Club("TEESIDE", "TEE", 2,
                    home: new Kit(Red, White, Red),
                    away: new Kit(Blue, Black, Blue),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Star),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Navy, white shorts, navy socks. Away: yellow, navy shorts, yellow socks.
                new Club("EAST LONDON", "ELO", 2,
                    home: new Kit(Navy, White, Navy),
                    away: new Kit(Yellow, Navy, Yellow),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Yellow, green shorts, yellow socks. Away: white, green shorts, white socks.
                new Club("NORWICH", "NOR", 2,
                    home: new Kit(Yellow, Green, Yellow),
                    away: new Kit(White, Green, White),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Crown),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.TwoTier, StandType.SingleTier, filledCorners: true)),

                // Royal blue, white shorts, red socks. Away: yellow, blue shorts, yellow socks.
                new Club("PORTSMOUTH", "POR", 2,
                    home: new Kit(RoyalBlue, White, Red),
                    away: new Kit(Yellow, Blue, Yellow),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier)),

                // White, blue shorts, white socks. Away: yellow, navy shorts, white socks.
                new Club("PRESTON", "PRE", 2,
                    home: new Kit(White, Blue, White),
                    away: new Kit(Yellow, Navy, White),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Sun),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Blue and white hoops, white shorts and socks. Away: red, black shorts, red socks.
                new Club("WEST LONDON RANGERS", "WLR", 2,
                    home: new Kit(Blue, White, White) { pattern = KitPattern.Hoops, second = White },
                    away: new Kit(Red, Black, Red),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Stars),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.TwoTier, StandType.TwoTier, filledCorners: true)),

                // Red and white stripes, black shorts and socks. Away: all white.
                new Club("SHEFFIELD BLADES", "SHB", 4,
                    home: new Kit(Red, Black, Black) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(White, White, White),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Sun),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.BigSingleTier, StandType.TwoTier, filledCorners: true)),

                // Red and white stripes, black shorts, red socks. Away: yellow, blue shorts, yellow socks.
                new Club("SOUTH COAST", "SCO", 2,
                    home: new Kit(Red, Black, Red) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Yellow, Blue, Yellow),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.BigSingleTier, StandType.BigSingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Red and white stripes, white shorts, red socks. Away: black, black shorts, gold socks.
                new Club("STOKE", "STO", 2,
                    home: new Kit(Red, White, Red) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Black, Black, Gold),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Ball),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // All white. Away: all black.
                new Club("SWANSEA SWANS", "SWA", 3,
                    home: new Kit(White, White, White),
                    away: new Kit(Black, Black, Black),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Tower),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Yellow, black shorts, yellow socks. Away: white, red shorts, white socks.
                new Club("WATFORD", "WAT", 2,
                    home: new Kit(Yellow, Black, Yellow),
                    away: new Kit(White, Red, White),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Sun),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Navy and white stripes, white shorts, navy socks. Away: red, black shorts, red socks.
                new Club("WEST BROMWICH", "WBR", 2,
                    home: new Kit(Navy, White, Navy) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Red, Black, Red),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Tower),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.TwoTier, StandType.SingleTier, filledCorners: true)),

                // Claret with sky blue sleeves, white shorts, claret socks. Away: white, claret shorts, white socks.
                new Club("EAST END", "EEN", 3,
                    home: new Kit(Claret, White, Claret) { sleeves = SkyBlue },
                    away: new Kit(White, Claret, White),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.TwoTier, StandType.TwoTier, filledCorners: true)),

                // Gold, black shorts, gold socks. Away: white, gold shorts, white socks.
                new Club("WOLVERHAMPTON", "WOL", 3,
                    home: new Kit(Gold, Black, Gold),
                    away: new Kit(White, Gold, White),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Star),
                    ground: new Ground(StandType.TwoTier, StandType.TwoTier, StandType.TwoTier, StandType.SingleTier)),

                // All red. Away: all white.
                new Club("WREXHAM DRAGONS", "WRE", 3,
                    home: new Kit(Red, Red, Red),
                    away: new Kit(White, White, White),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Stars),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier))),

            new League("LEAGUE ONE",

                // All blue. Away: white, blue shorts, white socks.
                new Club("WIMBLEDON", "WIM", 1,
                    home: new Kit(Blue, Blue, Blue),
                    away: new Kit(White, Blue, White),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Sun),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.CoveredTerrace, StandType.CoveredTerrace)),

                // Red, white shorts, red socks. Away: black, black shorts, red socks.
                new Club("BARNSLEY", "BAR", 1,
                    home: new Kit(Red, White, Red),
                    away: new Kit(Black, Black, Red),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.SingleTier, StandType.TwoTier, StandType.SingleTier, StandType.SingleTier)),

                // Tangerine, white shorts, tangerine socks. Away: black, black shorts, tangerine socks.
                new Club("BLACKPOOL", "BLP", 1,
                    home: new Kit(Tangerine, White, Tangerine),
                    away: new Kit(Black, Black, Tangerine),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Crown),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Claret and amber stripes, black shorts, claret socks. Away: black, black shorts, amber socks.
                new Club("BRADFORD", "BRA", 1,
                    home: new Kit(Claret, Black, Claret) { pattern = KitPattern.Stripes, second = Amber },
                    away: new Kit(Black, Black, Amber),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Tower),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.TwoTier, StandType.SingleTier, filledCorners: true)),

                // White, black shorts, white socks. Away: yellow, black shorts, yellow socks.
                new Club("BROMLEY", "BRO", 1,
                    home: new Kit(White, Black, White),
                    away: new Kit(Yellow, Black, Yellow),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Sun),
                    ground: new Ground(StandType.SingleTier, StandType.CoveredTerrace, StandType.Terrace, StandType.CoveredTerrace)),

                // Yellow, black shorts, yellow socks. Away: white, black shorts, white socks.
                new Club("BURTON", "BRT", 1,
                    home: new Kit(Yellow, Black, Yellow),
                    away: new Kit(White, Black, White),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Stars),
                    ground: new Ground(StandType.SingleTier, StandType.CoveredTerrace, StandType.CoveredTerrace, StandType.CoveredTerrace)),

                // Amber, black shorts, amber socks. Away: white, amber shorts, white socks.
                new Club("CAMBRIDGE", "CAM", 1,
                    home: new Kit(Amber, Black, Amber),
                    away: new Kit(White, Amber, White),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.SingleTier, StandType.CoveredTerrace, StandType.CoveredTerrace, StandType.SingleTier)),

                // Red and white hoops, black shorts, red socks. Away: gold, black shorts, gold socks.
                new Club("DONCASTER", "DON", 1,
                    home: new Kit(Red, Black, Red) { pattern = KitPattern.Hoops, second = White },
                    away: new Kit(Gold, Black, Gold),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Ball),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Blue and white stripes, white shorts, blue socks. Away: black, black shorts, lime green socks.
                new Club("HUDDERSFIELD", "HUD", 1,
                    home: new Kit(Blue, White, Blue) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Black, Black, LimeGreen),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Anchor),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.TwoTier, StandType.SingleTier)),

                // Royal blue, white shorts, blue socks. Away: black, black shorts, gold socks.
                new Club("LEICESTER", "LEI", 4,
                    home: new Kit(RoyalBlue, White, Blue),
                    away: new Kit(Black, Black, Gold),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Stars),
                    ground: new Ground(StandType.BigSingleTier, StandType.BigSingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Red, white shorts, red socks. Away: black, black shorts, red socks.
                new Club("ORIENT", "ORI", 1,
                    home: new Kit(Red, White, Red),
                    away: new Kit(Black, Black, Red),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Stars),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Orange, navy shorts, orange socks. Away: white, navy shorts, white socks.
                new Club("LUTON", "LUT", 2,
                    home: new Kit(Orange, Navy, Orange),
                    away: new Kit(White, Navy, White),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Crown),
                    ground: new Ground(StandType.SingleTier, StandType.CoveredTerrace, StandType.SingleTier, StandType.SingleTier)),

                // Amber, blue shorts, amber socks. Away: white, blue shorts, white socks.
                new Club("MANSFIELD", "MAN", 1,
                    home: new Kit(Amber, Blue, Amber),
                    away: new Kit(White, Blue, White),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Star),
                    ground: new Ground(StandType.SingleTier, StandType.CoveredTerrace, StandType.SingleTier, StandType.SingleTier)),

                // All white. Away: black, black shorts, gold socks.
                new Club("MILTON KEYNES", "MKE", 1,
                    home: new Kit(White, White, White),
                    away: new Kit(Black, Black, Gold),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Tower),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Black and white stripes, black shorts and socks. Away: amber, black shorts, amber socks.
                new Club("NOTTINGHAM COUNTY", "NCO", 1,
                    home: new Kit(Black, Black, Black) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Amber, Black, Amber),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Sun),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Yellow, blue shorts, yellow socks. Away: white, navy shorts, white socks.
                new Club("OXFORD", "OXF", 2,
                    home: new Kit(Yellow, Blue, Yellow),
                    away: new Kit(White, Navy, White),
                    badge: new Badge(BadgeShape.Shield, BadgeEmblem.Tower),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.None, filledCorners: true)),

                // All blue. Away: black, black shorts, gold socks.
                new Club("PETERBOROUGH", "PET", 1,
                    home: new Kit(Blue, Blue, Blue),
                    away: new Kit(Black, Black, Gold),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Crown),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Green, white shorts, green socks. Away: black, black shorts, green socks.
                new Club("PLYMOUTH", "PLY", 1,
                    home: new Kit(Green, White, Green),
                    away: new Kit(Black, Black, Green),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Royal blue, white shorts, blue socks. Away: red, black shorts, red socks.
                new Club("READING", "REA", 1,
                    home: new Kit(RoyalBlue, White, Blue),
                    away: new Kit(Red, Black, Red),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, filledCorners: true)),

                // Blue and white stripes, blue shorts and socks. Away: black, black shorts, orange socks.
                new Club("SHEFFIELD OWLS", "SHO", 2,
                    home: new Kit(Blue, Blue, Blue) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Black, Black, Orange),
                    badge: new Badge(BadgeShape.Diamond, BadgeEmblem.Ball),
                    ground: new Ground(StandType.TwoTier, StandType.SingleTier, StandType.BigSingleTier, StandType.TwoTier)),

                // Red, white shorts, red socks. Away: black, black shorts, red socks.
                new Club("STEVENAGE", "STE", 1,
                    home: new Kit(Red, White, Red),
                    away: new Kit(Black, Black, Red),
                    badge: new Badge(BadgeShape.Crest, BadgeEmblem.Star),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.CoveredTerrace, StandType.CoveredTerrace)),

                // Blue and white stripes, blue shorts and socks. Away: black, black shorts, gold socks.
                new Club("STOCKPORT", "STP", 1,
                    home: new Kit(Blue, Blue, Blue) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Black, Black, Gold),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Star),
                    ground: new Ground(StandType.SingleTier, StandType.CoveredTerrace, StandType.SingleTier, StandType.SingleTier)),

                // Blue and white stripes, blue shorts and socks. Away: black, black shorts, orange socks.
                new Club("WIGAN", "WIG", 1,
                    home: new Kit(Blue, Blue, Blue) { pattern = KitPattern.Stripes, second = White },
                    away: new Kit(Black, Black, Orange),
                    badge: new Badge(BadgeShape.Round, BadgeEmblem.Ball),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.SingleTier, StandType.SingleTier)),

                // Navy and light blue halves, navy shorts and socks. Away: white, navy shorts, white socks.
                new Club("WYCOMB", "WYC", 1,
                    home: new Kit(Navy, Navy, Navy) { pattern = KitPattern.Halves, second = LightBlue },
                    away: new Kit(White, Navy, White),
                    badge: new Badge(BadgeShape.Octagon, BadgeEmblem.Bolt),
                    ground: new Ground(StandType.SingleTier, StandType.SingleTier, StandType.CoveredTerrace, StandType.SingleTier)))
        };
    }

    // Kit colours (add more as clubs need them). White, Navy and Black are
    // also the change kits, so they always stay.
    static readonly Color Red = Rgb(212, 18, 26);
    static readonly Color White = Rgb(240, 240, 240);
    static readonly Color Navy = Rgb(24, 34, 84);
    static readonly Color Black = Rgb(18, 18, 20);
    static readonly Color Claret = Rgb(122, 22, 52);
    static readonly Color SkyBlue = Rgb(110, 172, 228);
    static readonly Color Blue = Rgb(28, 72, 196);
    static readonly Color RoyalBlue = Rgb(18, 52, 150);
    static readonly Color Yellow = Rgb(250, 212, 20);
    static readonly Color Gold = Rgb(253, 185, 19);
    static readonly Color Amber = Rgb(245, 158, 22);
    static readonly Color Orange = Rgb(240, 112, 24);
    static readonly Color Purple = Rgb(92, 38, 128);
    static readonly Color Green = Rgb(0, 150, 72);
    static readonly Color Turquoise = Rgb(30, 190, 180);
    static readonly Color Tangerine = Rgb(247, 134, 30);
    static readonly Color LimeGreen = Rgb(140, 210, 50);
    static readonly Color LightBlue = Rgb(160, 206, 240);

    static Color Rgb(int r, int g, int b)
    {
        return new Color(r / 255f, g / 255f, b / 255f, 1f);
    }
}
