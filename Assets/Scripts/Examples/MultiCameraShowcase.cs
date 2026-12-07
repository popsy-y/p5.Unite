using Unite.Canvas;
using Unite.Drawing;
using UnityEngine;

namespace Unite.Examples
{
    /// <summary>
    /// Draws every primitive currently supported by p5.Unite in 3D space with continuous motion
    /// so multi-camera rendering can be inspected from multiple angles at once.
    /// </summary>
    [RequireComponent(typeof(UCanvas))]
    public sealed class MultiCameraShowcase : MonoBehaviour
    {
        public enum SpatialMode
        {
            World,
            CanvasLocal
        }

        [Header("Canvas Settings")]
        [SerializeField] private SpatialMode _spatialMode = SpatialMode.World;
        [SerializeField] private bool _enableDepth = true;

        [Tooltip("Leave empty to draw to every matching camera. Assign one camera to test SetCamera(cam).")]
        [SerializeField] private Camera _targetCamera;

        [Header("Motion")]
        [SerializeField] private float _animationSpeed = 1f;
        [SerializeField] private bool _animateCanvasInLocalMode = true;

        private UCanvas _canvas;
        private SpatialMode _appliedSpatialMode;
        private bool _appliedEnableDepth;
        private Camera _appliedTargetCamera;

        // Cohesive palette against deep midnight backgrounds.
        private static readonly Color Coral = new(1.00f, 0.42f, 0.42f, 1f);
        private static readonly Color Turquoise = new(0.18f, 0.85f, 0.80f, 1f);
        private static readonly Color Sunflower = new(1.00f, 0.82f, 0.25f, 1f);
        private static readonly Color Lavender = new(0.68f, 0.52f, 1.00f, 1f);
        private static readonly Color Mint = new(0.36f, 0.94f, 0.62f, 1f);
        private static readonly Color Sky = new(0.32f, 0.72f, 1.00f, 1f);
        private static readonly Color Peach = new(1.00f, 0.62f, 0.34f, 1f);
        private static readonly Color Rose = new(0.98f, 0.42f, 0.76f, 1f);
        private static readonly Color SoftWhite = new(0.95f, 0.97f, 1.00f, 0.95f);
        private static readonly Color[] BezierColors = { Coral, Sunflower, Mint };
        private static readonly Color[] SquareShades = { Mint, Turquoise, Sky };

        public SpatialMode Mode
        {
            get => _spatialMode;
            set => _spatialMode = value;
        }

        public Camera TargetCamera
        {
            get => _targetCamera;
            set => _targetCamera = value;
        }

        private void Start()
        {
            _canvas = GetComponent<UCanvas>();
            RebuildCanvas();
        }

        private void Update()
        {
            if (_canvas == null)
                return;

            SyncCanvasSettings();

            float t = Time.time * _animationSpeed;
            UpdateCanvasTransform(t);

            _canvas.ResetMatrix();
            _canvas.RectMode = ShapeMode.Center;
            _canvas.EllipseMode = ShapeMode.Center;
            _canvas.LinePerspective(true);
            _canvas.StrokeCap(StrokeCap.Round);
            _canvas.CurveDetail(28);

            DrawFloorLines2D(t);
            DrawPointSpiral(t);
            DrawCenterLine3DCage(t);
            DrawBezierRibbons(t);
            DrawSplineOrbit(t);
            DrawPrimitiveRing(t);
        }

        private void RebuildCanvas()
        {
            var drawingMode = _spatialMode == SpatialMode.CanvasLocal
                ? DrawingMode.CanvasLocal
                : DrawingMode.World;

            _canvas.CreateCanvas(
                drawingMode,
                DrawingExecutionMode.Indirect,
                _enableDepth,
                _targetCamera
            );

            _appliedSpatialMode = _spatialMode;
            _appliedEnableDepth = _enableDepth;
            _appliedTargetCamera = _targetCamera;
        }

        private void SyncCanvasSettings()
        {
            if (_spatialMode != _appliedSpatialMode)
            {
                RebuildCanvas();
                return;
            }

            if (_enableDepth != _appliedEnableDepth)
            {
                _canvas.EnableDepth = _enableDepth;
                _appliedEnableDepth = _enableDepth;
            }

            if (!ReferenceEquals(_targetCamera, _appliedTargetCamera))
            {
                _canvas.SetCamera(_targetCamera);
                _appliedTargetCamera = _targetCamera;
            }
        }

