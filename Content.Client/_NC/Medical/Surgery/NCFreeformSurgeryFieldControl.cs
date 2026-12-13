// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using System.Numerics;
using Content.Client.Clickable;
using Content.Shared._NC.Combat.Targeting;
using Content.Shared._NC.Medical.Anatomy;
using Content.Shared._NC.Medical.Surgery;
using Content.Shared._NC.Medical.Wounds;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.Utility;
using Robust.Shared.Input;
using Robust.Shared.Graphics.RSI;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._NC.Medical.Surgery;

/// <summary>
/// NC sprite-only surgical body. The outer silhouette, incisions, retracted skin, tissue, bones and organs are
/// composed in one coordinate space. Client clicks provide only a normalized contact point; the server resolves the
/// real region, structure and medical mutation.
/// </summary>
public sealed partial class NCFreeformSurgeryFieldControl : Container
{
    private const float CanvasPadding = 12f;
    // Fraction of the aperture width by which each half of an opened skull is pushed outwards.
    private const float OpenedBoneGap = 0.13f;

    private static readonly Color Canvas = Color.FromHex("#030B0F");
    private static readonly Color Grid = Color.FromHex("#16404458");
    private static readonly Color Border = Color.FromHex("#36D7C8C0");
    private static readonly Color HoverOutline = Color.FromHex("#FFE66DDD");
    private static readonly Color OpenedCasingTint = Color.FromHex("#9C8478");

    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IResourceCache _resources = default!;
    [Dependency] private IClickMapManager _clickMaps = default!;
    [Dependency] private IGameTiming _timing = default!;

    public event Action<ProtoId<NCTargetZonePrototype>, NCWoundSurface, Guid?, int?, float, Vector2>?
        InteractionRequested;
    public event Action<ProtoId<NCTargetZonePrototype>, NCWoundSurface, Vector2>? AttachRequested;
    public event Action<ProtoId<NCTargetZonePrototype>, NCWoundSurface, Guid?>? SiteRequested;
    public event Action<float>? DepthAdjusted;
    /// <summary>NC: The zone and structure under the cursor changed (either may be null).</summary>
    public event Action<ProtoId<NCTargetZonePrototype>?, string?>? HoverChanged;

    private readonly SchematicBodyField _body;
    private ProtoId<NCAnatomyProfilePrototype>? _profile;

    public NCFreeformSurgeryFieldControl()
    {
        IoCManager.InjectDependencies(this);
        MinSize = new Vector2(520f, 460f);
        HorizontalExpand = true;
        VerticalExpand = true;
        RectClipContent = true;
        MouseFilter = MouseFilterMode.Ignore;

        _body = new SchematicBodyField(_clickMaps, _timing);
        _body.InteractionRequested +=
            (zone, surface, wound, structure, minimumDepth, position) =>
                InteractionRequested?.Invoke(zone, surface, wound, structure, minimumDepth, position);
        _body.AttachRequested +=
            (zone, surface, point) => AttachRequested?.Invoke(zone, surface, point);
        _body.SiteRequested +=
            (zone, surface, incision) => SiteRequested?.Invoke(zone, surface, incision);
        _body.DepthAdjusted += delta => DepthAdjusted?.Invoke(delta);
        _body.HoverChanged += (zone, structure) => HoverChanged?.Invoke(zone, structure);
        AddChild(_body);
    }

    public void SetState(NCFreeformSurgeryState state, float predictedDepth)
    {
        if (_profile != state.AnatomyProfile)
        {
            _profile = state.AnatomyProfile;
            RebuildAtlas(state.AnatomyProfile);
        }

        _body.SetState(state, predictedDepth);
    }

    public void SetPredictedDepth(float depth)
    {
        _body.SetPredictedDepth(depth);
    }

    /// <summary>NC: Shows the held instrument next to the cursor while it is over the field.</summary>
    public void SetTool(EntProtoId? tool)
    {
        _body.ToolIcon = tool is { } id && _prototypes.HasIndex(id)
            ? IoCManager.Resolve<IEntitySystemManager>().GetEntitySystem<SpriteSystem>().GetPrototypeIcon(id).Default
            : null;
    }

    /// <summary>Magnifies the selected operative zone while its incision is open.</summary>
    public void SetZoomEnabled(bool enabled)
    {
        _body.ZoomEnabled = enabled;
    }

    public void ResolvePendingInteraction()
    {
        _body.ResolvePendingInteraction();
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        _body.Measure(availableSize);
        return MinSize;
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        // NC: Preserve the authored pixel aspect ratio. Stretching the silhouette would also distort the
        // alpha hit map and make an organ appear somewhere other than its authoritative normalized position.
        var available = Vector2.Max(finalSize - new Vector2(CanvasPadding * 2f), Vector2.One);
        var canvas = Vector2.Max(_body.CanvasSize, Vector2.One);
        var scale = MathF.Min(available.X / canvas.X, available.Y / canvas.Y);
        var size = canvas * MathF.Max(0.01f, scale);
        var position = (finalSize - size) * 0.5f;
        _body.Arrange(UIBox2.FromDimensions(position, size));
        return finalSize;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        var bounds = PixelSizeBox;
        handle.DrawRect(bounds, Canvas);
        for (var step = 1; step < 10; step++)
        {
            var x = PixelWidth * step / 10f;
            var y = PixelHeight * step / 10f;
            handle.DrawLine(new Vector2(x, 0f), new Vector2(x, PixelHeight), Grid);
            handle.DrawLine(new Vector2(0f, y), new Vector2(PixelWidth, y), Grid);
        }
        handle.DrawRect(bounds, Border, filled: false);
    }

    private void RebuildAtlas(ProtoId<NCAnatomyProfilePrototype> profileId)
    {
        if (string.IsNullOrEmpty(profileId.Id) ||
            !_prototypes.TryIndex(profileId, out var anatomy) ||
            !_prototypes.TryIndex(anatomy.SurgicalField, out NCFreeformSurgeryProfilePrototype? surgery) ||
            !_resources.TryGetResource<TextureResource>(surgery.BodySilhouette, out var silhouette) ||
            !_resources.TryGetResource<TextureResource>(surgery.BodyLayerAtlas, out var bodyLayers) ||
            !_resources.TryGetResource<RSIResource>(surgery.AnatomyRsi, out var anatomy3) ||
            !_resources.TryGetResource<TextureResource>(surgery.WoundAtlas, out var woundTexture) ||
            !TryGetForeignBodyTexture(surgery.ForeignBodySprite, out var foreignBodyTexture) ||
            surgery.OpeningAtlas is { } openingPath && !_resources.TryGetResource<TextureResource>(openingPath, out _) ||
            surgery.ZoneAtlas is { } zonePath && !_resources.TryGetResource<TextureResource>(zonePath, out _))
        {
            _body.Configure(new Vector2(128f, 192f), [], null);
            return;
        }

        var zones = new List<ZoneProjection>(surgery.BodyZones.Count);
        foreach (var (zoneId, definition) in surgery.BodyZones)
        {
            if (!anatomy.TargetZones.Contains(zoneId) ||
                !_prototypes.TryIndex(zoneId, out NCTargetZonePrototype? zone))
            {
                continue;
            }

            zones.Add(new ZoneProjection(
                zoneId,
                UIBox2.FromDimensions(definition.Position, definition.Size),
                definition.OpeningSize,
                definition.InteractionAnchor,
                zone.HitPriority,
                definition.OpeningTile));
        }

        var visuals = new SurgeryVisuals(
            surgery,
            silhouette.Texture,
            bodyLayers.Texture,
            anatomy3.RSI,
            woundTexture.Texture,
            foreignBodyTexture,
            surgery.OpeningAtlas is { } openings ? _resources.GetResource<TextureResource>(openings).Texture : null,
            surgery.ZoneAtlas is { } zoneTiles ? _resources.GetResource<TextureResource>(zoneTiles).Texture : null);
        _body.Configure(
            surgery.BodyCanvasSize,
            zones.OrderByDescending(zone => zone.Priority)
                .ThenBy(zone => zone.Bounds.Size.LengthSquared())
                .ToArray(),
            visuals);
    }

    private bool TryGetForeignBodyTexture(ResPath path, out Texture texture)
    {
        texture = default!;
        // Existing profiles reference a state PNG. Read the RSI frame instead of loading its packed PNG
        // as a raw texture (which warns and would also display the entire sheet for animated states).
        if (path.Directory.ToString().EndsWith(".rsi", StringComparison.Ordinal))
        {
            if (!_resources.TryGetResource<RSIResource>(path.Directory, out var resource) ||
                !resource.RSI.TryGetState(new RSI.StateId(path.FilenameWithoutExtension), out var state))
                return false;
            texture = state.GetFrame(RsiDirection.South, 0);
            return true;
        }

        if (!_resources.TryGetResource<TextureResource>(path, out var raw))
            return false;
        texture = raw.Texture;
        return true;
    }

    private readonly record struct ZoneProjection(
        ProtoId<NCTargetZonePrototype> Zone,
        UIBox2 Bounds,
        Vector2 OpeningSize,
        Vector2 InteractionAnchor,
        int Priority,
        int OpeningTile);

    private sealed record SurgeryVisuals(
        NCFreeformSurgeryProfilePrototype Profile,
        Texture BodySilhouette,
        Texture BodyLayerAtlas,
        RSI Anatomy,
        Texture WoundAtlas,
        Texture ForeignBodySprite,
        Texture? OpeningAtlas,
        Texture? ZoneAtlas);

