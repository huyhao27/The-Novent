using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Novent.Editor.Art
{
    /// <summary>
    /// Builds the trial 3D body of Viet (U-301) from the GLB files: clips, controllers, materials, a prefab
    /// and a scene with painted walls. The game's own character stays as it is.
    /// </summary>
    public static class Viet3DBuilder
    {
        private const string Source = "Assets/NoventAssets/Characters/Viet/";
        private const string Built = Source + "Built/";
        private const string PrefabPath = Built + "Viet3D.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/Dev/Viet3D_Trial.unity";
        private const string CatalogPath = "Assets/_Project/Resources/VisualCatalog.asset";
        private const string InGameMenu = "Novent/Art/Viet 3D In Game";

        // glTFast imports every clip looping.
        private static readonly string[] s_once =
        {
            "FloatGesture", "StandGesture", "DrinkOxygen", "Grab", "Hit", "WallBump", "Airlock",
            "PressPanel", "PickUp", "GiveCargo", "WakeUp", "SuitUp", "DryFire"
        };

        [MenuItem("Novent/Art/Build Viet 3D (trial)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Directory.CreateDirectory(Built);
            AssetDatabase.Refresh();
            var toon = Find("Novent/Character Toon");
            var faint = Find("Novent/Character Faint");

            var root = new GameObject("Viet3D");
            var space = Suit(root.transform, "viet-ngoai", "Space", toon);
            var station = Suit(root.transform, "viet-tram", "Station", toon);
            AddTools(space.transform, toon);

            var body = root.AddComponent<ModelCharacter>();
            var fields = new SerializedObject(body);
            fields.FindProperty("_space").objectReferenceValue = space;
            fields.FindProperty("_station").objectReferenceValue = station;
            fields.FindProperty("_seenThrough").objectReferenceValue = Faint("SeenThrough", faint, CompareFunction.Greater, CompareFunction.NotEqual);
            fields.FindProperty("_ghost").objectReferenceValue = Faint("Ghost", faint, CompareFunction.LessEqual, CompareFunction.Always);
            fields.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            BuildScene(prefab);
            PutInGame(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log($"Viet 3D trial built: {PrefabPath}, {ScenePath}. Press Play in the scene.");
        }

        // The switch back to the 2D sheets: a prefab override on Viet in the catalog, or none.
        [MenuItem(InGameMenu)]
        private static void ToggleInGame()
        {
            var isOn = IsInGame();
            var prefab = isOn ? null : AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!isOn && prefab == null)
            {
                Debug.LogError($"No {PrefabPath}; run Novent/Art/Build Viet 3D (trial) first.");
                return;
            }

            PutInGame(prefab);
            AssetDatabase.SaveAssets();
        }

        [MenuItem(InGameMenu, true)]
        private static bool ShowInGame()
        {
            Menu.SetChecked(InGameMenu, IsInGame());
            return true;
        }

        private static bool IsInGame()
        {
            return Catalog().TryGet(VisualIds.CharacterViet, VisualStates.Default, out var entry) && entry.Prefab != null;
        }

        private static void PutInGame(GameObject prefab)
        {
            var catalog = Catalog();
            catalog.SetPrefabOverride(VisualIds.CharacterViet, prefab);
            EditorUtility.SetDirty(catalog);
        }

        private static VisualCatalog Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<VisualCatalog>(CatalogPath);
            return catalog != null ? catalog : throw new InvalidOperationException($"No catalog at {CatalogPath}.");
        }

        private static Animator Suit(Transform parent, string file, string name, Shader toon)
        {
            var path = Source + file + ".glb";
            var model = Load(path);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            item.name = name;
            Paint(item, toon);
            var animator = item.TryGetComponent<Animator>(out var found) ? found : item.AddComponent<Animator>();
            animator.runtimeAnimatorController = Controller(path, name, item.transform);
            animator.applyRootMotion = false;
            return animator;
        }

        private static AnimatorController Controller(string modelPath, string name, Transform body)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Built + name + ".controller");
            controller.AddParameter("Stride", AnimatorControllerParameterType.Float);
            controller.AddParameter("Once", AnimatorControllerParameterType.Float);
            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().ToArray();
            if (clips.Length == 0)
            {
                throw new InvalidOperationException($"No clips in {modelPath}; check the glTFast import (Animation: Mecanim).");
            }

            var machine = controller.layers[0].stateMachine;
            // The states point at the clips inside the file: copies of them weighed tens of MB as text.
            foreach (var clip in clips)
            {
                var state = machine.AddState(clip.name);
                state.motion = clip;
                // The file's clips all loop; one played once is placed by the code, which stops at its end.
                if (s_once.Contains(clip.name) || clip.name.StartsWith("Fire_") || clip.name.StartsWith("Release_"))
                {
                    state.timeParameterActive = true;
                    state.timeParameter = "Once";
                }
                // A walk is placed by the distance walked, not by time.
                if (clip.name == "Walk" || clip.name == "Run")
                {
                    state.timeParameterActive = true;
                    state.timeParameter = "Stride";
                }
                if (clip.name == "Float" || clip.name == "Stand")
                {
                    machine.defaultState = state;
                }
            }

            AddToolLayer(controller, clips, body);
            return controller;
        }

        // A held tool takes everything but the legs, so those go on flying. The hips are in it: the tool hangs
        // off the root, and the hands meet it only if all the way up to them comes from the same clip.
        private static void AddToolLayer(AnimatorController controller, AnimationClip[] clips, Transform body)
        {
            var tools = clips.Where(clip => clip.name.StartsWith("Hold_") || clip.name.StartsWith("Use_")).ToArray();
            if (tools.Length == 0)
            {
                return;
            }

            var mask = new AvatarMask { name = "UpperBody" };
            var parts = body.GetComponentsInChildren<Transform>(true).Where(part => part != body).ToArray();
            mask.transformCount = parts.Length;
            for (var i = 0; i < parts.Length; i++)
            {
                var path = AnimationUtility.CalculateTransformPath(parts[i], body);
                mask.SetTransformPath(i, path);
                mask.SetTransformActive(i, !path.Contains("/duiP") && !path.Contains("/duiT"));
            }
            AssetDatabase.AddObjectToAsset(mask, controller);

            var layer = new AnimatorControllerLayer
            {
                name = "Tool",
                avatarMask = mask,
                stateMachine = new AnimatorStateMachine { name = "Tool", hideFlags = HideFlags.HideInHierarchy }
            };
            AssetDatabase.AddObjectToAsset(layer.stateMachine, controller);
            foreach (var clip in tools)
            {
                layer.stateMachine.AddState(clip.name).motion = clip;
            }
            controller.AddLayer(layer);
        }

        private static void AddTools(Transform body, Shader toon)
        {
            var socket = body.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == "toolSocket");
            if (socket == null)
            {
                throw new InvalidOperationException("viet-ngoai.glb has no node 'toolSocket'.");
            }

            foreach (var path in Directory.GetFiles(Source, "TOL-*.glb"))
            {
                var tool = (GameObject)PrefabUtility.InstantiatePrefab(Load(path.Replace('\\', '/')), socket);
                tool.name = Path.GetFileNameWithoutExtension(path);
                tool.transform.localPosition = Vector3.zero;
                tool.transform.localRotation = Quaternion.identity;
                tool.transform.localScale = Vector3.one;
                Paint(tool, toon);
            }
        }

        // Swaps the unlit materials of the file for the game's toon shader; the see-through glass stays.
        private static void Paint(GameObject model, Shader toon)
        {
            // Parts share materials; one asset each, or a second create would pull the first from under them.
            var made = new Dictionary<Material, Material>();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterials = renderer.sharedMaterials.Select(source =>
                {
                    if (made.TryGetValue(source, out var cached))
                    {
                        return cached;
                    }

                    if (source.name.StartsWith("Glass"))
                    {
                        return Save(new Material(Find("Novent/Character Glass")), source, made, model);
                    }

                    var material = new Material(toon);
                    // The lining is a dome turned inside out: its ink hull would be a lid over the face.
                    // It and the lamps are flat colours in the web build.
                    if (source.name.StartsWith("HelmetLining") || source.name.StartsWith("Lamp"))
                    {
                        material.SetShaderPassEnabled("SRPDefaultUnlit", false);
                        material.SetVector("_Shade", Vector4.one);
                    }
                    if (source.HasProperty("baseColorTexture"))
                    {
                        material.mainTexture = source.GetTexture("baseColorTexture");
                    }
                    if (source.HasProperty("baseColorFactor"))
                    {
                        // glTFast already stores it as a screen colour.
                        material.color = source.GetColor("baseColorFactor");
                    }
                    return Save(material, source, made, model);
                }).ToArray();
            }
        }

        private static Material Save(Material material, Material source, Dictionary<Material, Material> made, GameObject model)
        {
            AssetDatabase.CreateAsset(material, $"{Built}{model.name}_{source.name}.mat");
            made.Add(source, material);
            return material;
        }

        private static Material Faint(string name, Shader shader, CompareFunction depth, CompareFunction stencil)
        {
            var material = new Material(shader);
            material.SetFloat("_DepthTest", (float)depth);
            material.SetFloat("_StencilTest", (float)stencil);
            AssetDatabase.CreateAsset(material, Built + name + ".mat");
            return material;
        }

        private static void BuildScene(GameObject prefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 3.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.25f, 0.27f, 0.36f);
            camera.transform.rotation = Quaternion.Euler(IsoView.PitchDegrees, IsoView.YawDegrees, 0f);
            camera.transform.position = new Vector3(0f, 0.6f, 0f) - IsoView.Forward * 20f;

            var bodies = new[] { "Hidden", "Front", "Flyer", "Walker" }.Select(name =>
            {
                var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                item.name = name;
                return item.GetComponent<ModelCharacter>();
            }).ToArray();

            var trial = new SerializedObject(new GameObject("Trial").AddComponent<ModelCharacterTrial>());
            var fields = new[] { "_hidden", "_front", "_flyer", "_walker" };
            for (var i = 0; i < fields.Length; i++)
            {
                trial.FindProperty(fields[i]).objectReferenceValue = bodies[i];
            }
            trial.ApplyModifiedPropertiesWithoutUndo();

            // Drawn and depth-written the way painted walls are. One stands before the first body, one behind the second.
            var wall = PaintedRenderer.CreateMaterial(Find("Novent/Painting"), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, true, false, DrawOrder.PaintedQueue);
            wall.color = new Color(0.55f, 0.45f, 0.35f);
            AssetDatabase.CreateAsset(wall, Built + "TrialWall.mat");
            var near = new Vector3(IsoView.PlaneAway.x, 0f, IsoView.PlaneAway.y);
            Wall(wall, new Vector3(-2f, 0.45f, 2f) - near * 0.8f);
            Wall(wall, new Vector3(2f, 0.45f, -2f) + near * 0.8f);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void Wall(Material material, Vector3 at)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wall.name = "Painted Wall";
            UnityEngine.Object.DestroyImmediate(wall.GetComponent<Collider>());
            wall.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, IsoView.YawDegrees, 0f));
            wall.transform.localScale = new Vector3(1.6f, 0.9f, 1f);
            var renderer = wall.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = DrawOrder.Standing;
        }

        private static Shader Find(string name)
        {
            var shader = Shader.Find(name);
            return shader != null ? shader : throw new InvalidOperationException($"Shader '{name}' not found.");
        }

        private static GameObject Load(string path)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return model != null ? model : throw new InvalidOperationException($"Missing model {path}; copy the GLB files there first.");
        }
    }
}
