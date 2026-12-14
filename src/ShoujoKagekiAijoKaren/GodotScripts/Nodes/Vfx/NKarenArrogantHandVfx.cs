using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using ShoujoKageki.Core.V1.Presentation;
using ShoujoKagekiAijoKaren.src.Core.Audio;
using ShoujoKagekiAijoKaren.src.Core.Models.Cards.relic;
using System.Linq;
using static ShoujoKagekiAijoKaren.src.Core.Vfx.NKarenArrogantVfx;

namespace ShoujoKagekiAijoKaren.src.Core.Vfx;

/// <summary>Light converges above the title, then glances off the clasp in the portrait.</summary>
internal partial class NKarenArrogantHandVfx(NHandCardHolder holder, NCard card) : Node2D
{
    private static readonly Color Amber = new("#ff893f"), Gold = new("#ffd68b"), Pearl = new("#fff5dc");
    private static readonly Color Iris = new("#9676eb"), Ice = new("#afd2ff");
    private readonly KarenCardBorder _border = new(card);
    private readonly CanvasGeometryBatch _lights = new(1024);
    private readonly Node2D _shade = new() { ShowBehindParent = true, Visible = false };
    private ColorRect _gleam = null!;
    private ShaderMaterial _material = null!;
    private const string ShadeGroup = "KarenArrogantShade";
    private const float ScatterDuration = .58f;
    private TextureRect _portrait = null!;
    private NPlayerTurnBanner? _banner;
    private float _age, _cue, _hoverTime, _dragTime, _lift, _wash, _scatter = ScatterDuration;
    private Vector2 _lag, _lastPosition;
    internal bool Playable { get; set; }

    public override void _EnterTree() => CoreEffects.Register(this);

