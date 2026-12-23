using Godot;

namespace Terra.Game.People;

/// <summary>
/// The soft shadow of the sun makes small dots on the clothes of a near person. A better filter removes them, but it
/// costs some frames in each second. So it is on only while the camera is near a person.
/// </summary>
internal sealed class NearShadows
{
    // The height of the nearest person in pixels. The space between the two numbers stops a change at each step.
    private const float On = 190;
    private const float Off = 150;

    private bool _fine;

    /// <summary>
    /// `tallest` is the height of the nearest person, in pixels. The change takes 60 ms, so a flight to a person asks for
    /// it before the camera moves, with `isAsked`.
    /// </summary>
    public void Follow(float tallest, bool isAsked)
    {
        var fine = isAsked || tallest > (_fine ? Off : On);
        if (fine != _fine)
        {
            _fine = fine;
            Set(fine ? RenderingServer.ShadowQuality.SoftHigh : Usual());
        }
    }

    /// <summary>Gives the filter of the project back.</summary>
    public void Stop()
    {
        if (_fine)
        {
            _fine = false;
            Set(Usual());
        }
    }

    private static RenderingServer.ShadowQuality Usual() =>
        (RenderingServer.ShadowQuality)ProjectSettings.GetSetting("rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality").AsInt32();

    private static void Set(RenderingServer.ShadowQuality quality) => RenderingServer.DirectionalSoftShadowFilterSetQuality(quality);
}
