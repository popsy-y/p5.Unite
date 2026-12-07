using UnityEngine;

namespace Unite.Examples
{
    /// <summary>
    /// Arranges four cameras in a 2x2 split Game View and animates them either
    /// from the same synchronized angle or along four independent trajectories.
    /// </summary>
    public sealed class MultiCameraRig : MonoBehaviour
    {
        public enum CameraMotionMode
        {
            SameAngle,
            Independent
        }

        private static readonly Rect[] QuadViewports =
        {
            new(0.0f, 0.5f, 0.5f, 0.5f), // Top-Left
            new(0.5f, 0.5f, 0.5f, 0.5f), // Top-Right
            new(0.0f, 0.0f, 0.5f, 0.5f), // Bottom-Left
            new(0.5f, 0.0f, 0.5f, 0.5f)  // Bottom-Right
        };

        private static readonly string[] IndependentLabels =
        {
            "Cam 1 — Wide Orbit",
            "Cam 2 — High Top-Down",
            "Cam 3 — Low Sweep",
            "Cam 4 — Figure-8 Roll"
        };

        [Header("Cameras (4 in 2x2 Grid)")]
        [SerializeField] private Camera[] _cameras = new Camera[4];
        [SerializeField] private Vector3 _lookAtCenter = new(0f, 0.1f, 0f);

        [Header("Motion")]
        [SerializeField] private CameraMotionMode _motionMode = CameraMotionMode.Independent;
        [SerializeField] private float _motionSpeed = 1f;

        [Header("Overlay")]
        [SerializeField] private bool _showOverlay = true;
        [SerializeField] private MultiCameraShowcase _showcase;

        private float _elapsed;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;

        public CameraMotionMode MotionMode
        {
            get => _motionMode;
            set => _motionMode = value;
        }

        public Camera[] Cameras
        {
            get => _cameras;
            set => _cameras = value;
        }

        public MultiCameraShowcase Showcase
        {
            get => _showcase;
            set => _showcase = value;
        }

        private void OnEnable()
        {
            ApplyQuadViewports();
            UpdateCameraTransforms(_elapsed);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime * _motionSpeed;
            UpdateCameraTransforms(_elapsed);
        }

        public void ApplyQuadViewports()
        {
            if (_cameras == null)
                return;

            int count = Mathf.Min(_cameras.Length, QuadViewports.Length);
            for (int i = 0; i < count; i++)
            {
                if (_cameras[i])
                    _cameras[i].rect = QuadViewports[i];
            }
        }

        public void UpdateCameraTransforms(float t)
        {
            if (_cameras == null)
                return;

            int count = Mathf.Min(_cameras.Length, QuadViewports.Length);
            for (int i = 0; i < count; i++)
            {
                var cam = _cameras[i];
                if (!cam)
                    continue;

                if (_motionMode == CameraMotionMode.SameAngle)
                    ApplySyncedPose(cam, t);
                else
                    ApplyIndependentPose(cam, i, t);
            }
        }

        private void ApplySyncedPose(Camera cam, float t)
        {
            float angle = t * 0.42f + 0.5f;
            float radius = 9.2f + Mathf.Sin(t * 0.65f) * 1.1f;
            float height = 3.2f + Mathf.Sin(t * 0.85f) * 1.4f;

            Vector3 pos = _lookAtCenter + new Vector3(
                Mathf.Cos(angle) * radius,
                height,
                Mathf.Sin(angle) * radius
            );

            cam.transform.position = pos;
            cam.transform.LookAt(_lookAtCenter, Vector3.up);
        }

