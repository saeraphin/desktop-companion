using System.Drawing;
using Companion.Core.Behaviour;
using Companion.Core.Sprites;

namespace Companion.Core.Creatures;

/// <summary>Biscuit, the orange tabby. Built in code until creature packs arrive (roadmap step 2).</summary>
public static class Biscuit
{
    private static readonly Sprite Sit = new(
            "..K.......K.....",
            ".KPK.....KPK....",
            ".KOOKKKKKOOK....",
            ".KOOoOoOoOOK....",
            "KOOEKOOOEKOOK...",
            "KOOEKOOOEKOOK...",
            "KOWOOOPOOOWOK...",
            ".KWWWKWKWWWK....",
            "..KKWWWWWKK.....",
            "..KOWWWWWOK.....",
            ".KOOWWWWWOOK..K.",
            ".KoOWWWWWOoK.KOK",
            ".KOOOWWWOOOK.KOK",
            ".KoOKOOOKOoKKOK.",
            ".KWWKWWWKWWKOK..",
            "..KKKKKKKKKKK...");

    private static readonly Sprite Walk1 = new(
            "....................",
            "..............K...K.",
            ".KK..........KPK.KPK",
            "KOK..........KOOOOOK",
            "KOK..........KOOEKOK",
            "KOK..........KOOOWWP",
            ".KOK.KKKKKKKKKOOWWWK",
            "..KOOOoOOoOOoOKWWWK.",
            "...KOOoOOoOOoOOOKK..",
            "...KOOOOOOOOOOOWK...",
            "...KOOOOOOOOOOWWK...",
            "...KOOKKKKKKKOWWK...",
            "...KOK......KOK.....",
            "...KOK.......KOK....",
            "..KWK.......KWWK....",
            "..KK.........KK.....");

    private static readonly Sprite Walk2 = new(
            "....................",
            "..............K...K.",
            ".KK..........KPK.KPK",
            "KOK..........KOOOOOK",
            "KOK..........KOOEKOK",
            "KOK..........KOOOWWP",
            ".KOK.KKKKKKKKKOOWWWK",
            "..KOOOoOOoOOoOKWWWK.",
            "...KOOoOOoOOoOOOKK..",
            "...KOOOOOOOOOOOWK...",
            "...KOOOOOOOOOOWWK...",
            "...KOOKKKKKKKOWWK...",
            "....KOK....KOK......",
            ".....KOK...KOK......",
            ".....KWWK..KWK......",
            "......KK....KK......");

    private static readonly Sprite Sleep = new(
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "......KKKKKKKK......",
            "....KKOOoOOoOOKK.K.K",
            "...KOOoOOoOOoOOKPKPK",
            "..KOOOOOOOOOOOOKOOOK",
            "..KOoOOOOOOOOOKOOOOK",
            ".KOOOOOOOOOOOOKKKOOK",
            ".KOOOOOOOOOOOKOWWWK.",
            ".KKKOOOOOOOOOKWWWK..",
            "..KOKKKKKKKKKKKKK...",
            "...KK...............");

    private static readonly Sprite Heart = new(
        "RR.RR",
        "RRRRR",
        ".RRR.",
        "..R..");

    private static readonly Sprite Zed = new(
        "KKKK",
        "..K.",
        ".K..",
        "KKKK");

    public static CreatureDefinition Create()
    {
        Sprite blink = Sit.WithRows((4, "KOOOOOOOOOOOK..."), (5, "KOOKKOOOKKOOK..."));
        Sprite happy = Sit.WithRows((4, "KOOKKOOOKKOOK..."), (5, "KOKOOKOKOOKOK..."));

        return new CreatureDefinition
        {
            Id = "biscuit",
            Name = "Biscuit",
            Canvas = new Size(20, 24),
            WalkSpeed = 0.5f,
            Gravity = 0.5f,
            Palette = new Dictionary<char, Color>
            {
                ['K'] = Color.FromArgb(16, 16, 16),
                ['O'] = Color.FromArgb(240, 150, 50),
                ['o'] = Color.FromArgb(196, 100, 24),
                ['W'] = Color.FromArgb(255, 255, 255),
                ['P'] = Color.FromArgb(255, 140, 170),
                ['E'] = Color.FromArgb(80, 200, 90),
                ['R'] = Color.FromArgb(225, 40, 70),
            },
            Animations = new Dictionary<string, Animation>
            {
                [AnimationNames.Sit] = new(1, Sit),
                [AnimationNames.Blink] = new(1, blink),
                [AnimationNames.Happy] = new(1, happy),
                [AnimationNames.Walk] = new(4, Walk1, Walk2),
                [AnimationNames.Sleep] = new(1, Sleep),
                [AnimationNames.Fall] = new(1, Walk2),
                [AnimationNames.Drag] = new(1, blink),
            },
            Particles = new Dictionary<ParticleKind, Sprite>
            {
                [ParticleKind.Heart] = Heart,
                [ParticleKind.Zed] = Zed,
            },
            Lines = new LineSet(EnglishLines()),
        };
    }