        private void UpdateCanvasTransform(float t)
        {
            if (_spatialMode == SpatialMode.CanvasLocal && _animateCanvasInLocalMode)
            {
                transform.localPosition = new Vector3(0f, Mathf.Sin(t * 0.9f) * 0.25f, 0f);
                transform.localRotation = Quaternion.Euler(
                    Mathf.Sin(t * 0.55f) * 14f,
                    t * 18f,
                    Mathf.Cos(t * 0.45f) * 10f
                );
            }
            else
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
        }

        // Primitive: Line (2D)
        private void DrawFloorLines2D(float t)
        {
            _canvas.Push();
            _canvas.Translate(0f, -1.65f, 0f);
            _canvas.RotateX(Mathf.PI * 0.5f);
            _canvas.NoFill();

            const int spokes = 12;
            float inner = 1.0f + 0.15f * Mathf.Sin(t * 1.6f);
            float outer = 4.6f;

            _canvas.StrokeWeight(0.03f);
            for (int i = 0; i < spokes; i++)
            {
                float angle = (i / (float)spokes) * Mathf.PI * 2f + t * 0.12f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                float wave = 0.45f * Mathf.Sin(t * 2.2f + i * 0.7f);

                _canvas.Stroke(new Color(0.35f, 0.52f, 0.78f, 0.45f));
                _canvas.Line(
                    cos * inner,
                    sin * inner,
                    cos * (outer + wave),
                    sin * (outer + wave)
                );
            }

            // Crosshair axes on the floor plane.
            _canvas.StrokeWeight(0.045f);
            _canvas.Stroke(new Color(Coral.r, Coral.g, Coral.b, 0.55f));
            _canvas.Line(-4.8f, 0f, 4.8f, 0f);
            _canvas.Stroke(new Color(Turquoise.r, Turquoise.g, Turquoise.b, 0.55f));
            _canvas.Line(0f, -4.8f, 0f, 4.8f);

            _canvas.Pop();
        }

        // Primitive: Point
        private void DrawPointSpiral(float t)
        {
            _canvas.Push();
            _canvas.NoFill();

            const int count = 36;
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float angle = u * Mathf.PI * 6f + t * 1.1f;
                float radius = 1.75f + 0.35f * Mathf.Sin(t * 1.8f + u * Mathf.PI * 4f);
                float y = Mathf.Lerp(-1.3f, 1.8f, u) + 0.15f * Mathf.Sin(t * 2.4f + i * 0.5f);

                _canvas.Push();
                _canvas.RotateY(angle);
                _canvas.Stroke(Color.HSVToRGB((u + t * 0.08f) % 1f, 0.62f, 1f));
                _canvas.StrokeWeight(0.11f + 0.06f * Mathf.Sin(t * 3.2f + i * 0.6f));
                _canvas.Point(radius, y, 0f);
                _canvas.Pop();
            }

            _canvas.Pop();
        }

        // Primitive: Line (3D / Line3D)
        private void DrawCenterLine3DCage(float t)
        {
            _canvas.Push();
            _canvas.Translate(0f, 0.25f + Mathf.Sin(t * 1.4f) * 0.18f, 0f);
            _canvas.RotateY(t * 0.65f);
            _canvas.RotateX(Mathf.Sin(t * 0.5f) * 0.35f);
            _canvas.NoFill();

            const float h = 1.15f;
            float r = 0.95f + 0.15f * Mathf.Sin(t * 2.0f);
            Vector3 top = new(0f, h, 0f);
            Vector3 bottom = new(0f, -h, 0f);

            const int sides = 6;
            float twist = Mathf.Sin(t * 1.1f) * 0.45f;
            _canvas.StrokeWeight(0.055f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;

                Vector3 p0 = new(Mathf.Cos(a0) * r, 0.12f * Mathf.Sin(t * 2.5f + i), Mathf.Sin(a0) * r);
                Vector3 p1 = new(Mathf.Cos(a1) * r, 0.12f * Mathf.Sin(t * 2.5f + i + 1), Mathf.Sin(a1) * r);
                Vector3 q0 = new(Mathf.Cos(a0 + twist) * r * 0.65f, -0.55f, Mathf.Sin(a0 + twist) * r * 0.65f);

                _canvas.Stroke(Color.Lerp(Turquoise, Sky, i / (float)sides));
                _canvas.Line(top, p0);
                _canvas.Line(p0, p1);

                _canvas.Stroke(Color.Lerp(Lavender, Rose, i / (float)sides));
                _canvas.Line(p0, q0);
                _canvas.Line(q0, bottom);
            }

            _canvas.Pop();
        }