    /// <summary>
    /// One persistent interactive composition. A scalpel click creates a canonical data-driven incision; every
    /// later tool click operates at the exact displayed zone or exposed structure coordinate.
    /// </summary>
    private sealed class SchematicBodyField : Control
    {
        public event Action<ProtoId<NCTargetZonePrototype>, NCWoundSurface, Guid?, int?, float, Vector2>?
            InteractionRequested;
        public event Action<ProtoId<NCTargetZonePrototype>, NCWoundSurface, Vector2>? AttachRequested;
        public event Action<ProtoId<NCTargetZonePrototype>, NCWoundSurface, Guid?>? SiteRequested;
        public event Action<float>? DepthAdjusted;
        public event Action<ProtoId<NCTargetZonePrototype>?, string?>? HoverChanged;

        /// <summary>NC: Icon of the held instrument, drawn at the cursor.</summary>
        public Texture? ToolIcon { get; set; }

        private Vector2? _mouse;
        private ProtoId<NCTargetZonePrototype>? _hoverZone;
        private string? _hoverName;
        private static readonly Color SelectedZoneColor = Color.FromHex("#5CFF7A");
        private static readonly Color HoverZoneColor = Color.FromHex("#C8FFD2");

        private readonly IClickMapManager _clickMaps;
        private readonly IGameTiming _timing;
        // NC: The last structures seen in each zone, so an open neighbouring site (the other half of the torso)
        // still shows its organs while the operator works in this one. They are drawn only, never hit-tested.
        private readonly Dictionary<ProtoId<NCTargetZonePrototype>, NCFreeformSurgeryStructureSummary[]> _seenStructures = new();
        private NCFreeformSurgeryState? _state;
        private SurgeryVisuals? _visuals;
        private ZoneProjection[] _zones = [];
        private Vector2 _canvasSize = new(128f, 192f);
        private float _predictedDepth;
        private bool _awaitingInteractionResult;
        private ProtoId<NCTargetZonePrototype> _pendingZone;
        private NCWoundSurface _pendingSurface;
        private int _hoverHandle;
        private Vector2? _pendingPosition;
        private NCFreeformSurgeryAction? _pendingAction;

        private static readonly Color RetainedBallisticOuter = Color.FromHex("#5A070A");
        private static readonly Color RetainedBallisticInner = Color.FromHex("#F13B43");
        private static readonly Color ExtractedBallisticOuter = Color.FromHex("#A62C35");
        private static readonly Color ExtractedBallisticInner = Color.FromHex("#17090B");

        public Vector2 CanvasSize => _canvasSize;

        /// <summary>Magnify the operative zone while one of its incisions is open.</summary>
        public bool ZoomEnabled { get; set; } = true;

        private const float MaximumZoom = 3.5f;
        private const float ZoomZoneFill = 0.82f;

        public SchematicBodyField(IClickMapManager clickMaps, IGameTiming timing)
        {
            _clickMaps = clickMaps;
            _timing = timing;
            MouseFilter = MouseFilterMode.Stop;
            RectClipContent = true;
            HorizontalExpand = true;
            VerticalExpand = true;
        }

        public void Configure(Vector2 canvasSize, ZoneProjection[] zones, SurgeryVisuals? visuals)
        {
            _canvasSize = Vector2.Max(canvasSize, Vector2.One);
            _zones = zones;
            _visuals = visuals;
        }

        public void SetState(NCFreeformSurgeryState state, float predictedDepth)
        {
            _state = state;
            _seenStructures[state.SelectedZone] = state.Structures.ToArray();
            _predictedDepth = Math.Clamp(predictedDepth, 0f, 1f);
        }

        public void SetPredictedDepth(float depth)
        {
            _predictedDepth = Math.Clamp(depth, 0f, 1f);
        }

        public void ResolvePendingInteraction()
        {
            _awaitingInteractionResult = false;
            _pendingPosition = null;
            _pendingAction = null;
        }

        protected override void KeyBindDown(GUIBoundKeyEventArgs args)
        {
            base.KeyBindDown(args);
            if (_state == null || _visuals == null ||
                (args.Function != EngineKeyFunctions.Use && args.Function != EngineKeyFunctions.UseSecondary))
            {
                return;
            }

            var action = ResolveSelectedAction();
            // The view may be magnified; every hit test below works in the unmagnified content space.
            var pointer = ViewToContent(args.RelativePixelPosition);
            var zone = default(ProtoId<NCTargetZonePrototype>);
            var surface = _state.Surface;
            var local = Vector2.Zero;
            var screenIncision = default(NCFreeformSurgeryIncisionSummary);
            // NC: While only retracted soft tissue is visible, a cutting mode must deepen the canonical incision.
            // Invisible wound markers and not-yet-drawn structures must not steal this transition to the rib cage.
            var forceRetractedIncision = action is (NCFreeformSurgeryAction.Incise or
                    NCFreeformSurgeryAction.Autopsy) &&
                TryResolveRetractedIncisionAtScreen(
                    pointer,
                    out zone,
                    out local,
                    out screenIncision);
            if (forceRetractedIncision)
                surface = screenIncision.Surface;

            // NC: Outside that one layer transition, wounds and retained projectiles keep first priority. Their
            // stable ids make overlapping trauma deterministic and select the original impact surface.
            var screenWound = default(NCFreeformSurgeryWoundSummary);
            var hitWound = !forceRetractedIncision && TryResolveWoundAtScreen(
                pointer,
                out screenWound,
                out local);
            if (hitWound)
            {
                zone = screenWound.Zone;
                surface = screenWound.Surface;
            }
            Guid? woundId = hitWound ? screenWound.WoundId : null;
            var screenStructure = default(NCFreeformSurgeryStructureSummary);
            var hitStructure = !forceRetractedIncision && !hitWound && TryResolveStructureAtScreen(
                pointer,
                out zone,
                out surface,
                out local,
                out screenStructure);
            var hitIncision = forceRetractedIncision ||
                              !hitWound && !hitStructure && TryResolveIncisionAtScreen(
                                  pointer,
                                  out zone,
                                  out local,
                                  out screenIncision);
            if (hitIncision)
                surface = screenIncision.Surface;
            if (!hitWound && !hitStructure && !hitIncision &&
                !TryResolvePoint(pointer, out zone, out local))
            {
                return;
            }

            if (_awaitingInteractionResult)
            {
                args.Handle();
                return;
            }

            if (args.Function == EngineKeyFunctions.UseSecondary)
            {
                // NC: RMB keeps attaching clamps and retractors. With any other tool it lists every exposed
                // structure under the cursor so an overlapped organ can be targeted explicitly.
                if (action != null && !ResolveSelectedAttachable() && !hitWound &&
                    TryOpenStructureMenu(pointer, args.PointerLocation.Position, action.Value))
                {
                    args.Handle();
                    return;
                }

                AttachRequested?.Invoke(zone, surface, local);
                args.Handle();
                return;
            }

            if (action == null)
            {
                if (hitIncision)
                    SiteRequested?.Invoke(zone, surface, screenIncision.IncisionId);
                else if (TryResolveIncision(zone, surface, local, out var incision))
                    SiteRequested?.Invoke(zone, surface, incision.IncisionId);
                args.Handle();
                return;
            }
            SubmitInteraction(
                zone,
                surface,
                woundId,
                hitStructure ? screenStructure : null,
                local,
                action.Value,
                hitIncision);
            args.Handle();
        }

        private void SubmitInteraction(
            ProtoId<NCTargetZonePrototype> zone,
            NCWoundSurface surface,
            Guid? woundId,
            NCFreeformSurgeryStructureSummary? structure,
            Vector2 local,
            NCFreeformSurgeryAction action,
            bool hitIncision)
        {
            if (!TryGetZone(zone, out var projection))
                return;
            // NC: The server authors the static cut geometry. Cutting actions still transmit the real cursor
            // point so a repeated scalpel click can damage the exposed sprite under it.
            var contact = action == NCFreeformSurgeryAction.Retract ||
                          action == NCFreeformSurgeryAction.Suture && hitIncision
                ? Vector2.Clamp(projection.InteractionAnchor, Vector2.Zero, Vector2.One)
                : local;

            _awaitingInteractionResult = true;
            _pendingZone = zone;
            _pendingSurface = surface;
            _pendingPosition = contact;
            _pendingAction = action;
            InteractionRequested?.Invoke(
                zone,
                surface,
                woundId,
                structure?.Handle,
                structure?.MinimumDepth ?? 0f,
                contact);
        }

        private bool ResolveSelectedAttachable()
        {
            if (_state == null)
                return false;
            foreach (var capability in _state.Capabilities)
            {
                if (capability.Selected)
                    return capability.Attachable;
            }
            return false;
        }

        /// <summary>
        /// NC: Every exposed structure under the cursor, deepest first. Unlike the left click, which follows the
        /// depth slider, this lets the surgeon choose an organ that a larger neighbour overlaps.
        /// </summary>
        private bool TryResolveStructuresAtScreen(
            Vector2 screenPoint,
            out ProtoId<NCTargetZonePrototype> zone,
            out NCWoundSurface surface,
            out Vector2 local,
            out List<NCFreeformSurgeryStructureSummary> structures)
        {
            zone = default;
            surface = default;
            if (!TryGetStructureCandidates(screenPoint, out var incision, out local, out structures))
                return false;

            structures = structures
                .OrderByDescending(value => value.MinimumDepth)
                .ThenByDescending(value => value.Handle)
                .ToList();
            zone = incision.Zone;
            surface = incision.Surface;
            return true;
        }