    private static Dictionary<string, string[]> EnglishLines() => new()
    {
        [LineKeys.GreetingNight] = ["It's very late... shouldn't we both be asleep?"],
        [LineKeys.GreetingMorning] = ["Good morning! I'm Biscuit."],
        [LineKeys.GreetingAfternoon] = ["Good afternoon! I'm Biscuit."],
        [LineKeys.GreetingEvening] = ["Good evening! I'm Biscuit."],
        [LineKeys.Help] = ["Click to pet me, drag me around, double-click for a joke, right-click for more."],
        [LineKeys.Pet] =
        [
            "Purrrrrr...",
            "Mrrp!",
            "*headbutts your cursor*",
            "More chin scratches, please.",
            "Okay, that's enough. ...Fine, five more minutes.",
            "You have excellent petting technique.",
        ],
        [LineKeys.Woken] =
        [
            "Mrrow? I was dreaming about mice.",
            "Five more minutes...",
            "*yawns* What year is it? 1995?",
            "I wasn't asleep. I was resting my eyes.",
        ],
        [LineKeys.Food] =
        [
            "Nom nom nom!",
            "Is this... salmon? You're my favourite human.",
            "Crunch crunch. Acceptable.",
            "Thank you! I'll allow you to keep using the computer.",
        ],
        [LineKeys.Drag] = ["Wheee!", "Hey! Put me down!", "Mrrrow!", "I can see my house from here!"],
        [LineKeys.Land] = ["Landed on my feet. As always.", "Ta-da!", "Nailed it."],
        [LineKeys.Jokes] =
        [
            "Why did the cat sit on the computer? To keep an eye on the mouse!",
            "What's a cat's favourite colour? Purr-ple.",
            "How many cats does it take to change a light bulb? None. Cats don't do things on command.",
            "What do you call a pile of kittens? A meowntain.",
            "Why are cats good at video games? They have nine lives.",
            "What's a cat's favourite button on the remote? Paws.",
            "What do cats eat for breakfast? Mice Krispies.",
            "Why don't cats play poker in the jungle? Too many cheetahs.",
        ],
        [LineKeys.Chat] =
        [
            "It looks like you're working hard. Would you like a cat nap instead?",
            "Fun fact: cats sleep 12 to 16 hours a day. I'm behind schedule.",
            "Did you save your work? Ctrl+S is cheaper than tears.",
            "Tip: Win+V opens your clipboard history.",
            "Tip: Win+Shift+S takes a screenshot of part of the screen.",
            "Tip: Win+D shows the desktop. Then you can admire me properly.",
            "Tip: Ctrl+Shift+T brings back the browser tab you just closed.",
            "Tip: Win+L locks your PC when you walk away. I'll guard it.",
            "Remember 56k modems? I still hear them in my dreams.",
            "I'm not lazy. I'm in energy-saving mode.",
            "Is that your cursor? It looks very... chaseable.",
            "I knocked a pixel off your desktop. It was in my way.",
            "Look at something far away for 20 seconds. Your eyes will thank you.",
            "Have you tried turning it off and on again?",
            "Meow. That's all. Carry on.",
        ],
        [LineKeys.Reminders] =
        [
            "It's been an hour! Stand up and stretch, like me.",
            "Water break! Drink a glass, I'll guard the keyboard.",
            "Rest your eyes: look out of the window for a little while.",
            "Roll your shoulders. Wiggle your toes. Cats know best.",
        ],
        [LineKeys.Hungry] = ["My bowl is empty... (right-click me and pick 'Give a treat')"],
        [LineKeys.Chase] = ["Ooh, a mouse! I'm on it."],
        [LineKeys.Back] = ["I'm back!"],
        [LineKeys.Goodbye] = ["See you later! *purr*"],
    };
}
