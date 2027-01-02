using System.IO;
using Novent.Gameplay.Cameras;
using Novent.Gameplay.Input;
using Novent.Gameplay.Shared.Input;
using Novent.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Novent.Editor.Scenes
{
    /// <summary>
    /// What every play scene needs, the same way each time: the shared camera prefab, light, input and UI.
    /// Scene builders call these instead of keeping their own copies.
    /// </summary>
    public static class PlaySceneParts
    {
        public const string CameraPrefabPath = "Assets/_Project/Prefabs/Camera/GameCamera.prefab";

        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string CameraConfigPath = "Assets/_Project/Configs/Camera/CameraConfig.asset";
        private const string InputActionsPath = "Assets/_Project/Input/NoventInput.inputactions";
        private const string UiPrefabsFolder = "Assets/_Project/Prefabs/UI";

        private const string ShapeShader = "Novent/Shape Decal";

        private static readonly Color s_space = new Color32(18, 18, 54, 255);
        private static readonly Vector2 s_referenceResolution = new Vector2(1920f, 1080f);

        /// <summary>An empty scene that replaces whatever is open. Call Save when it is filled.</summary>
        public static Scene NewScene()
        {
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        /// <summary>
        /// Writes the scene over the old one, whose .meta and therefore GUID stay, and lists it in
        /// Build Settings.
        /// </summary>
        public static void Save(Scene scene, string name)
        {
            var path = $"{ScenesFolder}/{name}.unity";
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException($"Unity could not save {path}.");
            }
            AddToBuild(path);
            Debug.Log($"Scene rebuilt: {path}.");
        }

        /// <summary>Asks to save open work first; false = the user cancelled.</summary>
        public static bool ConfirmReplaceOpenScenes()
        {
            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        /// <summary>An instance of the camera prefab, which is made on first use and never overwritten.</summary>
        public static GameCamera AddCamera()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
            if (prefab == null)
            {
                prefab = CreateCameraPrefab();
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            return instance.GetComponent<GameCamera>();
        }

        public static Light AddLight()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return light;
        }

        public static void AddInput(InputContext startContext)
        {
            var root = new GameObject("Input").AddComponent<GameInputRoot>();
            var actions = AssetDatabase.LoadMainAssetAtPath(InputActionsPath);
            if (actions == null)
            {
                throw new FileNotFoundException("The input actions asset is missing.", InputActionsPath);
            }
            SetReference(root, "_actions", actions);
            SetEnum(root, "_startContext", (int)startContext);
        }

        /// <summary>
        /// An instance of the UI's root prefab. Before Novent > UI > Rebuild Prefabs has made one, an
        /// empty canvas stands in, so the scene plays without screens.
        /// </summary>
        public static void AddUi()
        {
            var prefab = FindUiRoot();
            GameObject ui;
            if (prefab != null)
            {
                ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
            else
            {
                ui = CreateBareCanvas();
                Debug.LogWarning("No prefab with a UIRoot yet: the scene got an empty canvas. " +
                    "Run Novent > UI > Rebuild Prefabs, then rebuild this scene.");
            }
            if (ui.GetComponentInChildren<EventSystem>(true) == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
        }

        /// <summary>The asset at this path, created with the code's defaults when it does not exist.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                EnsureFolder(Path.GetDirectoryName(path));
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        /// <summary>Writes the code's defaults over an asset, whose GUID and references to it stay.</summary>
        public static void ResetToDefaults<T>(string path) where T : ScriptableObject
        {
            var asset = LoadOrCreate<T>(path);
            var name = asset.name;
            var fresh = ScriptableObject.CreateInstance<T>();
            EditorUtility.CopySerialized(fresh, asset);
            asset.name = name;
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(asset);
        }

        /// <summary>The shader a stage draws light, shadows and effects with.</summary>
        public static void SetShapeShader(Object stage)
        {
            var shader = Shader.Find(ShapeShader);
            if (shader == null)
            {
                throw new FileNotFoundException($"The shader {ShapeShader} is missing.");
            }
            SetReference(stage, "_shapeShader", shader);
        }

        /// <summary>Fills a private serialized field; a renamed field fails here instead of at Play.</summary>
        public static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            Find(serialized, field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            var parent = Path.GetDirectoryName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent.Replace('\\', '/'), Path.GetFileName(path));
        }

        private static void SetEnum(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            Find(serialized, field).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject serialized, string field)
        {
            return serialized.FindProperty(field)
                ?? throw new System.MissingFieldException($"{serialized.targetObject.GetType().Name} has no serialized field {field}.");
        }

        private static GameObject CreateCameraPrefab()
        {
            var root = new GameObject("GameCamera") { tag = "MainCamera" };
            var camera = root.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = s_space;
            camera.nearClipPlane = 0.1f;
            root.AddComponent<AudioListener>();

            // Paints the side bars that very wide screens get, before the game camera draws.
            var bars = new GameObject("Bars").AddComponent<Camera>();
            bars.transform.SetParent(root.transform, false);
            bars.orthographic = true;
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = Color.black;
            bars.cullingMask = 0;
            bars.depth = camera.depth - 1f;
            bars.enabled = false;

            var game = root.AddComponent<GameCamera>();
            SetReference(game, "_config", LoadOrCreate<CameraConfig>(CameraConfigPath));
            SetReference(game, "_barsCamera", bars);

            EnsureFolder(Path.GetDirectoryName(CameraPrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, CameraPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject FindUiRoot()
        {
            if (!AssetDatabase.IsValidFolder(UiPrefabsFolder))
            {
                return null;
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabsFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null && prefab.GetComponent<UIRoot>() != null)
                {
                    return prefab;
                }
            }
            return null;
        }

        private static GameObject CreateBareCanvas()
        {
            var ui = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = s_referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = ui.AddComponent<UIRoot>();
            var registries = AssetDatabase.FindAssets("t:PanelRegistry");
            if (registries.Length > 0)
            {
                SetReference(root, "_registry",
                    AssetDatabase.LoadAssetAtPath<PanelRegistry>(AssetDatabase.GUIDToAssetPath(registries[0])));
            }
            return ui;
        }

        private static void AddToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var scene in scenes)
            {
                if (scene.path == path)
                {
                    return;
                }
            }
            ArrayUtility.Add(ref scenes, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes;
        }
    }
}
