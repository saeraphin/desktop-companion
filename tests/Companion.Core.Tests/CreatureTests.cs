using Companion.Core.Creatures;

namespace Companion.Core.Tests;

public class CreatureTests
{
    private static readonly CreatureDefinition Creature = Biscuit.Create();

    [Theory]
    [InlineData(AnimationNames.Sit)]
    [InlineData(AnimationNames.Blink)]
    [InlineData(AnimationNames.Happy)]
    [InlineData(AnimationNames.Walk)]
    [InlineData(AnimationNames.Sleep)]
    [InlineData(AnimationNames.Fall)]
    [InlineData(AnimationNames.Drag)]
    public void Has_every_animation_the_behaviour_needs(string name)
    {
        Assert.True(Creature.HasAnimation(name));
    }

    [Fact]
    public void Frames_fit_on_the_canvas()
    {
        foreach (var frame in Creature.Animations.Values.SelectMany(a => a.Frames))
        {
            Assert.True(frame.Width <= Creature.Canvas.Width);
            Assert.True(frame.Height <= Creature.Canvas.Height);
        }
    }

    [Fact]
    public void Every_sprite_colour_is_in_the_palette()
    {
        var sprites = Creature.Animations.Values.SelectMany(a => a.Frames).Concat(Creature.Particles.Values);
        foreach (char key in sprites.SelectMany(s => s.DistinctKeys()))
        {
            Assert.True(key == '.' || Creature.Palette.ContainsKey(key), $"'{key}' is not in the palette");
        }
    }

    [Theory]
    [InlineData(LineKeys.Pet)]
    [InlineData(LineKeys.Jokes)]
    [InlineData(LineKeys.Chat)]
    [InlineData(LineKeys.Help)]
    [InlineData(LineKeys.Goodbye)]
    public void Has_lines(string key)
    {
        Assert.True(Creature.Lines.Has(key));
    }
}
