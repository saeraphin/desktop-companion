using Companion.Core.Behaviour;
using Companion.Core.Creatures;

namespace Companion.Core.Tests;

/// <summary>Checks a complete pack loads with everything the behaviour needs.</summary>
public class CreatureTests
{
    private static readonly CreatureDefinition Creature = TestPacks.Testcat();

    [Theory]
    [InlineData(AnimationNames.Sit)]
    [InlineData(AnimationNames.Blink)]
    [InlineData(AnimationNames.Happy)]
    [InlineData(AnimationNames.Walk)]
    [InlineData(AnimationNames.Run)]
    [InlineData(AnimationNames.Sleep)]
    [InlineData(AnimationNames.Fall)]
    [InlineData(AnimationNames.Drag)]
    public void Resolves_every_animation_the_behaviour_needs(string name)
    {
        var (animation, _) = Creature.Resolve(name, facingLeft: false);
        Assert.NotEmpty(animation.Frames);
    }

    [Fact]
    public void Frames_fit_on_the_canvas()
    {
        foreach (var frame in Creature.Animations.Values.SelectMany(a => a.Frames))
        {
            Assert.True(frame.FrameSize.Width <= Creature.Canvas.Width);
            Assert.True(frame.FrameSize.Height <= Creature.Canvas.Height);
        }
    }

    [Fact]
    public void Sheet_images_exist()
    {
        var frames = Creature.Animations.Values.Concat(Creature.Particles.Values).SelectMany(a => a.Frames);
        foreach (string path in frames.Select(f => f.ImagePath).Distinct())
            Assert.True(File.Exists(path), path);
    }

    [Fact]
    public void Has_heart_and_zzz_effects()
    {
        Assert.True(Creature.Particles.ContainsKey(ParticleKind.Heart));
        Assert.True(Creature.Particles.ContainsKey(ParticleKind.Zed));
    }

    [Fact]
    public void Has_a_line_for_every_line_key()
    {
        var keys = typeof(LineKeys).GetFields().Select(f => (string)f.GetValue(null)!);
        foreach (string key in keys) Assert.True(Creature.Lines.For("en").Has(key), $"missing line '{key}'");
    }
}
