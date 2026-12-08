#if SELECTIONBOX_SHAPES
using Shapes;
using UnityEngine;

namespace MUD.Modules.SelectionBox.Render.ShapesBackend
{
    /// <summary>
    /// Thin Shapes adapter. `Draw.Command(cam)`, `ZTest=Always`, transparent. Solid fill + border; dashed stroke; corner radius.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("MUD/SelectionBox/Shapes Selection Box Renderer")]
    public sealed class ShapesSelectionBoxRenderer : MonoBehaviour, ISelectionBoxRenderer, IWorldRectCapable, IScreenOverlayCapable, ISpriteLayeredCapable, IStyleCapable, IDashAnimatedCapable
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float worldY = 0f;
        [SerializeField] private float screenDistance = 10f;

        private const SelectionBoxFeature Features =
            SelectionBoxFeature.Screen | SelectionBoxFeature.WorldXZ |
            SelectionBoxFeature.Fill | SelectionBoxFeature.Stroke | SelectionBoxFeature.CornerRadius |
            SelectionBoxFeature.DashedStroke | SelectionBoxFeature.AnimatedDash |
            SelectionBoxFeature.ScreenPixelStroke | SelectionBoxFeature.WorldUnitStroke | SelectionBoxFeature.Layering;

        private SelectionBoxSnapshot _snapshot;
        private bool _visible;
        private float _dashOffset;
        private Camera _cachedMainCamera;

        public bool IsSupported => true;
        public bool IsVisible => _visible;
        public bool Supports(SelectionBoxFeature feature) => (Features & feature) == feature;

        private Camera Cam => targetCamera != null ? targetCamera : (_cachedMainCamera != null ? _cachedMainCamera : (_cachedMainCamera = Camera.main));

        private void Update()
        {
            if (!_visible) return;
            var s = _snapshot.Style;
            if (s.LineMode == SelectionBoxLineMode.Solid || !s.DashAnimated) return;
            float dt = s.DashTimeSource == DashTimeSource.UnscaledDeltaTime ? Time.unscaledDeltaTime
                     : s.DashTimeSource == DashTimeSource.Manual ? 0f : Time.deltaTime;
            _dashOffset += dt * s.DashSpeed * (s.DashDirection == 0f ? 1f : Mathf.Sign(s.DashDirection));
        }

