using Godot;
using Terra.Game.Interface;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>What the check of the motion needs from the game: a city that stands still, and the name of each thing.</summary>
public sealed partial class GameView
{
    internal IReadOnlyList<(BuildingType Type, Vector3 Place)> Buildings =>
        [.. _city.Views.Values.Select(view => (view.Building.Type, view.Position))];

    /// <summary>Stops the rules, and hides the panels and the marks. The mouse of the person then changes nothing.</summary>
    internal void StandStill()
    {
        _clock.IsPaused = true;
        foreach (var part in GetChildren().Where(child => child is Controls or Shortcuts or PlayInterface or Placer or Marks or StoneGuide or DirectControl))
        {
            part.ProcessMode = ProcessModeEnum.Disabled;
            part.SetProcessInput(false);
            part.SetProcessUnhandledInput(false);
        }
        _city.Hovered = 0;
    }

    /// <summary>True keeps every roof closed. False opens the ones near the camera, as in play.</summary>
    internal void CloseRoofs(bool isClosed)
    {
        _city.OnlyOpen = isClosed ? 0 : null;
        _people.IsNear = isClosed;
    }

    /// <summary>The name and the place of the thing at a pixel.</summary>
    internal (string Name, Vector3 Place) WhatIsAt(Camera3D camera, Vector2 pixel)
    {
        var aim = _pointer.At(camera, pixel);
        var entity = new Entity(aim.Target);
        if (aim.Target == 0)
        {
            if (camera.GlobalPosition.DistanceTo(aim.Ground) > 2_000)
            {
                return ("sky", aim.Ground);
            }
            return (land.DepthAt(aim.Ground.X, aim.Ground.Z) > 0 ? "water" : "ground", aim.Ground);
        }
        var name = world.TryGet<Building>(entity, out var building) ? building.Type.ToString().ToLowerInvariant()
            : world.Has<Tree>(entity) ? "tree"
            : world.Has<Citizen>(entity) ? "person"
            : world.Has<StoneOutcrop>(entity) ? "stone"
            : world.Has<Pile>(entity) ? "goods" : "thing";
        var at = world.TryGet<Position>(entity, out var place) ? new Vector2(place.X / 1000f, place.Z / 1000f)
            : _city.Views.TryGetValue(aim.Target, out var view) ? new(view.Position.X, view.Position.Z)
            : new(aim.Ground.X, aim.Ground.Z);
        return (name, new(at.X, land.HeightAt(at.X, at.Y), at.Y));
    }
}
