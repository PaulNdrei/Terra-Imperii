using Godot;
using Terra.Game.Audio;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Hearing;

namespace Terra.Game.Saves;

/// <summary>The page of the loudness. A slider works at once, and lets its channel sound when the player lets go.</summary>
internal abstract partial class MenuLayer
{
    private const float SoundNameWidth = 190;

    // A key moves a slider in steps. The sample waits until the last one.
    private const double SecondsToSample = 0.4;

    protected void ShowSound()
    {
        Page(
            Texts["menu.sounds"],
            Loudness("All", choice => choice.All, (choice, loud) => choice with { All = loud }, () => Sounds.Play(CityLook.GoodNews)),
            Loudness("Music", choice => choice.Music, (choice, loud) => choice with { Music = loud }, MusicPlayer.Sample),
            Loudness("Sounds", choice => choice.Sounds, (choice, loud) => choice with { Sounds = loud }, () => Sounds.Play(Sound.Hammer)),
            Loudness("Nature", choice => choice.Nature, (choice, loud) => choice with { Nature = loud }, () => Sounds.Play(Sound.Blackbird)),
            Style.Row(
                8,
                Wide(new StoneButton("menu.music", Texts["menu.music", IsOn(SoundSwitch.IsMusicOff)], () => Mute("menu.music", SoundSwitch.TurnMusic))),
                Wide(new StoneButton("menu.sound", Texts["menu.sound", IsOn(SoundSwitch.IsAllOff)], () => Mute("menu.sound", SoundSwitch.TurnAll)))),
            Help("sounds.help"),
            Choice("menu.back", () => Go(ShowOptions)));
    }

    private static string IsOn(bool isOff) => Texts[isOff ? "menu.off" : "menu.on"];

    private void Mute(string key, Action turn)
    {
        turn();
        Go(ShowSound);
        Stay(key);
    }

    private HBoxContainer Loudness(string name, Func<SoundChoice, int> now, Func<SoundChoice, int, SoundChoice> with, Action sample)
    {
        var label = Style.Text(Texts[$"sounds.{name}"], 17);
        label.CustomMinimumSize = new(SoundNameWidth, 0);
        var value = Style.Text(Texts["sounds.value", now(SoundSwitch.Loudness)], 16, Style.SoftInk);
        value.CustomMinimumSize = new(56, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        var slider = new StoneSlider($"sounds.{name}", now(SoundSwitch.Loudness));
        var wait = new Godot.Timer { OneShot = true, WaitTime = SecondsToSample };
        slider.AddChild(wait);
        var isHeld = false;
        void Finish()
        {
            SoundSwitch.Keep();
            sample();
        }
        slider.DragStarted += () => isHeld = true;
        slider.DragEnded += isChanged =>
        {
            isHeld = false;
            if (isChanged)
            {
                wait.Stop();
                Finish();
            }
        };
        slider.ValueChanged += loud =>
        {
            var (wasMusicOff, wasAllOff) = (SoundSwitch.IsMusicOff, SoundSwitch.IsAllOff);
            SoundSwitch.Change(with(SoundSwitch.Loudness, (int)loud));
            value.Text = Texts["sounds.value", (int)loud];
            if ((wasMusicOff, wasAllOff) != (SoundSwitch.IsMusicOff, SoundSwitch.IsAllOff))
            {
                NameMutes();
            }
            if (!isHeld)
            {
                wait.Start();
            }
        };
        wait.Timeout += Finish;

        // The page can go before the timer ends, or with the knob still in the hand.
        slider.TreeExiting += () =>
        {
            if (isHeld || !wait.IsStopped())
            {
                SoundSwitch.Keep();
            }
        };
        return Style.Row(10, label, slider, value);
    }

    // The slider in the hand must stay, so only the words of the two buttons change.
    private void NameMutes()
    {
        foreach (var button in _middle.FindChildren("*", owned: false).OfType<StoneButton>())
        {
            button.Text = button.Key switch
            {
                "menu.music" => Texts["menu.music", IsOn(SoundSwitch.IsMusicOff)],
                "menu.sound" => Texts["menu.sound", IsOn(SoundSwitch.IsAllOff)],
                _ => button.Text,
            };
        }
    }
}