        public void ConfigureWorld(Camera worldCamera, float worldY = 0f) { targetCamera = worldCamera; _cachedMainCamera = null; this.worldY = worldY; }
        public void ConfigureScreenOverlay(Canvas canvas)
        {
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera != null)
            { targetCamera = canvas.worldCamera; _cachedMainCamera = null; }
        }

        public void SetLayering(SelectionBoxLayering layering) => _snapshot.Layering = layering;
        public void SetStyle(SelectionBoxStyle style) { _snapshot.Style = style; _dashOffset = style.DashOffset; }
        public void SetDashAnimation(bool enabled, float speed, float direction, DashTimeSource timeSource)
        {
            var s = _snapshot.Style;
            s.DashAnimated = enabled; s.DashSpeed = speed;
            s.DashDirection = direction == 0f ? 1f : direction; s.DashTimeSource = timeSource;
            _snapshot.Style = s;
        }
        public void SetVisible(bool visible) => _visible = visible;
        public void Apply(in SelectionBoxSnapshot snapshot) { _snapshot = snapshot; _visible = snapshot.IsVisible; _dashOffset = snapshot.Style.DashOffset; }
        public void Dispose() { if (this != null) Destroy(gameObject); }

        private void OnRenderObject()
        {
            if (!_visible || !_snapshot.IsVisible) return;
            var cam = Cam;
            if (cam == null) return;
            if (Camera.current != cam && Camera.current != null && cam.cameraType == CameraType.Game && Camera.current.cameraType != CameraType.Game) return;

            var style = _snapshot.Style;
            float opacity = SelectionBoxRenderMath.ResolveOpacity(style);
            Color fill = SelectionBoxRenderMath.WithOpacity(style.FillColor, opacity);
            Color stroke = SelectionBoxRenderMath.WithOpacity(style.StrokeColor, opacity);
            bool xz = _snapshot.Rect.Space == SelectionBoxSpace.WorldXZ;

            Rect rect = GetWorldRect(cam);
            Vector3 center = new Vector3(rect.center.x, xz ? worldY + _snapshot.Layering.Outline.ZOffset : 0f, rect.center.y);
            Vector2 size = new Vector2(rect.width, rect.height);

            // stroke width
            float thickness = Mathf.Max(0.0001f, style.StrokeWidth);
            float ppu = xz ? SelectionBoxRenderMath.PixelsPerUnitOnXZ(cam, center) : SelectionBoxRenderMath.PixelsPerUnitFacingCamera(cam, center, screenDistance);
            if (style.StrokeSpace == StrokeSpace.ScreenPixels && ppu > SelectionBoxRenderMath.MinSize) thickness /= ppu;

            float corner = style.CornerRadius;
            if (style.StrokeSpace == StrokeSpace.ScreenPixels && ppu > SelectionBoxRenderMath.MinSize) corner /= ppu;
            corner = Mathf.Clamp(corner, 0f, 0.5f * Mathf.Min(size.x, size.y));

            using (Draw.Command(cam))
            {
                Draw.ZTest = UnityEngine.Rendering.CompareFunction.Always;
                Draw.BlendMode = ShapesBlendMode.Transparent;
                // for worldXZ render flat on the XZ plane; for screen render facing camera at the rect location
                if (xz)
                {
                    Draw.Matrix = Matrix4x4.TRS(center, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                    center = Vector3.zero; // local
                }
                else
                {
                    Draw.Matrix = Matrix4x4.identity;
                    center = new Vector3(rect.center.x, rect.center.y, worldY);
                }

                if (style.FillEnabled && fill.a > 0.001f)
                {
                    Draw.Color = fill;
                    Draw.Rectangle(center, size, RectPivot.Center, cornerRadius: corner);
                }

                if (style.StrokeEnabled && stroke.a > 0.001f)
                {
                    Draw.Color = stroke;
                    if (style.LineMode == SelectionBoxLineMode.Solid)
                    {
                        Draw.UseDashes = false;
                        Draw.RectangleBorder(center, size, thickness, cornerRadius: corner);
                    }
                    else
                    {
                        float dash = Mathf.Max(0.0001f, style.DashLength);
                        float gap = Mathf.Max(0.0001f, style.GapLength);
                        if (style.StrokeSpace == StrokeSpace.ScreenPixels && ppu > SelectionBoxRenderMath.MinSize) { dash /= ppu; gap /= ppu; }
                        if (style.LineMode == SelectionBoxLineMode.Dotted) { dash = thickness; gap = thickness * 1.5f; }
                        float scale = Mathf.Max(0.0001f, style.DashScale);
                        dash *= scale; gap *= scale;
                        float period = dash + gap;
                        float offset = ((_dashOffset + style.DashOffset) % period) / period; // Shapes offset is 0..1 per period
                        Draw.UseDashes = true;
                        Draw.DashStyle = DashStyle.MeterDashes(DashType.Basic, dash, gap, DashSnapping.Off, offset);
                        Draw.LineGeometry = LineGeometry.Flat2D;
                        Draw.RectangleBorder(center, size, thickness, cornerRadius: corner);
                        Draw.UseDashes = false;
                    }
                }
            }
        }

        private Rect GetWorldRect(Camera cam)
        {
            var sr = _snapshot.Rect.Rect;
            if (_snapshot.Rect.Space == SelectionBoxSpace.WorldXZ)
                return new Rect(sr.xMin, sr.yMin, sr.width, sr.height); // rect.y == worldZ; center.y handled separately
            var bl = cam.ScreenToWorldPoint(new Vector3(sr.xMin, sr.yMin, screenDistance));
            var tr = cam.ScreenToWorldPoint(new Vector3(sr.xMax, sr.yMax, screenDistance));
            return Rect.MinMaxRect(Mathf.Min(bl.x, tr.x), Mathf.Min(bl.y, tr.y), Mathf.Max(bl.x, tr.x), Mathf.Max(bl.y, tr.y));
        }
    }
}


#endif
