using Unite.Drawing;
using UnityEngine;

namespace Unite.Canvas
{
    public partial class UCanvas
    {
        // Editor only in effect. The field stays in players as well so that the serialized
        // layout of UCanvas is the same in the Editor and in builds.
        [Tooltip("Editor only: also draws into Scene View cameras in World/CanvasLocal modes, or redirects to the focused Scene View in Screen modes.")]
        [SerializeField] private bool _drawInSceneView = true;

        private Camera _targetCamera;
        private bool _fallbackWarned;

        /// <summary>
        /// Restricts this canvas to a single camera, or pass null for the mode default:
        /// all cameras whose culling mask includes this canvas's layer in
        /// <see cref="DrawingMode.World"/> and <see cref="DrawingMode.CanvasLocal"/> modes,
        /// or <see cref="Camera.main"/> in screen modes.
        /// </summary>
        /// <remarks>
        /// When an explicitly set camera is destroyed, the canvas logs a one-time warning
        /// and falls back to the mode default. In the Editor, Scene View rendering in
        /// spatial modes is controlled by the <c>_drawInSceneView</c> setting regardless of
        /// the target camera.
        /// </remarks>
        public void SetCamera(Camera cam)
        {
            _targetCamera = cam;
            _fallbackWarned = false;
        }

        /// <summary>
        /// The reference camera for this canvas (used for screen-mode rendering and
        /// camera-dependent metrics such as <see cref="Width"/> and text sizing), or null
        /// when none is available.
        /// </summary>
        internal Camera ActiveCamera => ResolveReferenceCamera();

        internal bool ShouldRenderTo(Camera cam)
        {
            if (!cam)
                return false;

            if (cam.scene.IsValid() && cam.scene != gameObject.scene)
                return false;

            if ((cam.cullingMask & (1 << gameObject.layer)) == 0)
                return false;

            if (IsSpatialMode)
                return ShouldRenderSpatialTo(cam);

            return cam == ActiveCamera;
        }

        private bool ShouldRenderSpatialTo(Camera cam)
        {
#if UNITY_EDITOR
            if (cam.cameraType == CameraType.SceneView)
                return _drawInSceneView;
#endif
            if (TryGetExplicitTarget(out var target))
                return cam == target;

            return cam.cameraType is CameraType.Game or CameraType.VR;
        }

        private Camera ResolveReferenceCamera()
        {
#if UNITY_EDITOR
            var sceneView = FocusedSceneView();
            if (_drawInSceneView && sceneView)
                return sceneView.camera;
#endif
            if (TryGetExplicitTarget(out var target))
                return target;

            return Camera.main;
        }

        private bool TryGetExplicitTarget(out Camera target)
        {
            if (_targetCamera)
            {
                target = _targetCamera;
                return true;
            }

            // A target that compares equal to null without being a null reference was destroyed.
            // Leaving the camera unset (null) is not a fallback.
            if (!ReferenceEquals(_targetCamera, null) && !_fallbackWarned)
            {
                if (IsSpatialMode)
                {
                    Debug.LogWarning(
                        $"p5.Unite: The target camera of '{name}' was destroyed. Falling back to all cameras."
                    );
                    _fallbackWarned = true;
                }
                else
                {
                    var mainCamera = Camera.main;
                    if (mainCamera)
                    {
                        Debug.LogWarning(
                            $"p5.Unite: The target camera of '{name}' was destroyed. Falling back to Camera.main ('{mainCamera.name}')."
                        );
                        _fallbackWarned = true;
                    }
                }
            }

            target = null;
            return false;
        }

#if UNITY_EDITOR
        // The Scene View focused last, or null after the Game view was focused. Focusing any
        // other window (Hierarchy, Inspector, ...) keeps it, so the Scene View can be watched
        // while working in other panels.
        private static UnityEditor.SceneView _focusedSceneView;

        private static UnityEditor.SceneView FocusedSceneView()
        {
            var window = UnityEditor.EditorWindow.focusedWindow;
            if (window is UnityEditor.SceneView sceneView)
                _focusedSceneView = sceneView;
            else if (window != null && window.GetType().Name == "GameView") // GameView is internal
                _focusedSceneView = null;

            return _focusedSceneView;
        }
#endif
    }
}