        // Primitive: Bezier (3D)
        private void DrawBezierRibbons(float t)
        {
            _canvas.Push();
            _canvas.NoFill();
            _canvas.StrokeWeight(0.065f);

            for (int i = 0; i < BezierColors.Length; i++)
            {
                float phase = t * 1.25f + i * (Mathf.PI * 2f / 3f);
                Vector3 p0 = new(Mathf.Cos(phase) * 2.2f, -0.9f, Mathf.Sin(phase) * 2.2f);
                Vector3 c1 = new(
                    Mathf.Cos(phase + 0.9f) * 2.6f,
                    1.5f + 0.55f * Mathf.Sin(t * 2.1f + i),
                    Mathf.Sin(phase + 0.9f) * 2.6f
                );
                Vector3 c2 = new(
                    Mathf.Cos(phase + 2.1f) * 1.4f,
                    -0.4f + 0.65f * Mathf.Cos(t * 1.7f + i * 1.3f),
                    Mathf.Sin(phase + 2.1f) * 1.4f
                );
                Vector3 p3 = new(Mathf.Cos(phase + Mathf.PI) * 2.2f, 1.3f, Mathf.Sin(phase + Mathf.PI) * 2.2f);

                _canvas.Stroke(BezierColors[i]);
                _canvas.Bezier(p0, c1, c2, p3);
            }

            _canvas.Pop();
        }

        // Primitive: Spline (3D)
        private void DrawSplineOrbit(float t)
        {
            _canvas.Push();
            _canvas.NoFill();
            _canvas.StrokeWeight(0.06f);
            _canvas.Stroke(Peach);

            const int segments = 10;
            Vector3 EvalOrbit(int index)
            {
                float a = (index / (float)segments) * Mathf.PI * 2f + t * 0.45f;
                float r = 2.65f + 0.35f * Mathf.Sin(a * 3f - t * 1.8f);
                float y = 0.85f * Mathf.Sin(a * 2f + t * 1.3f) + 0.2f;
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }

            for (int i = 0; i < segments; i++)
            {
                _canvas.Spline(
                    EvalOrbit(i - 1),
                    EvalOrbit(i),
                    EvalOrbit(i + 1),
                    EvalOrbit(i + 2)
                );
            }

            _canvas.Pop();
        }

        // Outer carousel holding every 2D primitive + custom BeginShape/PolygonFill.
        private void DrawPrimitiveRing(float t)
        {
            const int stationCount = 8;
            const float ringRadius = 3.55f;

            for (int i = 0; i < stationCount; i++)
            {
                float orbitAngle = (i / (float)stationCount) * Mathf.PI * 2f + t * 0.22f;
                float bob = Mathf.Sin(t * 1.9f + i * 0.85f) * 0.32f;

                _canvas.Push();
                _canvas.Translate(
                    Mathf.Cos(orbitAngle) * ringRadius,
                    0.2f + bob,
                    Mathf.Sin(orbitAngle) * ringRadius
                );
                // Face outward while gently swaying so every camera angle catches depth and parallax.
                _canvas.RotateY(-orbitAngle + Mathf.PI * 0.5f + Mathf.Sin(t * 1.1f + i) * 0.35f);

                switch (i)
                {
                    case 0:
                        DrawCircleStation(t);
                        break;
                    case 1:
                        DrawEllipseStation(t);
                        break;
                    case 2:
                        DrawArcStation(t);
                        break;
                    case 3:
                        DrawRectStation(t);
                        break;
                    case 4:
                        DrawSquareStation(t);
                        break;
                    case 5:
                        DrawTriangleStation(t);
                        break;
                    case 6:
                        DrawQuadStation(t);
                        break;
                    case 7:
                        DrawCustomPolygonStation(t);
                        break;
                }

                _canvas.Pop();
            }
        }

        // Primitive: Circle
        private void DrawCircleStation(float t)
        {
            float pulse = 0.85f + 0.2f * Mathf.Sin(t * 2.8f);
            _canvas.Fill(Sky);
            _canvas.Stroke(SoftWhite);
            _canvas.StrokeWeight(0.05f);
            _canvas.Circle(0f, 0f, 1.05f * pulse);

            _canvas.NoFill();
            _canvas.Stroke(Turquoise);
            _canvas.StrokeWeight(0.04f);
            _canvas.Circle(0f, 0f, 0.08f, 1.45f + 0.18f * Mathf.Cos(t * 2.8f));
        }

        // Primitive: Ellipse
        private void DrawEllipseStation(float t)
        {
            float stretch = 1f + 0.32f * Mathf.Sin(t * 3.0f);
            _canvas.RotateZ(t * 0.9f);
            _canvas.Fill(Lavender);
            _canvas.Stroke(SoftWhite);
            _canvas.StrokeWeight(0.05f);
            _canvas.Ellipse(0f, 0f, 1.35f * stretch, 0.72f / stretch);
        }