        private void ApplyIndependentPose(Camera cam, int index, float t)
        {
            Vector3 pos;
            Vector3 lookTarget = _lookAtCenter;
            float rollDegrees = 0f;

            switch (index)
            {
                case 0:
                    {
                        // Wide elevated orbit.
                        float angle = t * 0.35f + 0.4f;
                        const float radius = 10.2f;
                        float height = 3.6f + Mathf.Sin(t * 0.7f) * 0.9f;
                        pos = _lookAtCenter + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                        break;
                    }
                case 1:
                    {
                        // High top-down counter-orbit with gentle zoom breathing.
                        float angle = -t * 0.55f + 1.2f;
                        float radius = 3.8f + Mathf.Sin(t * 0.9f) * 1.2f;
                        float height = 8.4f + Mathf.Cos(t * 0.6f) * 1.4f;
                        pos = _lookAtCenter + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                        break;
                    }
                case 2:
                    {
                        // Low dramatic side sweep looking slightly upward.
                        float angle = t * 0.48f + Mathf.PI;
                        float radius = 8.2f + Mathf.Cos(t * 0.8f) * 0.9f;
                        float height = -0.35f + Mathf.Sin(t * 1.05f) * 0.85f;
                        pos = _lookAtCenter + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                        lookTarget = _lookAtCenter + new Vector3(0f, 0.35f, 0f);
                        break;
                    }
                default:
                    {
                        // Dynamic figure-8 (Lissajous) glide with subtle camera roll.
                        float x = Mathf.Sin(t * 0.58f) * 8.6f;
                        float z = Mathf.Sin(t * 1.16f + 0.6f) * 4.2f + 6.4f;
                        float y = 2.0f + Mathf.Cos(t * 0.82f) * 2.4f;
                        pos = _lookAtCenter + new Vector3(x, y, z);
                        rollDegrees = Mathf.Sin(t * 0.7f) * 14f;
                        break;
                    }
            }

            cam.transform.position = pos;
            cam.transform.LookAt(lookTarget, Vector3.up);
            if (Mathf.Abs(rollDegrees) > 0.001f)
                cam.transform.Rotate(0f, 0f, rollDegrees, Space.Self);
        }

        private void OnGUI()
        {
            if (!_showOverlay)
                return;

            EnsureStyles();

            float w = Screen.width;
            float h = Screen.height;

            // Subtle 2x2 divider lines.
            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.18f);
            GUI.DrawTexture(new Rect(w * 0.5f - 1f, 0f, 2f, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, h * 0.5f - 1f, w, 2f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            // Per-viewport camera labels.
            for (int i = 0; i < QuadViewports.Length; i++)
            {
                Rect vp = QuadViewports[i];
                float x = vp.x * w + 10f;
                // GUI y=0 is top; Camera viewport y=0 is bottom.
                float y = (1f - (vp.y + vp.height)) * h + 8f;
                float labelW = Mathf.Max(0f, vp.width * w - 20f);

                string label = _motionMode == CameraMotionMode.SameAngle
                    ? $"Cam {i + 1} — Same Angle"
                    : IndependentLabels[i];

                if (_showcase != null && _showcase.TargetCamera != null && _cameras != null && i < _cameras.Length)
                {
                    label += _cameras[i] == _showcase.TargetCamera ? " [Target]" : " [Filtered Out]";
                }

                GUI.Label(new Rect(x, y, labelW, 24f), label, _labelStyle);
            }

            // Compact bottom-center control bar (keeps all four top-left camera labels clear).
            float barW = Mathf.Min(460f, w - 16f);
            const float barH = 30f;
            GUILayout.BeginArea(new Rect((w - barW) * 0.5f, h - barH - 8f, barW, barH));
            GUILayout.BeginHorizontal();

            string motionLabel = _motionMode == CameraMotionMode.SameAngle
                ? "Cameras: Same Angle"
                : "Cameras: Independent";
            if (GUILayout.Button(motionLabel, _buttonStyle, GUILayout.Height(26f)))
            {
                _motionMode = _motionMode == CameraMotionMode.SameAngle
                    ? CameraMotionMode.Independent
                    : CameraMotionMode.SameAngle;
            }

            if (_showcase != null)
            {
                string spaceLabel = $"Mode: {_showcase.Mode}";
                if (GUILayout.Button(spaceLabel, _buttonStyle, GUILayout.Height(26f)))
                {
                    _showcase.Mode = _showcase.Mode == MultiCameraShowcase.SpatialMode.World
                        ? MultiCameraShowcase.SpatialMode.CanvasLocal
                        : MultiCameraShowcase.SpatialMode.World;
                }

                string targetLabel = _showcase.TargetCamera == null
                    ? "Target: All"
                    : $"Target: {_showcase.TargetCamera.name}";
                if (GUILayout.Button(targetLabel, _buttonStyle, GUILayout.Height(26f)))
                {
                    Camera firstCam = _cameras != null && _cameras.Length > 0 ? _cameras[0] : null;
                    _showcase.TargetCamera = _showcase.TargetCamera == null ? firstCam : null;
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold
                };
                _labelStyle.normal.textColor = new Color(0.92f, 0.96f, 1f, 0.85f);
            }

            if (_buttonStyle == null)
            {
                _buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold
                };
            }
        }
    }
}