    public override void _Ready()
    {
        NKarenArrogantVfx.PrepareResources();
        _portrait = card.GetNode<TextureRect>("%Portrait");
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        TextureFilter = TextureFilterEnum.Linear;
        _shade.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mul };
        _shade.Draw += DrawShade;
        AddChild(_shade);
        _gleam = CreateGleam(out _material);
        AddChild(_gleam);
    }

    internal static ColorRect CreateGleam(out ShaderMaterial material)
    {
        material = new ShaderMaterial
        {
            Shader = CoreResources.Load<Shader>("res://materials/vfx/karen_arrogant_gleam.gdshader", nameof(NKarenArrogantHandVfx))
        };
        return new ColorRect
        {
            Size = Vector2.One * 900, PivotOffset = Vector2.One * 450,
            Material = material, ShowBehindParent = true, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    public override void _Process(double delta)
    {
        if (holder.CardNode != card || card.Model is not KarenArrogant model)
        {
            Hide();
            QueueFree();
            return;
        }

        var hand = NPlayerHand.Instance;
        bool inPlay = hand != null && hand.InCardPlay;
        // StartCardPlay reparents the active holder onto the hand until release or cancellation.
        bool dragging = inPlay && holder.GetParent() == hand && hand!.IsAwaitingPlay(holder);
        bool hovering = !inPlay && hand?.FocusedHolder == holder;
        if (!hovering || !Playable) _hoverTime = 0;
        if (!KarenVfxQuality.Enabled || !CombatManager.Instance.IsInProgress
            || model.Pile?.Type != PileType.Hand || model.Owner.PlayerCombatState?.Phase != PlayerTurnPhase.Play)
        {
            _age = _hoverTime = _dragTime = _lift = 0;
            _gleam.Hide();
            _scatter = ScatterDuration;
            SetWash(0);
            CoreEffects.Suppress(this);
            return;
        }

        if (hand == null || hand.CurrentMode != NPlayerHand.Mode.Play || !card.IsVisibleInTree()
            || !dragging && (holder.GetParent() != hand.CardHolderContainer || hand.IsAwaitingPlay(holder)
                || CombatManager.Instance.PlayerActionsDisabled))
        {
            SetWash(0);
            CoreEffects.Suppress(this);
            return;
        }

        float dt = (float)delta;
        if (!Playable)
        {
            if (_age > 0) _scatter = 0;
            _age = _dragTime = _lift = 0;
            _gleam.Hide();
            SetWash(0);
            _scatter += dt;
            CoreEffects.Redraw(this, _scatter < ScatterDuration);
            return;
        }
        // Keep the gold edge immediately visible, but let the turn title fade before the clasp lights up.
        if (_age == 0)
        {
            _banner = NCombatRoom.Instance?.GetChildren().OfType<NPlayerTurnBanner>().FirstOrDefault();
            _cue = 0;
        }
        _age += dt;
        if (hovering) _hoverTime += dt;
        if (dragging && _lift == 0)
        {
            _lag = Vector2.Zero;
            _lastPosition = GlobalPosition;
            KarenAudioManager.PlaySfx("karen_star_step.wav", .15f, 1.14f);
        }
        if (dragging || _lift > 0)
        {
            // The frame tracks the cursor exactly. Only suspended dust has inertia.
            _lag = ((_lag + _lastPosition - GlobalPosition) * Mathf.Exp(-9 * dt)).LimitLength(112);
            _lastPosition = GlobalPosition;
        }
        _lift = Mathf.MoveToward(_lift, dragging ? 1 : 0, dt * (dragging ? 4.4f : 6));
        _dragTime = _lift > 0 ? _dragTime + dt : 0;
        if (hovering || inPlay) _cue = 1.3f;
        else if (_cue < 1.3f && (!IsInstanceValid(_banner) || _banner!.Modulate.A < .12f))
            _cue += dt;
        float hold = Mathf.SmoothStep(0, 1, _lift);
        float wash = _lift > 0 ? hold
            : Mathf.SmoothStep(0, .30f, _cue) * (1 - Mathf.SmoothStep(.58f, 1.3f, _cue));
        SetWash(KarenVfxQuality.AmbientEffects ? wash : 0);
        UpdateGleam(hold);
        KarenVfxQuality.Redraw(this);
    }

    private void UpdateGleam(float hold)
    {
        // The clasp catches the opening reflection just before the top edge flashes.
        float sweep = _lift > 0 ? Mathf.SmoothStep(.20f, 1.22f, _dragTime % 3.1f)
            : _hoverTime > 0 ? Mathf.SmoothStep(.08f, .72f, _hoverTime)
            : _cue >= 1.3f ? Mathf.SmoothStep(.20f, .98f, _age % 3.2f)
            : Mathf.SmoothStep(.06f, .68f, _cue);
        _gleam.Visible = KarenVfxQuality.AmbientEffects && (_wash > 0 || _hoverTime > 0 || sweep is > 0 and < 1);
        if (!_gleam.Visible) return;

        _border.Update(this);
        var scale = _border.FrameSize / new Vector2(300, 422);
        if (scale.X <= 0 || scale.Y <= 0) { _gleam.Hide(); return; }
        var top = _border.TopCenter;
        _gleam.Position = top + Vector2.Down * (_border.FrameSize.Y * .5f) - _gleam.PivotOffset;
        _gleam.Scale = scale;
        var canvas = GetGlobalTransformWithCanvas();
        var portrait = canvas.AffineInverse() * _portrait.GetGlobalTransformWithCanvas();
        var pos = (portrait.Origin - top) / scale;
        var size = portrait.BasisXform(_portrait.Size) / scale;
        _material.SetShaderParameter("portrait", new Vector4(pos.X, pos.Y, size.X, size.Y));
        _material.SetShaderParameter("opening", hold > 0 ? 0 : _wash);
        _material.SetShaderParameter("age", _age);
        _material.SetShaderParameter("sweep", sweep);
        _material.SetShaderParameter("hover", Mathf.SmoothStep(0, .13f, _hoverTime) * (1 - hold));
        _material.SetShaderParameter("hold", hold);
    }

    private void SetWash(float amount)
    {
        if (_wash == 0 && amount == 0) return;
        // Copies share one exposure change, even when several enter the hand together.
        if (_wash == 0) AddToGroup(ShadeGroup);
        if (amount == 0) RemoveFromGroup(ShadeGroup);
        _wash = amount;
        _shade.Visible = amount > 0 && GetTree().GetFirstNodeInGroup(ShadeGroup) == this;
        // In the fan, the next card and its cost must occlude the glow just like the card itself.
        ZIndex = _lift > 0 && amount > 0 ? 1 : 0;
        if (_shade.Visible) _shade.QueueRedraw();
    }

    private void DrawShade()
    {
        _border.Update(this);
        var center = _border.TopCenter + Vector2.Down * 155;
        var tint = Colors.White.Lerp(_lift > 0 ? new Color(.79f, .79f, .88f) : new Color(.94f, .84f, .74f), _wash);
        float far = GetViewportRect().Size.Length() * 2 / GetGlobalTransformWithCanvas().X.Length();
        _lights.Clear();
        // Feather the change in exposure around the card without modifying combat nodes.
        for (int i = 0; i < 24; ++i)
        {
            var u = Vector2.FromAngle(i * Mathf.Tau / 24);
            var v = Vector2.FromAngle((i + 1) * Mathf.Tau / 24);
            var a = center + u * 465;
            var b = center + v * 465;
            _lights.Strip(center + u * 216, center + v * 216, b, a, Colors.White, tint);
            _lights.Strip(a, b, center + v * far, center + u * far, tint, tint);
        }
        _lights.Flush(_shade);
    }

    public override void _Draw()
    {
        if (!IsInstanceValid(_portrait)) return;
        _border.Update(this);
        if (_border.Outline.Length < 2) return;

        if (_age <= 0)
        {
            if (_scatter < ScatterDuration) DrawScatter(_border.TopCenter + Vector2.Up * 26);
            return;
        }
        bool full = KarenVfxQuality.AmbientEffects;
        float flash = Mathf.SmoothStep(.32f, .48f, _cue) * (1 - Mathf.SmoothStep(.53f, 1.02f, _cue));
        float pulse = .5f + .5f * Mathf.Cos((_age - .48f) * Mathf.Tau / 3.2f);
        float hover = Mathf.SmoothStep(0, .15f, _hoverTime);
        float hold = Mathf.SmoothStep(0, 1, _lift);
        float crest = Mathf.SmoothStep(.31f, .45f, _hoverTime) * (1 - Mathf.SmoothStep(.45f, .79f, _hoverTime));
        float a = Mathf.SmoothStep(0, .28f, _age) * (1 - .30f * hover);
        float shine = a * (.46f + .20f * pulse + .21f * flash) + .12f * hover + .15f * hold;
        Vector2 top = _border.TopCenter;
        Vector2 focus = top + Vector2.Up * (14 + 3 * pulse + 4 * hold);
        _lights.Clear();
        if (_dragTime > 0) DrawHeld(top, focus, hold, full);
        else
        {
            if (_wash > 0) DrawOpening(top);
            if (_hoverTime > 0) DrawHover(top, focus, hover);
            if (full) DrawSparks(focus, a * (.63f + .37f * flash));
        }
        _lights.Flush(this);

        DrawPolyline(_border.Outline, new Color(Amber, shine * .13f), 8, true);
        DrawPolyline(_border.Outline, new Color(Gold, shine * .56f), 2, true);
        for (int side = -1; side <= 1; side += 2)
        {
            float t = _age * .16f + side * .25f;
            DrawPolyline(_border.Segment(t, 56), new Color(Pearl, shine), 2.2f, true);
            Soft(this, _border.At(t + .035f), Vector2.One * 56, Gold, shine * .6f);
        }

        Soft(this, top, new Vector2(326, 82), Amber, shine * .59f);
        float accent = Mathf.Pow(pulse, 10) * a * (1 - hover);
        Soft(this, focus, new Vector2(119, 81), Gold, .63f * accent + .42f * crest);
        Soft(this, focus, new Vector2(10, 97), Pearl, .75f * accent);
        Soft(this, focus + Vector2.Up * 18, new Vector2(204, 129), Amber, shine * .50f);
        Soft(this, focus, new Vector2(218 + 178 * flash + 90 * hold + 92 * crest, 7 + 5 * flash), Gold, shine);
        Soft(this, focus, new Vector2(148, 74), Pearl, flash * a * .38f);
        LightRibbon.Star(this, focus, 22 + 6 * pulse + 16 * flash + 12 * crest + 6 * hold + 10 * accent, Gold, shine);
        LightRibbon.Star(this, focus, 10 + 8 * flash, Pearl, shine, Mathf.Pi / 4);

        // Follow the painted highlight, leaving the title, cost and rules text unobscured.
        var portrait = GetGlobalTransformWithCanvas().AffineInverse() * _portrait.GetGlobalTransformWithCanvas();
        var clasp = portrait * (_portrait.Size * new Vector2(.495f, .21f));
        float glint = Mathf.Max(flash + crest, Mathf.Pow(.5f + .5f * Mathf.Cos((_age - .68f) * Mathf.Tau / 3.2f), 8));
        Soft(this, clasp, new Vector2(140, 72), Gold, a * (.10f + .20f * glint));
        LightRibbon.Star(this, clasp, 8 + 20 * glint, Pearl, a * (.30f + .48f * glint), -.28f);
    }

    private void DrawHover(Vector2 top, Vector2 focus, float hover)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var corner = top + Vector2.Right * (side * (_border.FrameSize.X * .5f + 4));
            float t = Mathf.SmoothStep(0, .50f, _hoverTime - (side > 0 ? .05f : 0));
            float glow = hover * (1 - Mathf.SmoothStep(.82f, 1, t));
            Soft(this, corner + Vector2.Down * 54, new Vector2(70, 266), Gold, hover * .26f);
            if (glow <= 0) continue;
            var start = corner + Vector2.Down * (_border.FrameSize.Y * .82f);
            var p = LightRibbon.Curve(start, corner, corner, focus, t);
            Soft(this, p, new Vector2(92, 115), Amber, glow * .78f);
            _lights.Star(p, 16, .14f, new Color(Pearl, glow));
            for (int i = 1; i <= 12; ++i)
            {
                var q = LightRibbon.Curve(start, corner, corner, focus, Mathf.Max(0, t - i * .018f));
                _lights.Line(p, q, new Color(Gold, glow * (1 - i / 12f)), 2.4f);
                p = q;
            }
        }
    }

    private void DrawHeld(Vector2 top, Vector2 focus, float hold, bool full)
    {
        var size = _border.FrameSize;
        var bottom = top + Vector2.Down * size.Y;
        float catchLight = hold * (1 - Mathf.SmoothStep(.21f, .65f, _dragTime));
        Soft(this, focus, new Vector2(260, 72), Gold, .48f * catchLight);
        Soft(this, focus, new Vector2(390, 10), Pearl, .72f * catchLight);
        Soft(this, focus, new Vector2(96, 81), Gold, .46f * catchLight);
        Soft(this, bottom + Vector2.Down * 13, new Vector2(420, 94), Iris, .41f * hold);
        if (!full) return;

        // Flecks rotate edge-on and drift apart on the way up. Only a few catch the key at once.
        for (int i = 0; i < 42; ++i)
        {
            float seed = Mathf.PosMod(i * .7548777f, 1);
            float depth = Mathf.PosMod(i * .5698403f, 1);
            float t = Mathf.PosMod(_age * (.21f + .36f * depth) + seed, 1);
            float drift = Mathf.Sin(5 * t + 16 * seed + i) * 15;
            float spread = size.X * .5f + 24 + drift + 92 * seed * seed + 28 * t;
            int side = i % 2 == 0 ? -1 : 1;
            var lag = _lag * (.26f + .74f * depth);
            var p = bottom + new Vector2(side * (spread + Mathf.Max(0, side * lag.X)), 46 - t * (size.Y + 174) + lag.Y);
            float fade = hold * Mathf.Sin(t * Mathf.Pi);
            float spin = _age * (1.9f + 2.2f * seed) + i * 7.3f;
            float glint = Mathf.Pow(Mathf.Abs(Mathf.Sin(spin)), 10);
            float light = fade * (.19f + .81f * glint) * (.55f + depth);
            var tint = Ice.Lerp(Gold, Mathf.SmoothStep(.14f, .80f, t));
            var axis = Vector2.FromAngle(spin * .3f) * (1 + 4 * depth) + lag * .08f;
            _lights.Line(p - axis, p + axis, new Color(tint, light), 1.1f + depth * 1.8f);
            Soft(this, p, Vector2.One * (13 + 28 * depth), tint, light * .65f);
            if (i % 6 == 0) _lights.Star(p, 6 + 11 * depth, .12f, new Color(Pearl, fade * glint), .22f);
        }
    }

    private void DrawOpening(Vector2 top)
    {
        // Lift just a few flecks off the exposed edge, even in a crowded hand.
        for (int i = 0; i < 14; i++)
        {
            float seed = Mathf.PosMod(i * .618034f, 1);
            float t = (_cue - .28f - seed * .24f) / (.61f + .06f * (i % 4));
            if (t is <= 0 or >= 1) continue;
            float x = (seed - .5f) * _border.FrameSize.X;
            var p = top + new Vector2(x * (1 + .36f * t) + 13 * Mathf.Sin(i + 4 * t),
                -8 - (80 + 28 * (i % 4)) * t * (2 - t));
            float a = Mathf.Sin(t * Mathf.Pi) * (.52f + .4f * seed);
            Soft(this, p, Vector2.One * (18 + 24 * seed), Gold, .62f * a);
            _lights.Quad(p, new Vector2(2 + seed, 3 + 4 * seed), i + t * 4, new Color(Pearl, a));
        }
    }

    private void DrawScatter(Vector2 center)
    {
        float t = _scatter / ScatterDuration;
        float a = 1 - Mathf.SmoothStep(.1f, .95f, t);
        Soft(this, center, new Vector2(260, 104) * (1 + t), Gold, a * a);
        Soft(this, center, new Vector2(320, 18), Pearl, a * a);
        if (!KarenVfxQuality.AmbientEffects) return;
        _lights.Clear();
        for (int i = 0; i < 26; i++)
        {
            var velocity = Vector2.FromAngle(i * 2.4f) * (58 + i % 5 * 32);
            var p = center + velocity * (t * (2 - t)) + Vector2.Up * (115 * t - 42 * t * t);
            _lights.Star(p, (6 + i % 4 * 3) * a, .23f, new Color(Pearl, a), t * i);
            Soft(this, p, Vector2.One * 34, Gold, .7f * a);
        }
        _lights.Flush(this);
    }

    private void DrawSparks(Vector2 focus, float alpha)
    {
        for (int i = 0; i < 19; i++)
        {
            float seed = Mathf.PosMod(.618f * i, 1);
            float t = Mathf.PosMod(_age * (.26f + .29f * seed) + i * .41f, 1);
            float x = 130 * Mathf.Sin(i * 2.4f) * (.62f + t) + 22 * Mathf.Sin(4 * t + i);
            var p = focus + new Vector2(x, 12 - t * (81 + 21 * (i % 5)));
            float twinkle = Mathf.Pow(Mathf.Abs(Mathf.Sin(_age * 2.3f + i)), 6);
            float intensity = Mathf.Sin(Mathf.Pi * t) * alpha * (.42f + .58f * twinkle);
            Soft(this, p, Vector2.One * (10 + 12 * seed), Gold, intensity);
            if (i % 4 == 0) _lights.Star(p, 6 + 12 * twinkle, .16f, new Color(Pearl, intensity), .22f);
        }
    }
}
