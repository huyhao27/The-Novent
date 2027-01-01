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
    /// Builds the 3D bodies of the four player characters and the two people of the station from the GLB
    /// files: controllers, materials, a prefab each and a scene with painted walls. A switch in the menu puts them in the game or leaves the
    /// 2D sheets.
    /// </summary>
    public static class CharacterModelBuilder
    {
        private const string Root = "Assets/NoventAssets/Characters/";
        private const string Shared = Root + "Shared/Built/";
        // The thirteen tool files are the same for everybody; one set lies with the first character.
        private const string Tools = Root + "Viet/";
        private const string ScenePath = "Assets/_Project/Scenes/Dev/Characters3D_Trial.unity";
        private const string CatalogPath = "Assets/_Project/Resources/VisualCatalog.asset";
        private const string BuildMenu = "Novent/Art/Build 3D Characters (trial)";
        private const string InGameMenu = "Novent/Art/3D Characters In Game";

        private static readonly (string Name, string Id)[] s_people =
        {
            ("Viet", VisualIds.CharacterViet), ("Jonas", VisualIds.CharacterJonas),
            ("Mei", VisualIds.CharacterMei), ("Niamh", VisualIds.CharacterNiamh)
        };

        // They walk the station and wear nothing but its clothes.
        private static readonly (string Name, string Id)[] s_residents =
        {
            ("Ingrid", VisualIds.ResidentPrefix + "ingrid"), ("Linh", VisualIds.ResidentPrefix + "linh")
        };

        // Materials of this build by the file's material: a tool in four hands is painted once.
        private static readonly Dictionary<Material, Material> s_painted = new();

        // glTFast imports every clip looping.
        private static readonly string[] s_once =
        {
            "FloatGesture", "StandGesture", "DrinkOxygen", "Grab", "Hit", "WallBump", "Airlock",
            "PressPanel", "PickUp", "GiveCargo", "WakeUp", "SuitUp", "DryFire"
        };

        [MenuItem(BuildMenu)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // Before anything is written, so a missing file leaves no half build.
            foreach (var (name, _) in s_people)
            {
                Load(ModelPath(name, "ngoai"));
                Load(ModelPath(name, "tram"));
            }
            foreach (var (name, _) in s_residents)
            {
                Load(ModelPath(name, "tram"));
            }

            s_painted.Clear();
            Directory.CreateDirectory(Shared);
            foreach (var (name, _) in s_people)
            {
                Directory.CreateDirectory($"{Root}{name}/Built");
            }
            foreach (var (name, _) in s_residents)
            {
                Directory.CreateDirectory($"{Root}{name}/Built");
            }
            AssetDatabase.Refresh();

            var toon = Find("Novent/Character Toon");
            var faint = Find("Novent/Character Faint");
            var seenThrough = Faint("SeenThrough", faint, CompareFunction.Greater, CompareFunction.NotEqual);
            var ghost = Faint("Ghost", faint, CompareFunction.LessEqual, CompareFunction.Always);
            var prefabs = s_people.Select(person => Person(person.Name, toon, seenThrough, ghost)).ToArray();
            BuildScene(prefabs);
            var residents = s_residents.Select(person => Resident(person.Name, toon, seenThrough, ghost)).ToArray();
            PutInGame(prefabs, residents);
            AssetDatabase.SaveAssets();
            Debug.Log($"3D characters built: {s_people.Length + s_residents.Length} prefabs, {ScenePath}. Press Play in the scene.");
        }

        private static GameObject Person(string name, Shader toon, Material seenThrough, Material ghost)
        {
            var root = new GameObject(name + "3D");
            var space = Suit(root.transform, name, "ngoai", "Space", toon);
            var station = Suit(root.transform, name, "tram", "Station", toon);
            AddTools(space.transform, toon);

            var body = root.AddComponent<ModelCharacter>();
            var fields = new SerializedObject(body);
            fields.FindProperty("_space").objectReferenceValue = space;
            fields.FindProperty("_station").objectReferenceValue = station;
            fields.FindProperty("_seenThrough").objectReferenceValue = seenThrough;
            fields.FindProperty("_ghost").objectReferenceValue = ghost;
            fields.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject Resident(string name, Shader toon, Material seenThrough, Material ghost)
        {
            var root = new GameObject(name + "3D");
            var station = Suit(root.transform, name, "tram", "Station", toon, false);

            var body = root.AddComponent<ModelCharacter>();
            var fields = new SerializedObject(body);
            fields.FindProperty("_station").objectReferenceValue = station;
            fields.FindProperty("_seenThrough").objectReferenceValue = seenThrough;
            fields.FindProperty("_ghost").objectReferenceValue = ghost;
            fields.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static string PrefabPath(string name)
        {
            return $"{Root}{name}/Built/{name}3D.prefab";
        }

        private static string ModelPath(string name, string suit)
        {
            return $"{Root}{name}/{name.ToLowerInvariant()}-{suit}.glb";
        }

        // The switch back to the 2D sheets: a prefab override per character in the catalog, or none.
        [MenuItem(InGameMenu)]
        private static void ToggleInGame()
        {
            var isOn = IsInGame();
            var prefabs = s_people.Select(person => isOn ? null : AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(person.Name))).ToArray();
            var residents = s_residents.Select(person => isOn ? null : AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(person.Name))).ToArray();
            if (!isOn && prefabs.Concat(residents).Any(prefab => prefab == null))
            {
                Debug.LogError($"A prefab is missing; run {BuildMenu} first.");
                return;
            }

            PutInGame(prefabs, residents);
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

        private static void PutInGame(GameObject[] prefabs, GameObject[] residents)
        {
            var catalog = Catalog();
            for (var i = 0; i < s_people.Length; i++)
            {
                catalog.SetPrefabOverride(s_people[i].Id, prefabs[i]);
            }
            for (var i = 0; i < s_residents.Length; i++)
            {
                catalog.SetPrefabOverride(s_residents[i].Id, residents[i]);
            }
            EditorUtility.SetDirty(catalog);
        }

        private static VisualCatalog Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<VisualCatalog>(CatalogPath);
            return catalog != null ? catalog : throw new InvalidOperationException($"No catalog at {CatalogPath}.");
        }

        private static Animator Suit(Transform parent, string person, string file, string name, Shader toon,
            bool isPlayer = true)
        {
            var path = ModelPath(person, file);
            var folder = $"{Root}{person}/Built/";
            var model = Load(path);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            item.name = name;
            Paint(item, toon, folder);
            var animator = item.TryGetComponent<Animator>(out var found) ? found : item.AddComponent<Animator>();
            animator.runtimeAnimatorController = Controller(path, folder + name, item.transform, isPlayer);
            animator.applyRootMotion = false;
            return animator;
        }

        private static AnimatorController Controller(string modelPath, string asset, Transform body, bool isPlayer)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(asset + ".controller");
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
                // The people of the station walk at one speed, that of their clip.
                if (isPlayer && (clip.name == "Walk" || clip.name == "Run"))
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

            foreach (var path in Directory.GetFiles(Tools, "TOL-*.glb"))
            {
                var tool = (GameObject)PrefabUtility.InstantiatePrefab(Load(path.Replace('\\', '/')), socket);
                tool.name = Path.GetFileNameWithoutExtension(path);
                tool.transform.localPosition = Vector3.zero;
                tool.transform.localRotation = Quaternion.identity;
                tool.transform.localScale = Vector3.one;
                Paint(tool, toon, Shared);
            }
        }

        // Swaps the unlit materials of the file for the game's toon shader; the see-through glass stays.
        private static void Paint(GameObject model, Shader toon, string folder)
        {
            // Parts share materials; one asset each, or a second create would pull the first from under them.
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterials = renderer.sharedMaterials.Select(source =>
                {
                    if (s_painted.TryGetValue(source, out var cached))
                    {
                        return cached;
                    }

                    if (source.name.StartsWith("Glass"))
                    {
                        return Save(new Material(Find("Novent/Character Glass")), source, folder + model.name);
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
                    return Save(material, source, folder + model.name);
                }).ToArray();
            }
        }

        private static Material Save(Material material, Material source, string asset)
        {
            AssetDatabase.CreateAsset(material, $"{asset}_{source.name}.mat");
            s_painted.Add(source, material);
            return material;
        }

        private static Material Faint(string name, Shader shader, CompareFunction depth, CompareFunction stencil)
        {
            var material = new Material(shader);
            material.SetFloat("_DepthTest", (float)depth);
            material.SetFloat("_StencilTest", (float)stencil);
            AssetDatabase.CreateAsset(material, Shared + name + ".mat");
            return material;
        }

        private static void BuildScene(GameObject[] prefabs)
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

            // One character in each part: behind a wall, before a wall, flying with a tool, walking.
            var bodies = new[] { "Hidden", "Front", "Flyer", "Walker" }.Select((name, i) =>
            {
                var item = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]);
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
            AssetDatabase.CreateAsset(wall, Shared + "TrialWall.mat");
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