        // Primitive: Arc (Pie, Chord, Open)
        private void DrawArcStation(float t)
        {
            float chomp = 0.25f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 4.2f));
            _canvas.Fill(Sunflower);
            _canvas.Stroke(SoftWhite);
            _canvas.StrokeWeight(0.045f);
            _canvas.Arc(0f, 0f, 1.15f, 1.15f, chomp, Mathf.PI * 2f - chomp, ArcMode.Pie);

            _canvas.Fill(new Color(Coral.r, Coral.g, Coral.b, 0.85f));
            _canvas.Arc(0f, 0f, 0.06f, 1.48f, 1.48f, t * 1.4f, t * 1.4f + Mathf.PI * 0.75f, ArcMode.Chord);

            _canvas.NoFill();
            _canvas.Stroke(Turquoise);
            _canvas.StrokeWeight(0.055f);
            _canvas.Arc(0f, 0f, -0.06f, 1.72f, 1.72f, -t * 1.8f, -t * 1.8f + Mathf.PI * 1.15f, ArcMode.Open);
        }

        // Primitive: Rect (animated rounded corners)
        private void DrawRectStation(float t)
        {
            float radius = 0.04f + 0.34f * (0.5f + 0.5f * Mathf.Sin(t * 2.4f));
            _canvas.RotateZ(Mathf.Sin(t * 1.4f) * 0.45f);
            _canvas.Fill(Coral);
            _canvas.Stroke(SoftWhite);
            _canvas.StrokeWeight(0.05f);
            _canvas.Rect(0f, 0f, 1.4f, 0.88f, radius);
        }

        // Primitive: Square (nested twisting squares)
        private void DrawSquareStation(float t)
        {
            for (int i = 0; i < SquareShades.Length; i++)
            {
                _canvas.Push();
                _canvas.Translate(0f, 0f, (i - 1) * 0.09f);
                _canvas.RotateZ(t * (1.0f + i * 0.35f) + i * 0.45f);
                _canvas.Fill(SquareShades[i]);
                _canvas.Stroke(SoftWhite);
                _canvas.StrokeWeight(0.045f);
                _canvas.Square(0f, 0f, 1.15f - i * 0.32f, 0.08f);
                _canvas.Pop();
            }
        }

        // Primitive: Triangle
        private void DrawTriangleStation(float t)
        {
            float scale = 0.9f + 0.18f * Mathf.Sin(t * 2.6f);
            _canvas.RotateZ(-t * 1.15f);
            _canvas.Scale(scale);
            _canvas.Fill(Peach);
            _canvas.Stroke(SoftWhite);
            _canvas.StrokeWeight(0.055f);
            _canvas.Triangle(
                0f, 0.78f,
                -0.68f, -0.45f,
                0.68f, -0.45f
            );
        }

        // Primitive: Quad (morphing corners)
        private void DrawQuadStation(float t)
        {
            float w = Mathf.Sin(t * 2.5f) * 0.25f;
            float h = Mathf.Cos(t * 2.1f) * 0.22f;
            _canvas.Fill(Rose);
            _canvas.Stroke(SoftWhite);
            _canvas.StrokeWeight(0.05f);
            _canvas.Quad(
                -0.55f + w, 0.58f + h,
                0.62f + h, 0.45f - w,
                0.52f - w, -0.58f - h,
                -0.64f - h, -0.42f + w
            );
        }

        // Primitive: BeginShape / Vertex / BeginContour / EndShape (PolygonFill with hole)
        private void DrawCustomPolygonStation(float t)
        {
            const int points = 5;
            float outerR = 0.82f + 0.08f * Mathf.Sin(t * 3.1f);
            float innerR = 0.38f + 0.08f * Mathf.Cos(t * 2.3f);

            _canvas.RotateZ(t * 0.8f);
            _canvas.Fill(Turquoise);
            _canvas.Stroke(SoftWhite);
            _canvas.StrokeWeight(0.045f);

            _canvas.BeginShape();
            for (int i = 0; i < points * 2; i++)
            {
                float a = (i / (float)(points * 2)) * Mathf.PI * 2f;
                float r = (i % 2 == 0) ? outerR : innerR;
                _canvas.Vertex(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }

            // Counter-wound inner hole rotating in the opposite direction.
            _canvas.BeginContour();
            const int holeSides = 4;
            float holeSpin = -t * 1.9f;
            const float holeR = 0.24f;
            for (int i = holeSides - 1; i >= 0; i--)
            {
                float a = holeSpin + (i / (float)holeSides) * Mathf.PI * 2f;
                _canvas.Vertex(Mathf.Cos(a) * holeR, Mathf.Sin(a) * holeR);
            }
            _canvas.EndContour();
            _canvas.EndShape(ShapeCloseMode.Close);
        }
    }
}
