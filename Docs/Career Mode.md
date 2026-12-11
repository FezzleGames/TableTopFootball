# Career mode

Agreed step by step on 2026-12-10. Every figure lives in one place in the
code (`Career.cs`, the "Rules" section), so it's easy to change.

## Your club

- Created at the start: **name**, **three-letter code** (it can't match an
  existing club's), **home and away kits** (shirt, sleeves, pattern and
  pattern colour, shorts, socks) and **badge** (shape and emblem).
- It's added to the bottom league (League One) as an extra club, so that
  league has 25.
- It has a **star rating**, starting at 1 star.

## Your ground

- You start with **£20m** from the club's backers and build your first
  ground with it.
- Each side (main stand, opposite stand, left end, right end) gets a stand,
  and the corners can be filled. You can only build **between seasons**, and
  not while you're in debt.
- Upgrading a stand costs the difference between the two.

| Stand | Fans | Cost |
|---|---|---|
| None | 0 | £0 |
| Terrace | 2,000 | £2m |
| Covered terrace | 3,000 | £4m |
| Single tier | 5,000 | £12m |
| Two tier | 10,000 | £35m |
| Big single tier | 12,000 | £45m |
| Three tier | 18,000 | £90m |
| Filled corners (all four) | 1,000 each | £24m |

## Money

| | League One | Championship | Premier League |
|---|---|---|---|
| Ticket, per fan | £22 | £28 | £50 |
| Wages, per season | £3m | £15m | £90m |
| TV and league money | £1.5m | £8m | £100m, plus £3m for each place above 20th |

- **Gate money** comes only from home matches, at your league's ticket
  price: a **win** earns the full gate plus a quarter, a **draw** the full
  gate, and a **defeat** half. Cup ties at home earn gate money too.
  Neutral grounds earn none.
- **Wages** are paid a little after every league match, and **TV and league
  money** comes in the same way, in instalments through the season.
- The top league's **merit money** (£3m for each place above 20th) is paid at
  the end of the season. A club relegated
  from the top league gets a £40m parachute payment the next season.
- **Cup prize money** is paid for each round won. National Cup: £41k, £67k,
  £105k, £225k and £450k for winning rounds 1 to 5, £1m for reaching the
  final and £2m for winning it. League cups: £100k (League One), £250k
  (Championship) or £1m (Premier League) to the winners, with smaller
  amounts for earlier rounds.
- **Debt**: you can go below zero. If the debt grows past half a season's
  wages, the club goes into **administration**: 12 points are docked (9 in the
  top league) and the debt is written off. This happens at most once a season.

## The season

- A **full season**: every club in your league home and away (48 matches
  in a league of 25, where each club also sits out two rounds).
- Before each of your matches you can **play** it or **simulate** it.
  Everyone else's matches are simulated. A simulated result is chance,
  weighted by the two clubs' ratings, with a little home advantage.
- **Ratings** (every club's) move after every match, like a chess rating.
  A shock win against a stronger club moves it a lot; an expected win
  hardly at all. Stars are the rating rounded. At the end of each season
  the other clubs drift a quarter of the way back towards the stars set in
  `Clubs.xlsx`, which is never changed.
- **Match length** is chosen when the career starts, and both it and the
  **formation** can be changed on the season screen before each match.
- **The opponent picks its own formation** (as the computer does in a quick
  match; see `ComputerTactics.cs`). Before kick-off it goes by its club's
  habit (fixed per club, from its code: about a quarter sit deep, a third
  like to attack), its rating against yours and the venue. At every later
  kick-off it looks at the score and the clock: behind, it pushes players
  forward; ahead in the second half, it drops deeper. The season screen's
  formation help says what it will start in, and a banner announces a change.

## Cups

- **The National Cup** (the FA Cup equivalent): every club in the game. Ten
  of the bottom league's clubs play a first round to bring the field down to
  64; everyone else joins in round 2, the round of 64.
- **A cup for each league**, for that league's clubs only. The lowest-rated
  clubs play the first round to cut the field to 16.
- Draws are random, including who's at home. **A drawn tie is replayed** at
  the other club's ground, again and again until someone wins. Semi-finals
  and finals of the National Cup, league cup finals and play-off finals are
  played at the **National Stadium**.

## Promotion and relegation

- The **top 2 go up**; **3rd to 6th play the play-offs**: two-legged
  semi-finals (a replay if level on aggregate), then a one-off final at the
  National Stadium (replayed if drawn). Three clubs go up from each league
  below the top one.
- The **bottom 3 go down** from the top league and the Championship.
- If **your club** finishes in the **bottom four of League One**, it's
  relegated out of the game: **the career ends** and you start again. The
  other League One clubs stay where they are.

## Saving

- One career at a time, saved automatically after every match. There's no
  going back.
- Leaving a match part-way (or closing the game mid-match): the score so far
  stands and the rest of the match is simulated. A career match can't be
  restarted.

## Screens

- **Title**: Quick match, Career, Quit game.
- **Career**: continue, or start a new career.
- **New club**: name and code, home kit, away kit, badge, then your first
  ground (the stadium is built live behind the menu as you choose).
- **Season**: your next match with **PLAY** or **SIMULATE**, the formation
  and match length, the league tables, fixtures and results, the cups,
  finances (with your ground) and the trophy cabinet. Behind the menu is
  the next match's ground, with both teams lined up.
- **After a match**: the score, the rest of the round's results, money in
  and out, and how your rating moved.
- **End of season**: final position, promotion or relegation, trophies and
  money, then the ground builder, then the new season.
- **Career over**: if you go down from League One.

## Trophy cabinet and achievements

The cabinet keeps every title, promotion and cup. Achievements are recorded
in the game now, ready to be passed to Steam once the game is set up on
Steamworks:

- **First win**: win your first career match.
- **Giant killer**: beat a club rated 3 stars above you.
- **Going up**: win promotion.
- **Play-off winners**: win a play-off final.
- **The big time**: reach the top league.
- **Champions**: one for winning each league.
- **Cup winners**: win the National Cup.
- **League cup winners**: one for each league's cup.
- **Cup final**: reach any cup final.
- **The double**: win your league and the National Cup in the same season.
- **Invincibles**: go a whole league season unbeaten.
- **Three tiers**: build a three-tier stand.
- **Full house**: a ground holding 50,000.