        private bool TryOpenStructureMenu(Vector2 contentPoint, Vector2 menuPosition, NCFreeformSurgeryAction action)
        {
            if (!TryResolveStructuresAtScreen(contentPoint, out var zone, out var surface, out var local,
                    out var structures) ||
                structures.Count == 0)
            {
                return false;
            }

            var popup = new Popup();
            var list = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 2 };
            list.AddChild(new Label { Text = Loc.GetString("nc-surgery-structure-menu-header") });
            foreach (var structure in structures)
            {
                var chosen = structure;
                var button = new Button
                {
                    Text = chosen.Name,
                    HorizontalExpand = true,
                    TextAlign = Label.AlignMode.Left,
                };
                button.OnPressed += _ =>
                {
                    popup.Close();
                    if (!_awaitingInteractionResult)
                        SubmitInteraction(zone, surface, null, chosen, local, action, false);
                };
                list.AddChild(button);
            }
            popup.AddChild(new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#061519F0"),
                    BorderColor = Border,
                    BorderThickness = new Thickness(1f),
                    ContentMarginLeftOverride = 6f,
                    ContentMarginRightOverride = 6f,
                    ContentMarginTopOverride = 4f,
                    ContentMarginBottomOverride = 4f,
                },
                Children = { list },
            });
            UserInterfaceManager.ModalRoot.AddChild(popup);
            popup.Open(UIBox2.FromDimensions(menuPosition, Vector2.One));
            return true;
        }

        protected override void MouseMove(GUIMouseMoveEventArgs args)
        {
            base.MouseMove(args);
            var content = ViewToContent(args.RelativePixelPosition);
            _mouse = args.RelativePixelPosition;
            ToolTip = ResolveStructureTooltip(content);
            // NC: The step hint names the zone and the structure under the cursor.
            ProtoId<NCTargetZonePrototype>? zone = null;
            if (_hoverHandle > 0 && _state != null)
                zone = _state.SelectedZone;
            else if (TryResolvePoint(content, out var pointed, out _))
                zone = pointed;
            var name = _hoverHandle > 0 ? ToolTip : null;
            if (zone == _hoverZone && name == _hoverName)
                return;
            _hoverZone = zone;
            _hoverName = name;
            HoverChanged?.Invoke(zone, name);
        }

        protected override void MouseExited()
        {
            base.MouseExited();
            _hoverHandle = 0;
            _mouse = null;
            if (_hoverZone != null || _hoverName != null)
            {
                _hoverZone = null;
                _hoverName = null;
                HoverChanged?.Invoke(null, null);
            }
        }

        protected override void MouseWheel(GUIMouseWheelEventArgs args)
        {
            base.MouseWheel(args);
            if (MathHelper.CloseTo(args.Delta.Y, 0f))
                return;
            DepthAdjusted?.Invoke(args.Delta.Y * 0.04f);
            args.Handle();
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);
            var zoomed = TryGetView(out var zoom, out var center);
            if (zoomed)
            {
                handle.SetTransform(Matrix3x2.CreateTranslation(-center) * Matrix3x2.CreateScale(zoom) *
                                    Matrix3x2.CreateTranslation(PixelSize * 0.5f + GlobalPixelPosition));
            }

            DrawContent(handle);
            if (zoomed)
                handle.SetTransform(Matrix3x2.CreateTranslation(GlobalPixelPosition));

            // NC: The held instrument follows the cursor, drawn in view space so zoom does not move it.
            if (ToolIcon is { } icon && _mouse is { } mouse)
            {
                var size = (Vector2) icon.Size * MathF.Max(1f, MathF.Round(UIScale * 2f));
                handle.DrawTextureRect(icon, UIBox2.FromDimensions(mouse + new Vector2(6f, 6f), size), Color.White.WithAlpha(0.92f));
            }
        }

        /// <summary>
        /// Zoom is a pure view transform. Drawing runs under it and input is mapped back through
        /// <see cref="ViewToContent"/>, so the magnified field is clicked exactly like the normal one.
        /// </summary>
        private bool TryGetView(out float zoom, out Vector2 center)
        {
            zoom = 1f;
            center = PixelSize * 0.5f;
            if (!ZoomEnabled || _state == null || _visuals == null || PixelWidth <= 0f || PixelHeight <= 0f ||
                !TryGetZone(_state.SelectedZone, out var projection) ||
                !TryResolveOpenIncision(_state.SelectedZone, _state.Surface, out _))
                return false;

            var bounds = ZoneScreenBounds(projection);
            // NC: Fit the whole open torso window when the neighbouring half is open too.
            if (TryResolveOpenIncision(_state.SelectedZone, _state.Surface, out var selectedOpen) &&
                TryOpeningRects(selectedOpen, out var selectedSite, out _))
            {
                bounds = selectedSite;
                foreach (var other in _state.Incisions)
                {
                    if (other.Zone == _state.SelectedZone || other.Sutured ||
                        other.EdgeSeparation < _visuals.Profile.MinimumOpenRetraction ||
                        !TryOpeningRects(other, out var otherSite, out _) || !otherSite.Intersects(selectedSite))
                        continue;
                    bounds = new UIBox2(MathF.Min(bounds.Left, otherSite.Left), MathF.Min(bounds.Top, otherSite.Top),
                        MathF.Max(bounds.Right, otherSite.Right), MathF.Max(bounds.Bottom, otherSite.Bottom));
                }
            }
            var fit = MathF.Min(PixelWidth / MathF.Max(1f, bounds.Width), PixelHeight / MathF.Max(1f, bounds.Height));
            zoom = Math.Clamp(fit * ZoomZoneFill, 1f, MaximumZoom);
            if (zoom <= 1.01f)
                return false;

            // Keep the magnified window inside the body canvas so empty space is never shown.
            var half = PixelSize / (2f * zoom);
            center = Vector2.Clamp(bounds.Center, half, PixelSize - half);
            return true;
        }

        private Vector2 ViewToContent(Vector2 viewPoint)
        {
            return TryGetView(out var zoom, out var center)
                ? (viewPoint - PixelSize * 0.5f) / zoom + center
                : viewPoint;
        }

        private void DrawContent(DrawingHandleScreen handle)
        {
            if (_state == null || _visuals == null)
                return;

            // NC: Render registered body-zone crops instead of one unconditional whole-body texture. The server
            // marks zones whose real region was detached, so an amputated limb disappears and cannot remain as a
            // misleading interactive blue silhouette.
            foreach (var zone in _zones)
            {
                if (_state.MissingZones.Contains(zone.Zone))
                    continue;
                var destination = ZoneScreenBounds(zone);
                DrawBodyLayerRegion(
                    handle,
                    _visuals.Profile.BodySkinSprite,
                    destination,
                    Color.White,
                    destination);
            }
            // NC: The selected zone (and the one under the cursor) is outlined over exactly the skin it owns.
            if (_hoverZone is { } hovered && hovered != _state.SelectedZone)
                DrawZoneHighlight(handle, hovered, HoverZoneColor.WithAlpha(0.65f));
            DrawZoneHighlight(handle, _state.SelectedZone, SelectedZoneColor);

            // A staged prosthesis exposes a receiving-site target, not a fake restored limb. Ordinary missing
            // zones remain absent and cannot be clicked; the server resolves this marker to the live parent.
            if (TryGetGraftSiteBounds(out _, out var graftBounds))
            {
                var color = Color.FromHex("#FFC95C");
                handle.DrawRect(graftBounds, color, filled: false);
                handle.DrawLine(graftBounds.TopLeft, graftBounds.BottomRight, color);
                handle.DrawLine(graftBounds.TopRight, graftBounds.BottomLeft, color);
            }

            // NC: Open sites replace only their own skin pixels. All other wounds and incisions remain in the
            // same persistent body composition while the operator changes region, tool or working depth.
            // NC: Every open site's wound edge first, then every site's contents. Neighbouring sites that share an edge
            // (chest and abdomen) cover each other's inner edge and read as one torso window.
            var open = _state.Incisions
                .Where(value => !value.Sutured && value.EdgeSeparation >= _visuals.Profile.MinimumOpenRetraction)
                .ToList();
            foreach (var incision in open)
                DrawOpeningRim(handle, incision);
            foreach (var incision in open)
                DrawOpening(handle, incision);
            foreach (var incision in open)
                DrawOpeningHardware(handle, incision, open);

            foreach (var wound in _state.Wounds)
                DrawWound(handle, wound);

            foreach (var incision in _state.Incisions)
            {
                if (!incision.Sutured && incision.EdgeSeparation >= _visuals.Profile.MinimumOpenRetraction)
                    continue;
                DrawClosedSite(handle, incision);
            }

            foreach (var attachment in _state.Attachments)
            {
                // NC: Attachments sit on the open site, so they are placed inside its aperture.
                var point = TryResolveOpenIncision(_state.SelectedZone, _state.Surface, out var attachedSite) &&
                            TryOpeningRects(attachedSite, out _, out var openAperture)
                    ? openAperture.TopLeft + Vector2.Clamp(attachment.Position, Vector2.Zero, Vector2.One) * openAperture.Size
                    : LocalToScreen(_state.SelectedZone, _state.Surface, attachment.Position);
                DrawArtState(handle, ClampState, point, Color.White);
            }

            if (_pendingPosition is { } pending)
                DrawInteractionPrediction(handle, _pendingZone, _pendingSurface, pending);
        }

        /// <summary>NC: The zone's own skin from the zone atlas: a faint fill with a bright edge, tinted.</summary>
        private void DrawZoneHighlight(DrawingHandleScreen handle, ProtoId<NCTargetZonePrototype> zoneId, Color color)
        {
            if (_visuals?.ZoneAtlas is not { } atlas || _state == null || _state.MissingZones.Contains(zoneId) ||
                !TryGetZone(zoneId, out var zone) || zone.OpeningTile < 0)
                return;
            var size = _visuals.Profile.ZoneTileSize;
            var pixels = zone.Bounds.Size * _visuals.Profile.ArtPixelsPerUnit;
            var source = UIBox2.FromDimensions(new Vector2(0f, zone.OpeningTile * size), Vector2.Min(pixels, new Vector2(size)));
            handle.DrawTextureRectRegion(atlas, ZoneScreenBounds(zone), source, color);
        }

        private void DrawClosedSite(DrawingHandleScreen handle, NCFreeformSurgeryIncisionSummary incision)
        {
            if (_visuals == null || !TryClosedSiteRect(incision, out var destination))
                return;
            var cell = incision.Sutured
                ? _visuals.Profile.SutureSprite
                : _visuals.Profile.IncisionSprite;
            DrawCell(handle, _visuals.WoundAtlas, _visuals.Profile.WoundAtlasGrid, cell,
                destination, Color.White);
        }

        /// <summary>
        /// NC: Prediction mirrors the next discrete site state without drawing any client-authored incision
        /// line. The authoritative server reply replaces this stamp or rolls it back.
        /// </summary>
        private void DrawInteractionPrediction(
            DrawingHandleScreen handle,
            ProtoId<NCTargetZonePrototype> zoneId,
            NCWoundSurface surface,
            Vector2 position)
        {
            if (_visuals == null || _pendingAction == null || !TryGetZone(zoneId, out var zone))
                return;

            var displayPosition = _pendingAction is NCFreeformSurgeryAction.Incise or
                NCFreeformSurgeryAction.Autopsy or NCFreeformSurgeryAction.Retract
                ? zone.InteractionAnchor
                : position;
            var screenCenter = LocalToScreen(zoneId, surface, displayPosition);
            var authoredSize = zone.OpeningSize / _canvasSize * PixelSize;
            var tint = _awaitingInteractionResult
                ? Color.FromHex("#D8FFFAB8")
                : Color.White;

            if (_pendingAction == NCFreeformSurgeryAction.Retract &&
                TryResolveIncision(zoneId, surface, position, out var incision))
            {
                DrawOpening(handle, incision);
                return;
            }

            if (_pendingAction is not (NCFreeformSurgeryAction.Incise or
                NCFreeformSurgeryAction.Autopsy or NCFreeformSurgeryAction.Suture))
            {
                return;
            }

            var cell = _pendingAction == NCFreeformSurgeryAction.Suture
                ? _visuals.Profile.SutureSprite
                : _visuals.Profile.IncisionSprite;
            var size = Vector2.Max(authoredSize * 0.58f, new Vector2(CanvasScale * 6f));
            DrawCell(handle, _visuals.WoundAtlas, _visuals.Profile.WoundAtlasGrid, cell,
                UIBox2.FromDimensions(screenCenter - size * 0.5f, size), tint);
        }

        private static readonly Color RimOuter = Color.FromHex("#8C2A2A");
        private static readonly Color RimInner = Color.FromHex("#4E0B10");
        private static readonly Color RimLine = Color.FromHex("#240306");
        private static readonly Color ApertureBacking = Color.FromHex("#140204");
        private const string ClampState = "clamp";
        private const string DripState = "drip";

        /// <summary>NC: The raw wound edge around an opened site: swollen flesh, then the wet inner margin.</summary>
        private void DrawOpeningRim(DrawingHandleScreen handle, NCFreeformSurgeryIncisionSummary incision)
        {
            if (_visuals == null || !TryOpeningRects(incision, out var site, out var aperture))
                return;
            if (DrawOpeningTile(handle, incision, site, OpeningTileRim))
                return;
            var inner = Grow(aperture, _visuals.Profile.OpeningRim * 0.45f * CanvasScale);
            handle.DrawRect(Grow(site, 1f), RimLine);
            handle.DrawRect(site, RimOuter);
            handle.DrawRect(inner, RimInner);
        }

        private void DrawOpening(DrawingHandleScreen handle, NCFreeformSurgeryIncisionSummary incision)
        {
            if (_state == null || _visuals == null ||
                !TryOpeningRects(incision, out _, out var aperture))
            {
                return;
            }

            // NC: A site with its own tiles shows each layer cut to the site's shape; others fall back to rectangles.
            var shaped = IsShaped(incision);
            TryOpeningRects(incision, out var site, out _);
            void Layer(int tile, Vector2 cell)
            {
                if (!shaped || !DrawOpeningTile(handle, incision, site, tile))
                    DrawBodyLayerRegion(handle, cell, aperture, Color.White);
            }
            if (!shaped)
                handle.DrawRect(aperture, ApertureBacking);
            if (incision.Stage == NCInteractiveSurgerySiteStage.Retracted)
            {
                // NC: Retracting skin reveals fat and muscle, registered to the body so it never drifts or stretches.
                Layer(OpeningTileTissue, _visuals.Profile.BodyTissueSprite);
                // Dermal bays and implants are exposed within soft tissue, before any bone is opened.
                DrawAuthoritativeStructures(handle, incision, aperture, drawOrgans: false);
                return;
            }

            if (incision.Stage == NCInteractiveSurgerySiteStage.StructuralExposed)
            {
                Layer(OpeningTileTissue, _visuals.Profile.BodyTissueSprite);
                DrawAuthoritativeStructures(handle, incision, aperture, drawOrgans: false,
                    NCFreeformSurgeryStructureLayer.Behind);
                Layer(OpeningTileSkeleton, _visuals.Profile.BodySkeletonSprite);
                DrawAuthoritativeStructures(handle, incision, aperture, drawOrgans: false);
                DrawAuthoritativeStructures(handle, incision, aperture, drawOrgans: false,
                    NCFreeformSurgeryStructureLayer.Front);
                return;
            }

            Layer(OpeningTileCavity, _visuals.Profile.BodyCavitySprite);
            DrawAuthoritativeStructures(handle, incision, aperture, drawOrgans: true,
                NCFreeformSurgeryStructureLayer.Behind);
            // NC: The opened casing (skull halves, spread ribs) lies behind the organs it protected.
            if (incision.BoneCasingOpen && !(shaped && DrawOpeningTile(handle, incision, site, OpeningTileCasing)))
                DrawOpenedBoneLayerRegion(handle, aperture);
            DrawAuthoritativeStructures(handle, incision, aperture, drawOrgans: true);
            DrawAuthoritativeStructures(handle, incision, aperture, drawOrgans: true,
                NCFreeformSurgeryStructureLayer.Front);
        }

        /// <summary>
        /// NC: Retractor blades on every free edge of the site and blood running from its lower edge. An edge shared
        /// with another open site (the middle of the torso window) gets neither.
        /// </summary>
        private void DrawOpeningHardware(
            DrawingHandleScreen handle,
            NCFreeformSurgeryIncisionSummary incision,
            List<NCFreeformSurgeryIncisionSummary> open)
        {
            if (_visuals == null || !TryOpeningRects(incision, out var site, out var aperture))
                return;

            bool above = false, below = false;
            foreach (var other in open)
            {
                if (other.IncisionId == incision.IncisionId || !TryOpeningRects(other, out _, out var neighbour))
                    continue;
                var overlap = MathF.Min(neighbour.Right, aperture.Right) - MathF.Max(neighbour.Left, aperture.Left);
                if (overlap <= 0f)
                    continue;
                var tolerance = MathF.Max(2f, CanvasScale);
                above |= MathF.Abs(neighbour.Bottom - aperture.Top) <= tolerance;
                below |= MathF.Abs(neighbour.Top - aperture.Bottom) <= tolerance;
            }

            if (IsShaped(incision))
            {
                // A shaped site has no retractors; blood runs from its lower edge unless another open site joins it there.
                if (!below)
                    DrawArtState(handle, DripState, new Vector2(aperture.Center.X, aperture.Bottom + CanvasScale +
                        (80f - 72f) * ArtScale), Color.White, incision.IncisionId.GetHashCode() % 7 * 0.11f);
                return;
            }

            var unit = ArtScale;
            // NC: Hardware only where it fits: a small site (a hand, the eyes, the mouth) would vanish under it.
            var widthUnits = aperture.Width / MathF.Max(0.01f, CanvasScale);
            var heightUnits = aperture.Height / MathF.Max(0.01f, CanvasScale);
            // Blade rows in the 160 px retractor frames: the hooked wound lip sits 80 px from the handle side.
            const float lip = 80f;
            const float half = 80f;
            if (widthUnits >= 12f && heightUnits >= 8f)
            {
                if (!above)
                    DrawArtState(handle, "retractor", new Vector2(aperture.Center.X, aperture.Top - (lip - half) * unit), Color.White);
                if (!below)
                    DrawArtState(handle, "retractor-down", new Vector2(aperture.Center.X, aperture.Bottom + (lip - half) * unit), Color.White);
            }
            if (heightUnits >= 10f && widthUnits >= 10f)
            {
                DrawArtState(handle, "retractor-left", new Vector2(aperture.Left - (lip - half) * unit, aperture.Center.Y), Color.White);
                DrawArtState(handle, "retractor-right", new Vector2(aperture.Right + (lip - half) * unit, aperture.Center.Y), Color.White);
            }

            if (below || widthUnits < 14f)
                return;
            // The drip frames start their stream 72 px down the frame.
            for (var i = 0; i < 2; i++)
            {
                var x = site.Left + site.Width * (i == 0 ? 0.3f : 0.68f);
                var point = new Vector2(x, site.Bottom - 1f + (half - 72f) * unit);
                DrawArtState(handle, DripState, point, Color.White, i * 0.37f + incision.IncisionId.GetHashCode() % 7 * 0.11f);
            }
        }

        /// <summary>Screen pixels per art pixel of the anatomy sprites.</summary>
        private float ArtScale => CanvasScale / MathF.Max(0.01f, _visuals?.Profile.ArtPixelsPerUnit ?? 4f);

        private bool TryGetArtState(string name, out RSI.State state)
        {
            state = default!;
            return _visuals != null && _visuals.Anatomy.TryGetState(new RSI.StateId(name), out state!);
        }

        private int CurrentFrame(RSI.State state, float phase = 0f)
        {
            if (!state.IsAnimated || state.AnimationLength <= 0f)
                return 0;
            var time = (float) ((_timing.RealTime.TotalSeconds + phase) % state.AnimationLength);
            for (var i = 0; i < state.DelayCount; i++)
            {
                time -= state.GetDelay(i);
                if (time < 0f)
                    return i;
            }
            return state.DelayCount - 1;
        }

        /// <summary>Draws a whole anatomy frame at native density, centred on the point.</summary>
        private void DrawArtState(DrawingHandleScreen handle, string name, Vector2 center, Color color, float phase = 0f)
        {
            if (!TryGetArtState(name, out var state))
                return;
            var texture = state.GetFrame(RsiDirection.South, CurrentFrame(state, phase));
            var size = (Vector2) texture.Size * ArtScale;
            handle.DrawTextureRect(texture, UIBox2.FromDimensions(center - size * 0.5f, size), color);
        }

        private readonly record struct ArtPlacement(Texture Texture, UIBox2 Source, UIBox2 Destination, int Frame);

        /// <summary>
        /// NC: Where a structure's sprite lands: centred on its authored position at native density, or, for pairs,
        /// each half against its edge of the structure box.
        /// </summary>
        private bool TryArtPlacements(
            NCFreeformSurgeryStructureSummary structure,
            UIBox2 aperture,
            bool casingOpen,
            string suffix,
            List<ArtPlacement> output,
            out RSI.State state)
        {
            state = default!;
            output.Clear();
            if (_visuals == null || !_visuals.Profile.StructureArt.TryGetValue(structure.Visual, out var art) ||
                !TryGetArtState(art.State + suffix, out state))
            {
                return false;
            }

            var frame = CurrentFrame(state);
            var texture = state.GetFrame(RsiDirection.South, frame);
            var pixels = (Vector2) texture.Size;
            var size = pixels * ArtScale;
            var center = aperture.TopLeft + Vector2.Clamp(structure.Position, Vector2.Zero, Vector2.One) * aperture.Size;
            if (!art.Split)
            {
                output.Add(new ArtPlacement(texture, UIBox2.FromDimensions(Vector2.Zero, pixels),
                    UIBox2.FromDimensions(center - size * 0.5f, size), frame));
                return true;
            }

            var box = UIBox2.FromDimensions(center - EffectiveStructureSize(structure, casingOpen) * aperture.Size * 0.5f,
                EffectiveStructureSize(structure, casingOpen) * aperture.Size);
            var halfSource = new Vector2(pixels.X * 0.5f, pixels.Y);
            var halfSize = new Vector2(size.X * 0.5f, size.Y);
            var top = center.Y - size.Y * 0.5f;
            output.Add(new ArtPlacement(texture, UIBox2.FromDimensions(Vector2.Zero, halfSource),
                UIBox2.FromDimensions(new Vector2(box.Left, top), halfSize), frame));
            output.Add(new ArtPlacement(texture, UIBox2.FromDimensions(new Vector2(pixels.X * 0.5f, 0f), halfSource),
                UIBox2.FromDimensions(new Vector2(box.Right - halfSize.X, top), halfSize), frame));
            return true;
        }

        private readonly List<ArtPlacement> _placements = new();

        /// <summary>NC: Whether the screen point lands on an opaque pixel of the structure's sprite.</summary>
        private bool HitsArt(NCFreeformSurgeryStructureSummary structure, UIBox2 aperture, bool casingOpen, Vector2 point,
            out bool hasArt)
        {
            hasArt = TryArtPlacements(structure, aperture, casingOpen, string.Empty, _placements, out var state);
            if (!hasArt)
                return false;
            foreach (var placement in _placements)
            {
                if (!placement.Destination.Contains(point))
                    continue;
                var local = (point - placement.Destination.TopLeft) / placement.Destination.Size * placement.Source.Size +
                            placement.Source.TopLeft;
                var pixel = new Vector2i((int) MathF.Floor(local.X), (int) MathF.Floor(local.Y));
                if (_visuals != null &&
                    _clickMaps.IsOpaque(_visuals.Anatomy, state.StateId, RsiDirection.South, placement.Frame, pixel))
                    return true;
            }
            return false;
        }

        private void DrawAuthoritativeStructures(
            DrawingHandleScreen handle,
            NCFreeformSurgeryIncisionSummary incision,
            UIBox2 aperture,
            bool drawOrgans,
            NCFreeformSurgeryStructureLayer? overlay = null)
        {
            if (_state == null || _visuals == null || incision.Surface != _state.Surface)
                return;
            // NC: The site being worked on draws its live structures; a neighbouring open site draws what was last
            // seen in it, without hover or damage markers.
            var live = incision.Zone == _state.SelectedZone;
            IEnumerable<NCFreeformSurgeryStructureSummary> source;
            if (live)
                source = _state.Structures;
            else if (_seenStructures.TryGetValue(incision.Zone, out var seen))
                source = seen;
            else
                return;

            foreach (var structure in source
                         .Where(value => value.Exposed && value.Kind != NCFreeformSurgeryStructureKind.Region)
                         .Where(value => value.Layer == (overlay ?? NCFreeformSurgeryStructureLayer.Inside))
                         .Where(value => drawOrgans || value.Layer != NCFreeformSurgeryStructureLayer.Inside ||
                                         value.Kind is
                             NCFreeformSurgeryStructureKind.Bone or
                             NCFreeformSurgeryStructureKind.Tendon or
                             NCFreeformSurgeryStructureKind.Nerve or
                             NCFreeformSurgeryStructureKind.Cyberware)
                         // NC: Authored draw order (kidneys behind the liver, the heart over the lungs), then depth.
                         .OrderBy(value => value.Kind == NCFreeformSurgeryStructureKind.Bone ? 0 : 1)
                         .ThenBy(value => _visuals.Profile.StructureArt.TryGetValue(value.Visual, out var art) ? art.Order : 0)
                         .ThenBy(value => value.MinimumDepth)
                         .ThenBy(value => value.Handle))
            {
                // Registered skeleton crops own intact/protective bone presentation. Dynamic bone sprites are
                // retained only for damage markers and hit-testing.
                if (structure.Kind == NCFreeformSurgeryStructureKind.Bone)
                {
                    if (live)
                        DrawStructureDamage(handle, structure, aperture);
                    continue;
                }
                if (!TryArtPlacements(structure, aperture, SpreadsCasing(incision), string.Empty, _placements, out _))
                    continue;
                var tint = ResolveStructureTint(structure.DamageVisual);
                foreach (var placement in _placements)
                    handle.DrawTextureRectRegion(placement.Texture, placement.Destination, placement.Source, tint);
                if (live)
                    DrawStructureDamage(handle, structure, aperture);
            }

            // NC: The structure a left click would currently target is outlined along its own contour.
            if (!live || _hoverHandle <= 0)
                return;
            foreach (var hovered in _state.Structures)
            {
                if (hovered.Handle != _hoverHandle || !hovered.Exposed ||
                    hovered.Layer != (overlay ?? NCFreeformSurgeryStructureLayer.Inside))
                    continue;
                if (TryArtPlacements(hovered, aperture, SpreadsCasing(incision), "-outline", _placements, out _))
                {
                    foreach (var placement in _placements)
                        handle.DrawTextureRectRegion(placement.Texture, placement.Destination, placement.Source, HoverOutline);
                    continue;
                }
                var size = EffectiveStructureSize(hovered, SpreadsCasing(incision)) * aperture.Size;
                var center = aperture.TopLeft + Vector2.Clamp(hovered.Position, Vector2.Zero, Vector2.One) *
                    aperture.Size;
                var box = UIBox2.FromDimensions(center - size * 0.5f, size);
                handle.DrawRect(box, HoverOutline, false);
            }
        }

        private void DrawStructureDamage(
            DrawingHandleScreen handle,
            NCFreeformSurgeryStructureSummary structure,
            UIBox2 aperture)
        {
            if (_visuals == null || structure.DamageVisual == NCFreeformSurgeryDamageVisualStage.Healthy)
                return;

            var cell = structure.DamageVisual switch
            {
                NCFreeformSurgeryDamageVisualStage.Fixed or NCFreeformSurgeryDamageVisualStage.Repaired =>
                    _visuals.Profile.SutureSprite,
                NCFreeformSurgeryDamageVisualStage.Critical or NCFreeformSurgeryDamageVisualStage.Ruptured or
                    NCFreeformSurgeryDamageVisualStage.Shattered =>
                    _visuals.Profile.WoundSprites.GetValueOrDefault(NCWoundType.Blast),
                _ => _visuals.Profile.WoundSprites.GetValueOrDefault(NCWoundType.Slash),
            };
            var center = aperture.TopLeft + Vector2.Clamp(structure.Position, Vector2.Zero, Vector2.One) *
                aperture.Size;
            var markerSize = Vector2.Max(
                Vector2.Clamp(structure.Size, new Vector2(0.04f), Vector2.One) * aperture.Size * 0.38f,
                new Vector2(CanvasScale * 4f));
            DrawCell(handle, _visuals.WoundAtlas, _visuals.Profile.WoundAtlasGrid, cell,
                UIBox2.FromDimensions(center - markerSize * 0.5f, markerSize), Color.White);
        }

        private static Color ResolveStructureTint(NCFreeformSurgeryDamageVisualStage stage)
        {
            return stage switch
            {
                NCFreeformSurgeryDamageVisualStage.Damaged or NCFreeformSurgeryDamageVisualStage.Bruised =>
                    Color.FromHex("#FFD0C8"),
                NCFreeformSurgeryDamageVisualStage.Critical or NCFreeformSurgeryDamageVisualStage.Ruptured or
                    NCFreeformSurgeryDamageVisualStage.Shattered => Color.FromHex("#D94A4A"),
                NCFreeformSurgeryDamageVisualStage.Fixed or NCFreeformSurgeryDamageVisualStage.Repaired =>
                    Color.FromHex("#B7F4E8"),
                _ => Color.White,
            };
        }

        private void DrawOpenedBoneLayerRegion(DrawingHandleScreen handle, UIBox2 aperture)
        {
            if (_visuals == null)
                return;
            // NC: Each half slides outwards by the gap and is clipped at the aperture edge, so the spread casing
            // stays inside the opening instead of spilling over the wound edge.
            var gap = aperture.Width * OpenedBoneGap;
            var middle = aperture.Left + aperture.Width * 0.5f;
            // Shaded: the spread casing is background to the organs it protected.
            DrawBodyLayerRegion(handle, _visuals.Profile.BodySkeletonSprite,
                new UIBox2(aperture.Left, aperture.Top, middle - gap, aperture.Bottom),
                OpenedCasingTint, new UIBox2(aperture.Left + gap, aperture.Top, middle, aperture.Bottom));
            DrawBodyLayerRegion(handle, _visuals.Profile.BodySkeletonSprite,
                new UIBox2(middle + gap, aperture.Top, aperture.Right, aperture.Bottom),
                OpenedCasingTint, new UIBox2(middle, aperture.Top, aperture.Right - gap, aperture.Bottom));
        }

        private void DrawBodyLayerRegion(
            DrawingHandleScreen handle,
            Vector2 cell,
            UIBox2 destination,
            Color color,
            UIBox2? registeredSource = null)
        {
            if (_visuals == null || PixelWidth <= 0f || PixelHeight <= 0f)
                return;

            var columns = Math.Max(1f, _visuals.Profile.BodyLayerAtlasGrid.X);
            var rows = Math.Max(1f, _visuals.Profile.BodyLayerAtlasGrid.Y);
            var cellSize = new Vector2(
                _visuals.BodyLayerAtlas.Width / columns,
                _visuals.BodyLayerAtlas.Height / rows);
            var projection = registeredSource ?? destination;
            // NC: projection is already measured in this control's screen pixels. Dividing by PixelSize yields
            // the atlas-cell UV directly; dividing by the authored canvas again sampled a tiny transparent corner
            // and left only the generic retractor visible where ribs or long bones should have been drawn.
            var normalizedTopLeft = projection.TopLeft / PixelSize;
            var normalizedSize = projection.Size / PixelSize;
            var source = UIBox2.FromDimensions(
                cell * cellSize + normalizedTopLeft * cellSize,
                normalizedSize * cellSize);
            handle.DrawTextureRectRegion(_visuals.BodyLayerAtlas, destination, source, color);
        }

        private void DrawWound(DrawingHandleScreen handle, NCFreeformSurgeryWoundSummary wound)
        {
            if (_state == null || _visuals == null || _state.MissingZones.Contains(wound.Zone))
                return;
            var cell = wound.ClosureState == NCWoundClosureState.Sutured
                ? _visuals.Profile.SutureSprite
                : _visuals.Profile.WoundSprites.GetValueOrDefault(wound.Type);
            if (wound.ClosureState != NCWoundClosureState.Sutured &&
                !_visuals.Profile.WoundSprites.TryGetValue(wound.Type, out cell))
                cell = _visuals.Profile.WoundSprites.GetValueOrDefault(NCWoundType.Ballistic);
            // NC: The entry trauma is immutable and always remains at the original surface coordinate. Opening a
            // static operative site may reveal the internal channel, but must never relocate or replace this mark.
            var point = LocalToScreen(wound.Zone, wound.Surface, wound.Position);
            var size = CanvasScale * (2.4f + (float) wound.Severity * 0.8f);
            if (wound.Type == NCWoundType.Ballistic && wound.ClosureState != NCWoundClosureState.Sutured)
                DrawBallisticMarker(handle, point, wound.EmbeddedObject);
            else
                DrawCell(handle, _visuals.WoundAtlas, _visuals.Profile.WoundAtlasGrid, cell,
                    UIBox2.FromDimensions(point - new Vector2(size * 0.5f), new Vector2(size)), Color.White);
            if (!wound.ForeignBodyExposed ||
                !TryResolveOpenIncision(wound.Zone, wound.Surface, out var incision) ||
                !TryOpeningRects(incision, out _, out var aperture))
            {
                return;
            }

            // NC: The retained projectile is a second sprite inside the opened cavity, positioned from the same
            // persistent wound coordinates and addressed by WoundId. It no longer inherits the incision centre.
            var internalPoint = aperture.TopLeft + Vector2.Clamp(wound.Position, Vector2.Zero, Vector2.One) *
                aperture.Size;
            var channelSize = MathF.Max(size * 0.72f, CanvasScale * 2.5f);
            DrawCell(handle, _visuals.WoundAtlas, _visuals.Profile.WoundAtlasGrid, cell,
                UIBox2.FromDimensions(internalPoint - new Vector2(channelSize * 0.5f),
                    new Vector2(channelSize)), Color.White);
            var markerSize = MathF.Max(CanvasScale * 4f, 6f);
            handle.DrawTextureRect(_visuals.ForeignBodySprite,
                UIBox2.FromDimensions(internalPoint - new Vector2(markerSize * 0.5f), new Vector2(markerSize)),
                Color.FromHex("#FFF1A8"));
        }

        /// <summary>
        /// NC: A retained round leaves a filled red entry mark; after physical extraction the same immutable
        /// coordinate becomes a dark hollow trace. The actual projectile remains the existing build sprite and is
        /// drawn only inside an exposed wound channel.
        /// </summary>
        private void DrawBallisticMarker(DrawingHandleScreen handle, Vector2 point, bool retained)
        {
            var radius = BallisticMarkerRadius;
            if (retained)
            {
                handle.DrawCircle(point, radius, RetainedBallisticOuter);
                handle.DrawCircle(point, radius * 0.66f, RetainedBallisticInner);
                return;
            }

            handle.DrawCircle(point, radius, ExtractedBallisticOuter);
            handle.DrawCircle(point, radius * 0.58f, ExtractedBallisticInner);
        }

        private NCFreeformSurgeryAction? ResolveSelectedAction()
        {
            if (_state == null)
                return null;
            foreach (var capability in _state.Capabilities)
            {
                if (capability.Selected)
                    return capability.Action;
            }
            return null;
        }

        private bool TryResolveIncision(
            ProtoId<NCTargetZonePrototype> zone,
            NCWoundSurface surface,
            Vector2 point,
            out NCFreeformSurgeryIncisionSummary incision)
        {
            incision = default;
            if (_state == null || _visuals == null)
                return false;

            var best = _visuals.Profile.IncisionSelectionRadius *
                       _visuals.Profile.IncisionSelectionRadius;
            foreach (var candidate in _state.Incisions)
            {
                if (candidate.Zone != zone || candidate.Surface != surface ||
                    !TryGetZone(candidate.Zone, out var projection))
                    continue;
                // NC: An operative site is an interactive sprite, not a drawable line. Selection therefore
                // resolves against the prototype-owned anchor and can never follow stale stored geometry.
                var distance = Vector2.DistanceSquared(point, projection.InteractionAnchor);
                if (distance > best)
                    continue;
                best = distance;
                incision = candidate;
            }
            return incision.IncisionId != Guid.Empty;
        }

        private bool TryResolveOpenIncision(
            ProtoId<NCTargetZonePrototype> zone,
            NCWoundSurface surface,
            out NCFreeformSurgeryIncisionSummary incision)
        {
            incision = default;
            if (_state == null || _visuals == null)
                return false;
            incision = _state.Incisions
                .Where(value => value.Zone == zone && value.Surface == surface && !value.Sutured &&
                                value.EdgeSeparation >= _visuals.Profile.MinimumOpenRetraction)
                .OrderByDescending(value => value.IncisionId == _state.ActiveIncisionId)
                .ThenBy(value => value.IncisionId)
                .FirstOrDefault();
            return incision.IncisionId != Guid.Empty;
        }

        private string? ResolveStructureTooltip(Vector2 screenPoint)
        {
            _hoverHandle = 0;
            if (_state == null ||
                !TryResolveStructureAtScreen(screenPoint, out var zone, out _, out _, out var picked) ||
                zone != _state.SelectedZone)
            {
                return null;
            }

            _hoverHandle = picked.Handle;
            return picked.Handle > 0 ? picked.Name : null;
        }

        /// <summary>
        /// NC: Overlapping exposed structures are layered by the working-depth slider. The deepest structure that
        /// the slider has reached wins, so a rib cage can be selected over the lungs behind it. When the slider is
        /// shallower than every candidate, the outermost one wins instead of the deepest. Equal depths prefer bone,
        /// which keeps a skull or rib cage from losing clicks to thin overlapping strips such as ears.
        /// </summary>
        private NCFreeformSurgeryStructureSummary PickStructureAtDepth(
            IEnumerable<NCFreeformSurgeryStructureSummary> candidates)
        {
            var list = candidates.ToList();
            // NC: While installing an implant the click is aimed at an implant bay. Bays sit over larger organs and
            // overlay sprites, so they take priority whatever the depth slider currently reaches.
            if (ResolveSelectedAction() == NCFreeformSurgeryAction.Cyberware)
            {
                var bays = list.Where(value => value.Kind == NCFreeformSurgeryStructureKind.Cyberware).ToList();
                if (bays.Count > 0)
                    list = bays;
            }
            var reached = list.Where(value => value.MinimumDepth <= _predictedDepth + 0.001f).ToList();
            return (reached.Count > 0
                    ? reached.OrderByDescending(value => value.MinimumDepth)
                    : list.OrderBy(value => value.MinimumDepth))
                // NC: A sprite in front of the skull (the eyes in their orbits) must win the tie with the bone
                // behind it; sprites behind the skull (ears) keep ranking below bone.
                .ThenByDescending(value => value.Layer == NCFreeformSurgeryStructureLayer.Front)
                .ThenByDescending(value => value.Kind == NCFreeformSurgeryStructureKind.Bone)
                .ThenByDescending(value => value.Handle)
                .FirstOrDefault();
        }

        private bool TryResolvePoint(
            Vector2 screenPoint,
            out ProtoId<NCTargetZonePrototype> zone,
            out Vector2 local)
        {
            if (TryResolveOperativePoint(screenPoint, out zone, out local))
                return true;
            return TryResolveSkinPoint(screenPoint, out zone, out local);
        }

        /// <summary>
        /// NC: Resolves both the permanent entry mark and an exposed retained-projectile sprite to the same
        /// authoritative wound. This runs before aperture hit-testing so the surrounding incision cannot steal
        /// a click intended for a small foreign body.
        /// </summary>
        private bool TryResolveWoundAtScreen(
            Vector2 screenPoint,
            out NCFreeformSurgeryWoundSummary wound,
            out Vector2 local)
        {
            wound = default;
            local = default;
            if (_state == null || _visuals == null)
                return false;

            var bestDistance = float.MaxValue;
            var bestWound = default(NCFreeformSurgeryWoundSummary);
            var bestLocal = Vector2.Zero;
            foreach (var candidate in _state.Wounds)
            {
                if (_state.MissingZones.Contains(candidate.Zone))
                    continue;
                var exterior = LocalToScreen(candidate.Zone, candidate.Surface, candidate.Position);
                var exteriorRadius = candidate.Type == NCWoundType.Ballistic
                    ? BallisticMarkerRadius * 1.35f
                    : MathF.Max(CanvasScale * (2.4f + (float) candidate.Severity * 0.8f) * 0.75f, 5f);
                TrySelect(candidate, exterior, exteriorRadius);

                if (!candidate.ForeignBodyExposed ||
                    !TryResolveOpenIncision(candidate.Zone, candidate.Surface, out var incision) ||
                    !TryOpeningRects(incision, out _, out var aperture))
                {
                    continue;
                }

                var internalPoint = aperture.TopLeft +
                    Vector2.Clamp(candidate.Position, Vector2.Zero, Vector2.One) * aperture.Size;
                var markerSize = MathF.Max(CanvasScale * 4f, 6f);
                TrySelect(candidate, internalPoint, MathF.Max(markerSize * 0.8f, 6f));
            }
            wound = bestWound;
            local = bestLocal;
            return wound.WoundId != Guid.Empty;

            void TrySelect(NCFreeformSurgeryWoundSummary candidate, Vector2 center, float radius)
            {
                var distance = Vector2.DistanceSquared(screenPoint, center);
                if (distance > radius * radius || distance >= bestDistance)
                    return;
                bestDistance = distance;
                bestWound = candidate;
                bestLocal = candidate.Position;
            }
        }

        /// <summary>
        /// NC: Exposed structure sprites have priority over their surrounding aperture. The highest authored
        /// depth is the topmost visible sprite, matching draw order and allowing small organs inside larger ones.
        /// </summary>
        private bool TryResolveStructureAtScreen(
            Vector2 screenPoint,
            out ProtoId<NCTargetZonePrototype> zone,
            out NCWoundSurface surface,
            out Vector2 local,
            out NCFreeformSurgeryStructureSummary structure)
        {
            zone = default;
            surface = default;
            structure = default;
            if (!TryGetStructureCandidates(screenPoint, out var incision, out local, out var candidates))
                return false;

            structure = PickStructureAtDepth(candidates);
            if (structure.Handle <= 0)
                return false;

            zone = incision.Zone;
            surface = incision.Surface;
            return true;
        }

        /// <summary>
        /// NC: Every exposed structure under the cursor. Overlay sprites (eyes in the orbits, ears beside the
        /// skull) extend past the aperture, so the reach is wider than the aperture itself.
        /// </summary>
        private bool TryGetStructureCandidates(
            Vector2 screenPoint,
            out NCFreeformSurgeryIncisionSummary incision,
            out Vector2 local,
            out List<NCFreeformSurgeryStructureSummary> candidates)
        {
            local = default;
            candidates = new List<NCFreeformSurgeryStructureSummary>();
            incision = default;
            if (_state == null || _visuals == null ||
                !TryResolveOpenIncision(_state.SelectedZone, _state.Surface, out incision) ||
                !TryOpeningRects(incision, out _, out var aperture))
            {
                return false;
            }

            var reach = new UIBox2(
                aperture.Left - aperture.Width,
                aperture.Top,
                aperture.Right + aperture.Width,
                aperture.Bottom);
            if (!reach.Contains(screenPoint))
                return false;

            var raw = (screenPoint - aperture.TopLeft) / aperture.Size;
            local = Vector2.Clamp(raw, Vector2.Zero, Vector2.One);
            var casingOpen = SpreadsCasing(incision);
            candidates = _state.Structures
                .Where(value => value.Exposed && value.Kind != NCFreeformSurgeryStructureKind.Region &&
                                HitsStructure(value, aperture, casingOpen, screenPoint, raw))
                .ToList();
            return candidates.Count > 0;
        }

        /// <summary>
        /// NC: Sprites are hit on their opaque pixels, so a click between two organs reaches neither; structures
        /// without art (bones drawn by the skeleton crop) keep their authored box.
        /// </summary>
        private bool HitsStructure(
            NCFreeformSurgeryStructureSummary structure,
            UIBox2 aperture,
            bool casingOpen,
            Vector2 screenPoint,
            Vector2 normalized)
        {
            var hit = HitsArt(structure, aperture, casingOpen, screenPoint, out var hasArt);
            return hasArt ? hit : Contains(structure.Position, EffectiveStructureSize(structure, casingOpen), normalized);
        }

        private bool TryResolveIncisionAtScreen(
            Vector2 screenPoint,
            out ProtoId<NCTargetZonePrototype> zone,
            out Vector2 local,
            out NCFreeformSurgeryIncisionSummary incision)
        {
            zone = default;
            local = default;
            incision = default;
            if (_state == null || _visuals == null)
                return false;

            foreach (var candidate in _state.Incisions
                         .Where(value => !value.Sutured &&
                                         value.EdgeSeparation >= _visuals.Profile.MinimumOpenRetraction)
                         .OrderByDescending(value => value.IncisionId == _state.ActiveIncisionId))
            {
                if (!TryOpeningRects(candidate, out _, out var aperture) || !aperture.Contains(screenPoint))
                    continue;
                zone = candidate.Zone;
                local = Vector2.Clamp((screenPoint - aperture.TopLeft) / aperture.Size,
                    Vector2.Zero, Vector2.One);
                incision = candidate;
                return true;
            }

            foreach (var candidate in _state.Incisions
                         .Where(value => value.Sutured ||
                                         value.EdgeSeparation < _visuals.Profile.MinimumOpenRetraction)
                         .OrderByDescending(value => value.IncisionId == _state.ActiveIncisionId))
            {
                if (!TryClosedSiteRect(candidate, out var bounds) || !bounds.Contains(screenPoint) ||
                    !TryGetZone(candidate.Zone, out var projection))
                {
                    continue;
                }
                zone = candidate.Zone;
                local = Vector2.Clamp(projection.InteractionAnchor, Vector2.Zero, Vector2.One);
                incision = candidate;
                return true;
            }
            return false;
        }

        /// <summary>
        /// NC: Resolves only the visible retracted-soft-tissue aperture. Incision and autopsy modes use this
        /// before wound hit-testing so the next DoAfter reaches the protective bone instead of reporting no target.
        /// </summary>
        private bool TryResolveRetractedIncisionAtScreen(
            Vector2 screenPoint,
            out ProtoId<NCTargetZonePrototype> zone,
            out Vector2 local,
            out NCFreeformSurgeryIncisionSummary incision)
        {
            zone = default;
            local = default;
            incision = default;
            if (_state == null || _visuals == null)
                return false;

            foreach (var candidate in _state.Incisions
                         .Where(value => value.Stage == NCInteractiveSurgerySiteStage.Retracted)
                         .OrderByDescending(value => value.IncisionId == _state.ActiveIncisionId))
            {
                if (!TryOpeningRects(candidate, out _, out var aperture) || !aperture.Contains(screenPoint))
                    continue;
                zone = candidate.Zone;
                local = Vector2.Clamp(
                    (screenPoint - aperture.TopLeft) / aperture.Size,
                    Vector2.Zero,
                    Vector2.One);
                incision = candidate;
                return true;
            }

            return false;
        }

        private bool TryResolveOperativePoint(
            Vector2 screenPoint,
            out ProtoId<NCTargetZonePrototype> zone,
            out Vector2 local)
        {
            zone = default;
            local = default;
            if (_state == null || _visuals == null)
                return false;

            foreach (var incision in _state.Incisions
                         .Where(value => !value.Sutured &&
                                         value.EdgeSeparation >= _visuals.Profile.MinimumOpenRetraction)
                         .OrderByDescending(value => value.IncisionId == _state.ActiveIncisionId))
            {
                if (!TryOpeningRects(incision, out _, out var aperture) || !aperture.Contains(screenPoint))
                    continue;
                zone = incision.Zone;
                local = Vector2.Clamp((screenPoint - aperture.TopLeft) / aperture.Size,
                    Vector2.Zero, Vector2.One);
                return true;
            }
            return false;
        }

        private bool TryResolveSkinPoint(
            Vector2 screenPoint,
            out ProtoId<NCTargetZonePrototype> zone,
            out Vector2 local)
        {
            zone = default;
            local = default;
            if (_state == null || _visuals == null || PixelWidth <= 0f || PixelHeight <= 0f)
                return false;

            if (TryGetGraftSiteBounds(out var receivingZone, out var receivingBounds) &&
                receivingBounds.Contains(screenPoint))
            {
                zone = receivingZone.Zone;
                local = receivingZone.InteractionAnchor;
                return true;
            }

            var canvasPoint = screenPoint / PixelSize * _canvasSize;
            if (canvasPoint.X < 0f || canvasPoint.Y < 0f ||
                canvasPoint.X >= _canvasSize.X || canvasPoint.Y >= _canvasSize.Y)
            {
                return false;
            }

            var texturePoint = new Vector2i(
                (int) MathF.Floor(canvasPoint.X / _canvasSize.X * _visuals.BodySilhouette.Width),
                (int) MathF.Floor(canvasPoint.Y / _canvasSize.Y * _visuals.BodySilhouette.Height));
            if (texturePoint.X < 0 || texturePoint.Y < 0 ||
                texturePoint.X >= _visuals.BodySilhouette.Width ||
                texturePoint.Y >= _visuals.BodySilhouette.Height ||
                !_clickMaps.IsOpaque(_visuals.BodySilhouette, texturePoint))
            {
                return false;
            }

            foreach (var candidate in _zones)
            {
                if (_state.MissingZones.Contains(candidate.Zone) || !candidate.Bounds.Contains(canvasPoint))
                    continue;
                zone = candidate.Zone;
                local = Vector2.Clamp((canvasPoint - candidate.Bounds.TopLeft) / candidate.Bounds.Size,
                    Vector2.Zero, Vector2.One);
                return true;
            }
            return false;
        }

        private bool TryGetGraftSiteBounds(out ZoneProjection zone, out UIBox2 bounds)
        {
            zone = default;
            bounds = default;
            if (_state?.StagedGraftZone is not { } stagedZone ||
                !_state.MissingZones.Contains(stagedZone) || !TryGetZone(stagedZone, out zone))
                return false;

            var center = LocalToScreen(stagedZone, _state.Surface, zone.InteractionAnchor);
            var size = new Vector2(MathF.Max(CanvasScale * 8f, 12f));
            bounds = UIBox2.FromDimensions(center - size * 0.5f, size);
            return true;
        }

        /// <summary>
        /// Maps a canonical anatomical zone to the fixed front-facing diagram. The patient's surface is
        /// independent of the diagram layout and must never swap left and right anatomical zones.
        /// </summary>
        private UIBox2 ZoneScreenBounds(ZoneProjection zone)
        {
            // The body silhouette always faces the player, regardless of the accessible patient surface.
            return UIBox2.FromDimensions(zone.Bounds.TopLeft / _canvasSize * PixelSize,
                zone.Bounds.Size / _canvasSize * PixelSize);
        }

        private bool TryOpeningRects(
            NCFreeformSurgeryIncisionSummary incision,
            out UIBox2 site,
            out UIBox2 aperture)
        {
            site = default;
            aperture = default;
            if (!TryGetZone(incision.Zone, out var zone))
                return false;

            // NC: The aperture is exactly the authored opening, so organ sprites drawn at native density line up
            // with the registered body layers; the wound edge is drawn around it.
            var screenCenter = LocalToScreen(incision.Zone, incision.Surface, zone.InteractionAnchor);
            var size = zone.OpeningSize / _canvasSize * PixelSize;
            size = Vector2.Min(Vector2.Max(size, new Vector2(CanvasScale * 8f)), PixelSize);
            var topLeft = Vector2.Clamp(screenCenter - size * 0.5f, Vector2.Zero, PixelSize - size);
            aperture = UIBox2.FromDimensions(topLeft, size);
            site = Grow(aperture, (_visuals?.Profile.OpeningRim ?? 2.5f) * CanvasScale);
            return aperture.Width > 0f && aperture.Height > 0f;
        }

        private const int OpeningTileRim = 0;
        private const int OpeningTileTissue = 1;
        private const int OpeningTileSkeleton = 2;
        private const int OpeningTileCavity = 3;
        private const int OpeningTileCasing = 4;

        /// <summary>
        /// NC: Whether the open casing's halves are pushed apart, moving paired sprites (eyes, ears) with them. A
        /// shaped site's casing tile (a craniotomy) leaves the face where it is.
        /// </summary>
        private bool SpreadsCasing(NCFreeformSurgeryIncisionSummary incision)
        {
            return incision.BoneCasingOpen && !IsShaped(incision);
        }

        private bool IsShaped(NCFreeformSurgeryIncisionSummary incision)
        {
            return _visuals?.OpeningAtlas != null && TryGetZone(incision.Zone, out var zone) && zone.OpeningTile >= 0;
        }

        /// <summary>NC: Draws one of the site's own tiles over its site rectangle. False when it has none.</summary>
        private bool DrawOpeningTile(DrawingHandleScreen handle, NCFreeformSurgeryIncisionSummary incision, UIBox2 site,
            int column)
        {
            if (_visuals?.OpeningAtlas is not { } atlas || !TryGetZone(incision.Zone, out var zone) || zone.OpeningTile < 0)
                return false;
            var size = _visuals.Profile.OpeningTileSize;
            var pixels = site.Size / MathF.Max(0.0001f, ArtScale);
            var source = UIBox2.FromDimensions(new Vector2(column * size, zone.OpeningTile * size),
                Vector2.Min(pixels, new Vector2(size)));
            handle.DrawTextureRectRegion(atlas, site, source, Color.White);
            return true;
        }

        private bool TryGetZone(ProtoId<NCTargetZonePrototype> zone, out ZoneProjection projection)
        {
            foreach (var candidate in _zones)
            {
                if (candidate.Zone != zone)
                    continue;
                projection = candidate;
                return true;
            }

            projection = default;
            return false;
        }

        private bool TryClosedSiteRect(
            NCFreeformSurgeryIncisionSummary incision,
            out UIBox2 destination)
        {
            destination = default;
            if (!TryGetZone(incision.Zone, out var zone))
                return false;
            var screenCenter = LocalToScreen(incision.Zone, incision.Surface, zone.InteractionAnchor);
            var authoredSize = zone.OpeningSize / _canvasSize * PixelSize;
            var scale = incision.Sutured ? 0.52f : 0.58f;
            var size = Vector2.Max(authoredSize * scale, new Vector2(CanvasScale * 6f));
            destination = UIBox2.FromDimensions(screenCenter - size * 0.5f, size);
            return true;
        }

        private Vector2 LocalToScreen(
            ProtoId<NCTargetZonePrototype> zone,
            NCWoundSurface surface,
            Vector2 point)
        {
            if (!TryGetZone(zone, out var projection))
                return PixelSize * 0.5f;
            var canvasPoint = projection.Bounds.TopLeft + Vector2.Clamp(point, Vector2.Zero, Vector2.One) *
                projection.Bounds.Size;
            return canvasPoint / _canvasSize * PixelSize;
        }

        private float CanvasScale => MathF.Min(
            PixelWidth / MathF.Max(1f, _canvasSize.X),
            PixelHeight / MathF.Max(1f, _canvasSize.Y));

        private float BallisticMarkerRadius => MathF.Max(
            (_visuals?.Profile.BallisticMarkerRadius ?? 1.8f) * CanvasScale,
            3f);

        /// <summary>
        /// NC: Overlay sprites are authored for the opened skull, where each half is pushed outwards by
        /// <see cref="OpenedBoneGap"/>. While the casing is closed the halves are together, so the same sprite is
        /// narrowed by the two gaps to keep sitting in the orbits and beside the skull.
        /// </summary>
        private static Vector2 EffectiveStructureSize(NCFreeformSurgeryStructureSummary structure, bool casingOpen)
        {
            var size = structure.Size;
            if (structure.Layer != NCFreeformSurgeryStructureLayer.Inside)
            {
                if (!casingOpen)
                    size.X = MathF.Max(0.1f, size.X - OpenedBoneGap * 2f);
                return Vector2.Clamp(size, new Vector2(0.04f), new Vector2(2.4f, 1f));
            }
            return Vector2.Clamp(size, new Vector2(0.04f), Vector2.One);
        }

        private static UIBox2 Grow(UIBox2 box, float amount)
        {
            return new UIBox2(box.Left - amount, box.Top - amount, box.Right + amount, box.Bottom + amount);
        }

        private static bool Contains(Vector2 center, Vector2 size, Vector2 point)
        {
            var half = size * 0.5f;
            return point.X >= center.X - half.X && point.X <= center.X + half.X &&
                   point.Y >= center.Y - half.Y && point.Y <= center.Y + half.Y;
        }

    }

    private static void DrawCell(
        DrawingHandleScreen handle,
        Texture texture,
        Vector2 grid,
        Vector2 cell,
        UIBox2 destination,
        Color color)
    {
        var columns = Math.Max(1f, grid.X);
        var rows = Math.Max(1f, grid.Y);
        var size = new Vector2(texture.Width / columns, texture.Height / rows);
        var source = UIBox2.FromDimensions(new Vector2(cell.X * size.X, cell.Y * size.Y), size);
        handle.DrawTextureRectRegion(texture, destination, source, color);
    }

}
