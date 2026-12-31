![No boss hearts](Package/banner.png)

# No boss hearts

**A fan-made mod for [Triforge](https://github.com/Lejiww/Triforge), with no link to Nintendo. Nothing of the game is in it: no ROM, no
music, no map, no sprite.**

A challenge: the bosses give no heart any more. You finish the game with **ten hearts at most**, in place of twenty.

- **An empty heart** lies where the heart container would. Take it: the dungeon ends as always, and your hearts stay as they are.
- **Boss by boss**: a page chooses which ones still leave a heart, one by one or all at once.
- **The rest of the game is untouched**: the Sanctuary's heart container and the pieces of heart are where they always were.
- **It works in a game already started**: the hearts you have stay.
- **With your other mods**: what a Randomizer seed puts in the boss's place stays there.

It asks for nothing on the Internet, and adds nothing to your saves.

## Get it

In Triforge's launcher, on the **Browse** page. It needs Triforge 1.13.0 or newer. There is nothing to set up: no boss leaves a heart at first.

## Choose the bosses

**Options > Mods > No boss hearts > Which bosses leave a heart**

| Line | What it does |
|---|---|
| **No boss leaves a heart** | All of them off at once |
| **Every boss leaves a heart** | All of them on at once, as in the original game |
| **Armos Knights**, **Lanmolas**, **Moldorm**... | On: this boss leaves its heart. Off: an empty one |

The page says how many hearts you can have in the whole game with your choices.

## The guide

Everything is explained in the **[wiki](https://github.com/Lejiww/Triforge-NoBossHearts/wiki)**:

| Page | What you find there |
|---|---|
| [The challenge](https://github.com/Lejiww/Triforge-NoBossHearts/wiki/The-Challenge) | What changes, what does not, and the count of the hearts |
| [Settings](https://github.com/Lejiww/Triforge-NoBossHearts/wiki/Settings) | Each boss and its dungeon, and playing together |
| [Questions and problems](https://github.com/Lejiww/Triforge-NoBossHearts/wiki/Questions-and-Problems) | Short answers |

## Build it

You need the .NET SDK 9 or newer and Triforge on your computer (Windows, Linux or macOS):

```
git clone https://github.com/Lejiww/Triforge-NoBossHearts
cd Triforge-NoBossHearts
dotnet build
```

The first build asks where your Triforge is, and makes its own copy of it in `.triforge`. Then `dotnet run` plays the game with the mod, and
`dotnet publish -p:PublishProfile=Triforge` makes the mod's `.tfmod` file. [Building from source](https://github.com/Lejiww/Triforge-NoBossHearts/wiki/Building-from-Source)
says the rest.

| File | What it does |
|---|---|
| `src/NoBossHeartsMod.cs` | the whole mod: the empty heart, the page of the bosses |
| `Content/empty-heart.png` | the empty heart, drawn for this mod |

## Thanks

To **mattcat83**, whose idea it is.

## Questions, bugs, ideas

[Questions and problems](https://github.com/Lejiww/Triforge-NoBossHearts/wiki/Questions-and-Problems) first, then the
[Discord server](https://discord.gg/kHYyqwqM4s) or the [issues](https://github.com/Lejiww/Triforge-NoBossHearts/issues) of this repository.

## License

The code and the pictures are under the MIT license, see [LICENSE](LICENSE).
