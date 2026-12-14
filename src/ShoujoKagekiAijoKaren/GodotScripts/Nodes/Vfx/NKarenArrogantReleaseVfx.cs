using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using ShoujoKageki.Core.V1.Presentation;
using ShoujoKagekiAijoKaren.src.Core.Audio;
using ShoujoKagekiAijoKaren.src.Core.Models.Cards.relic;
using System.Collections.Generic;
using static ShoujoKagekiAijoKaren.src.Core.Vfx.NKarenArrogantVfx;

namespace ShoujoKagekiAijoKaren.src.Core.Vfx;

/// <summary>Light follows the native card as it shrinks and spins into the power trail.</summary>
internal partial class NKarenArrogantReleaseVfx(NCard card) : Node2D
{
    private static readonly Color Gold = new("#ffb746"), Silk = new("#fff4cb");
    private readonly CanvasGeometryBatch _lights = new(512);
    private readonly Queue<(Vector2 Point, float Time)> _trail = new();
    private ColorRect _gleam = null!;
    private ShaderMaterial _material = null!;
    private Vector2 _clasp, _top, _burst;
    private float _age, _scale;

    public override void _EnterTree() => CoreEffects.Register(this);

    public override void _Ready()
    {
        PrepareResources();
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        TextureFilter = TextureFilterEnum.Linear;
        ZIndex = 1;
        _gleam = NKarenArrogantHandVfx.CreateGleam(out _material);
        AddChild(_gleam);
        KarenAudioManager.PlaySfx("karen_star_resolve.wav", .24f, 1.08f);
        TrackCard();
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= .92f || !KarenVfxQuality.Enabled || !CombatManager.Instance.IsInProgress
            || !IsInstanceValid(card) || !card.IsVisibleInTree() || card.Model is not KarenArrogant
            || card.GetParent() is NCardHolder)
        {
            Hide();
            QueueFree();
            return;
        }
        TrackCard();
        KarenVfxQuality.Redraw(this);
    }

    private void TrackCard()
    {
        var canvas = card.GetGlobalTransformWithCanvas();
        var pose = GetGlobalTransformWithCanvas().AffineInverse() * canvas;
        _top = pose * new Vector2(0, -231);
        _clasp = pose * new Vector2(-8, -93);
        if (_age < .15f) _burst = _clasp;
        _scale = pose.X.Length();
        _gleam.Visible = KarenVfxQuality.AmbientEffects && _age < .30f;
        if (_gleam.Visible)
        {
            _gleam.Position = pose.Origin - _gleam.PivotOffset;
            _gleam.Scale = Vector2.One * _scale;
            _gleam.Rotation = pose.Rotation;
            _material.SetShaderParameter("release_time", _age);
            _material.SetShaderParameter("hold", 1 - Mathf.SmoothStep(.01f, .19f, _age));
        }
        _trail.Enqueue((_clasp, _age));
        while (_trail.Peek().Time < _age - .13f) _trail.Dequeue();
    }

    public override void _Draw()
    {
        float close = Mathf.SmoothStep(.075f, .15f, _age);
        float flash = Mathf.SmoothStep(.055f, .15f, _age) * (1 - Mathf.SmoothStep(.15f, .39f, _age));
        float fade = 1 - Mathf.SmoothStep(.63f, .90f, _age);
        float flare = fade * (1 - 3.8f * close * (1 - close));
        var point = _top.Lerp(_clasp, close);
        Soft(this, point, new Vector2(180 + 480 * flash, 9 + 7 * flash), Silk, flare);
        Soft(this, point, new Vector2(77, 80) * (1 + flash), Gold, .46f * flare);
        LightRibbon.Star(this, point, 15 + _scale * 17 + 27 * flash, Silk, flare);
        if (!KarenVfxQuality.AmbientEffects) return;

        _lights.Clear();
        // Leave the glint on the actual flight path. The game's red trail remains visible underneath.
        var previous = _trail.Peek().Point;
        foreach (var (p, time) in _trail)
        {
            float a = (1 - (_age - time) / .13f) * close * fade;
            if (p.DistanceSquaredTo(previous) > .1f)
            {
                _lights.Line(previous, p, new Color(Gold, .27f * a), 14 * a);
                _lights.Line(previous, p, new Color(Silk, .86f * a), 3 * a);
            }
            previous = p;
        }
        for (int i = 0; i < 26; i++)
        {
            float t = Mathf.Clamp((_age - .112f - i % 4 * .017f) / (.31f + .035f * (i % 5)), 0, 1);
            if (t is <= 0 or >= 1) continue;
            float side = i % 2 == 0 ? -1 : 1;
            var direction = new Vector2(side, -.23f * side + Mathf.Sin(i * 2.4f) * .64f);
            var p = _burst + direction * ((90 + i % 7 * 35) * (1 - Mathf.Pow(1 - t, 3))) + Vector2.Down * (64 * t * t);
            float a = Mathf.Sin(t * Mathf.Pi);
            var tail = p - direction * (2 + 48 * (1 - t) * (1 - t));
            var normal = direction.Orthogonal() * (.62f + i % 3 * .48f);
            _lights.Strip(tail - normal * .16f, tail + normal * .16f, p + normal, p - normal,
                new Color(Gold, .21f * a), new Color(Silk, a));
            if (i % 5 == 1) _lights.Star(p, 9 * a, .14f, new Color(Silk, a), .27f);
            Soft(this, p, Vector2.One * 35, Gold, .8f * a);
        }
        _lights.Flush(this);
    }
}
