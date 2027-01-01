<img src="Package/icon.png" alt="Hero's Trial" width="128">

# Hero's Trial

**A fan-made mod for [Triforge](https://github.com/Lejiww/Triforge), with no link to Nintendo. Nothing of the game is in it: no ROM, no
music, no map, no sprite.**

Challenges for the original game. You choose them as a new game begins, they are **sealed**, and they hold until the end. At the end, won or lost, the
mod shows the figures of your whole adventure.

- **23 trials ready made**: Hardcore, One hit, Blunt sword, Against the clock, The cursed road, Endless night...
- **Your own mix**: 26 challenges about life, healing, fights, supplies and time. They all add up, and each raises the trial's level.
- **At random**: say how hard, and let the mod choose.
- **Quests**: a few goals drawn at random, among 91. Find the boots, open ten chests, climb Death Mountain... as fast as you can.
- **Bingo**: a card of 25 goals. One line wins, or the whole card.
- **The quest of the day**: the same for everybody.
- **A code for your friends**: whoever enters it gets the same challenges and the same goals, any day.
- **A quest without end**: one goal after the other, each gives you more time.
- **Several players**: the lives are everybody's. Who is out watches the others, and can show them the way.

A trial starts right away: Zelda is already safe at the Sanctuary, and your uncle's sword and shield wait in a second chest in Link's house. Nothing
else is moved: only the rules change, and the story can always be finished. The mod asks for nothing on the Internet.

## Get it

In Triforge's launcher, on the **Browse** page. It needs Triforge 1.15.0 or newer. Then begin a **new game**: the page of the trials opens by itself.

![The choice of the challenges](Pictures/choice.png)

## First steps

1. The page explains each line, and each choice of a list, on its right. Choose a **Trial** in the list, or draw one at random, or open the five pages of **Your own mix**.
2. **Begin the game**. From there, nothing can be changed. Link is at home, by day: open both chests before you leave.
3. Your lives, clocks and goals are on the screen; the quest is in the item menu, with **L** and **R**. A bingo card can stay in a corner of the screen, small or large.
4. **Options > Mods > Hero's Trial** shows your figures so far, and your past trials.

A trial is over when it is won or lost, and its **game file is closed** then: started again, it shows its figures. Your other files are never touched.

## The guide

Everything is explained in the **[wiki](https://github.com/Lejiww/Triforge-HerosTrial/wiki)**:

| Page | What you find there |
|---|---|
| [Your first trial](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Your-First-Trial) | The page of the choice, line by line |
| [The trials ready made](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Ready-Made-Trials) | The 23 of them |
| [Life and healing](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Life-and-Healing), [Fights](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Fights), [Supplies](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Supplies), [Time and curses](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Time-and-Curses) | Every challenge, and what it does exactly |
| [Quests](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Quests), [Bingo](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Bingo), [All the goals](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Goals) | How they are drawn and won, and the 91 goals |
| [Level and score](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Level-and-Score), [The figures](https://github.com/Lejiww/Triforge-HerosTrial/wiki/The-Figures) | What a trial is worth, and its last page |
| [A trial lost](https://github.com/Lejiww/Triforge-HerosTrial/wiki/A-Trial-Lost), [Fair play](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Fair-Play) | The locked file, the seal, the print of the mods |
| [Playing together](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Playing-Together) | Shared lives, and watching the others |
| [With other mods](https://github.com/Lejiww/Triforge-HerosTrial/wiki/With-Other-Mods) | Randomizer, Living World and the others |
| [Questions and problems](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Questions-and-Problems) | Short answers |

## Build it

You need the .NET SDK 9 or newer and Triforge on your computer (Windows, Linux or macOS):

```
git clone https://github.com/Lejiww/Triforge-HerosTrial
cd Triforge-HerosTrial
dotnet build
```

The first build asks where your Triforge is, and makes its own copy of it in `.triforge`. Then `dotnet run` plays the game with the mod, and
`dotnet publish -p:PublishProfile=Triforge` makes the mod's `.tfmod` file. [Building from source](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Building-from-Source)
says the rest, and what each file of the code does.

## Thanks

To **mattcat83**, whose idea started it all: bosses that leave no heart. The mod was called No boss hearts then.

## Questions, bugs, ideas

[Questions and problems](https://github.com/Lejiww/Triforge-HerosTrial/wiki/Questions-and-Problems) first, then the
[Discord server](https://discord.gg/kHYyqwqM4s) or the [issues](https://github.com/Lejiww/Triforge-HerosTrial/issues) of this repository.

## License

The code and the pictures are under the MIT license, see [LICENSE](LICENSE).
