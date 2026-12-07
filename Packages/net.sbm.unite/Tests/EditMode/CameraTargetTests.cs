using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unite.Canvas;
using Unite.Drawing;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Unite.Tests
{
    public sealed class CameraTargetTests
    {
        private readonly List<GameObject> _createdObjects = new();
        private readonly List<Camera> _disabledSceneCameras = new();
        private GameObject _canvasObject;
        private UCanvas _canvas;

        [SetUp]
        public void SetUp()
        {
            // Isolate from any MainCamera already present in the open scene so
            // Camera.main resolves deterministically to cameras created by the test.
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (cam.enabled && cam.CompareTag("MainCamera"))
                {
                    cam.enabled = false;
                    _disabledSceneCameras.Add(cam);
                }
            }

            _canvasObject = CreateObject("CameraTargetTests_Canvas");
            _canvas = _canvasObject.AddComponent<UCanvas>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _createdObjects)
            {
                if (obj)
                    Object.DestroyImmediate(obj);
            }
            _createdObjects.Clear();

            foreach (var cam in _disabledSceneCameras)
            {
                if (cam)
                    cam.enabled = true;
            }
            _disabledSceneCameras.Clear();
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeDrawsToAllMatchingGameCamerasByDefault(DrawingMode mode)
        {
            _canvas.CreateCanvas(mode);
            var camA = CreateCamera("CamA", tag: "MainCamera");
            var camB = CreateCamera("CamB");

            Assert.That(_canvas.ShouldRenderTo(camA), Is.True);
            Assert.That(_canvas.ShouldRenderTo(camB), Is.True);
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeRespectsCullingMask(DrawingMode mode)
        {
            const int customLayer = 8;
            _canvasObject.layer = customLayer;
            _canvas.CreateCanvas(mode);

            var matchingCam = CreateCamera("MatchingCam");
            matchingCam.cullingMask = 1 << customLayer;

            var excludedCam = CreateCamera("ExcludedCam");
            excludedCam.cullingMask = ~(1 << customLayer);

            Assert.That(_canvas.ShouldRenderTo(matchingCam), Is.True);
            Assert.That(_canvas.ShouldRenderTo(excludedCam), Is.False);
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeExcludesPreviewAndReflectionCamerasByDefault(DrawingMode mode)
        {
            _canvas.CreateCanvas(mode);

            var previewCam = CreateCamera("PreviewCam", cameraType: CameraType.Preview);
            var reflectionCam = CreateCamera("ReflectionCam", cameraType: CameraType.Reflection);
            var vrCam = CreateCamera("VrCam", cameraType: CameraType.VR);

            Assert.That(_canvas.ShouldRenderTo(previewCam), Is.False);
            Assert.That(_canvas.ShouldRenderTo(reflectionCam), Is.False);
            Assert.That(_canvas.ShouldRenderTo(vrCam), Is.True);
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeSetCameraRestrictsToSingleCameraAndNullRestoresAll(DrawingMode mode)
        {
            _canvas.CreateCanvas(mode);
            var camA = CreateCamera("CamA");
            var camB = CreateCamera("CamB");

            _canvas.SetCamera(camA);
            Assert.That(_canvas.ShouldRenderTo(camA), Is.True);
            Assert.That(_canvas.ShouldRenderTo(camB), Is.False);

            _canvas.SetCamera(null);
            Assert.That(_canvas.ShouldRenderTo(camA), Is.True);
            Assert.That(_canvas.ShouldRenderTo(camB), Is.True);
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeSetCameraAllowsExplicitPreviewOrReflectionCamera(DrawingMode mode)
        {
            _canvas.CreateCanvas(mode);
            var previewCam = CreateCamera("PreviewCam", cameraType: CameraType.Preview);
            var reflectionCam = CreateCamera("ReflectionCam", cameraType: CameraType.Reflection);

            _canvas.SetCamera(previewCam);
            Assert.That(_canvas.ShouldRenderTo(previewCam), Is.True);
            Assert.That(_canvas.ShouldRenderTo(reflectionCam), Is.False);

            _canvas.SetCamera(reflectionCam);
            Assert.That(_canvas.ShouldRenderTo(previewCam), Is.False);
            Assert.That(_canvas.ShouldRenderTo(reflectionCam), Is.True);
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeDestroyedTargetFallsBackToAllCamerasWithOneWarning(DrawingMode mode)
        {
            var camA = CreateCamera("CamA");
            var camB = CreateCamera("CamB");
            _canvas.CreateCanvas(mode, targetCamera: camA);

            Object.DestroyImmediate(camA.gameObject);

            LogAssert.Expect(LogType.Warning, new Regex("Falling back to all cameras"));
            Assert.That(_canvas.ShouldRenderTo(camB), Is.True);
            // Second check must not log a duplicate warning.
            Assert.That(_canvas.ShouldRenderTo(camB), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

#if UNITY_EDITOR
        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeSceneViewFollowsDrawInSceneViewSetting(DrawingMode mode)
        {
            _canvas.CreateCanvas(mode);
            var sceneCam = CreateCamera("SceneCam", cameraType: CameraType.SceneView);

            SetDrawInSceneView(true);
            Assert.That(_canvas.ShouldRenderTo(sceneCam), Is.True);

            SetDrawInSceneView(false);
            Assert.That(_canvas.ShouldRenderTo(sceneCam), Is.False);
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeSetCameraStillFollowsDrawInSceneViewForSceneViewCamera(DrawingMode mode)
        {
            var camA = CreateCamera("CamA");
            var sceneCam = CreateCamera("SceneCam", cameraType: CameraType.SceneView);
            _canvas.CreateCanvas(mode, targetCamera: camA);

            SetDrawInSceneView(true);
            Assert.That(_canvas.ShouldRenderTo(sceneCam), Is.True);

            SetDrawInSceneView(false);
            Assert.That(_canvas.ShouldRenderTo(sceneCam), Is.False);
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeExcludesCameraBoundToDifferentScene(DrawingMode mode)
        {
            _canvas.CreateCanvas(mode);
            var previewScene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var sceneCam = CreateCamera("PrefabStageSceneCam", cameraType: CameraType.SceneView);
                sceneCam.scene = previewScene;

                SetDrawInSceneView(true);
                Assert.That(_canvas.ShouldRenderTo(sceneCam), Is.False);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
#endif

        [TestCase(DrawingMode.ScreenOverlay)]
        [TestCase(DrawingMode.Screen)]
        [TestCase(DrawingMode.NormalizedScreenOverlay)]
        [TestCase(DrawingMode.NormalizedScreen)]
        public void ScreenModeDrawsOnlyToSingleTargetOrMainCamera(DrawingMode mode)
        {
#if UNITY_EDITOR
            SetDrawInSceneView(false);
#endif
            var mainCam = CreateCamera("MainCam", tag: "MainCamera");
            var otherCam = CreateCamera("OtherCam");
            _canvas.CreateCanvas(mode);

            Assert.That(_canvas.ShouldRenderTo(mainCam), Is.True);
            Assert.That(_canvas.ShouldRenderTo(otherCam), Is.False);

            _canvas.SetCamera(otherCam);
            Assert.That(_canvas.ShouldRenderTo(mainCam), Is.False);
            Assert.That(_canvas.ShouldRenderTo(otherCam), Is.True);
        }

        [Test]
        public void ScreenModeDestroyedTargetFallsBackToMainCameraWithOneWarning()
        {
#if UNITY_EDITOR
            SetDrawInSceneView(false);
#endif
            var mainCam = CreateCamera("MainCam", tag: "MainCamera");
            var otherCam = CreateCamera("OtherCam");
            _canvas.CreateCanvas(DrawingMode.ScreenOverlay, targetCamera: otherCam);

            Object.DestroyImmediate(otherCam.gameObject);

            LogAssert.Expect(LogType.Warning, new Regex("Falling back to Camera\\.main"));
            Assert.That(_canvas.ShouldRenderTo(mainCam), Is.True);
            Assert.That(_canvas.ShouldRenderTo(mainCam), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(DrawingMode.ScreenOverlay)]
        [TestCase(DrawingMode.Screen)]
        [TestCase(DrawingMode.NormalizedScreenOverlay)]
        [TestCase(DrawingMode.NormalizedScreen)]
        public void ScreenModeRespectsCullingMask(DrawingMode mode)
        {
#if UNITY_EDITOR
            SetDrawInSceneView(false);
#endif
            const int customLayer = 8;
            _canvasObject.layer = customLayer;
            var mainCam = CreateCamera("MainCam", tag: "MainCamera");
            _canvas.CreateCanvas(mode);

            mainCam.cullingMask = ~(1 << customLayer);
            Assert.That(_canvas.ShouldRenderTo(mainCam), Is.False);

            mainCam.cullingMask = 1 << customLayer;
            Assert.That(_canvas.ShouldRenderTo(mainCam), Is.True);
        }

        [Test]
        public void ShouldRenderToReturnsFalseForNullCamera()
        {
            _canvas.CreateCanvas(DrawingMode.World);
            Assert.That(_canvas.ShouldRenderTo(null), Is.False);
        }

        [Test]
        public void UninitializedWidthAndHeightThrowHelpfulException()
        {
#if UNITY_EDITOR
            SetDrawInSceneView(false);
#endif
            CreateCamera("MainCam", tag: "MainCamera");

            var widthEx = Assert.Throws<NullReferenceException>(() => _ = _canvas.Width);
            Assert.That(widthEx.Message, Does.StartWith("p5.Unite:"));

            var heightEx = Assert.Throws<NullReferenceException>(() => _ = _canvas.Height);
            Assert.That(heightEx.Message, Does.StartWith("p5.Unite:"));
        }

        [TestCase(DrawingMode.World)]
        [TestCase(DrawingMode.CanvasLocal)]
        public void SpatialModeDimensionsAreMinusOneEvenWithoutCameras(DrawingMode mode)
        {
#if UNITY_EDITOR
            SetDrawInSceneView(false);
#endif
            _canvas.CreateCanvas(mode);

            Assert.That(_canvas.Width, Is.EqualTo(-1));
            Assert.That(_canvas.Height, Is.EqualTo(-1));
        }

        private GameObject CreateObject(string name)
        {
            var obj = new GameObject(name);
            _createdObjects.Add(obj);
            return obj;
        }

        private Camera CreateCamera(
            string name,
            string tag = "Untagged",
            CameraType cameraType = CameraType.Game
        )
        {
            var obj = CreateObject(name);
            obj.tag = tag;
            var cam = obj.AddComponent<Camera>();
            cam.cameraType = cameraType;
            cam.cullingMask = ~0;
            return cam;
        }

#if UNITY_EDITOR
        private void SetDrawInSceneView(bool enabled)
        {
            var serialized = new UnityEditor.SerializedObject(_canvas);
            serialized.FindProperty("_drawInSceneView").boolValue = enabled;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
#endif
    }
}
