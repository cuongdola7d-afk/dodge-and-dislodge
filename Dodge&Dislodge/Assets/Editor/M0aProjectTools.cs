using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M0a;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DodgeDislodge.Editor
{
    public static class M0aProjectTools
    {
        public const string ScenePath = "Assets/Scenes/M0aNetworkSpike.unity";
        private const string Root = "Assets/M0a";
        private const string PrefabPath = Root + "/M0aPlayer.prefab";

        [MenuItem("Dodge & Dislodge/M0a/Open test scene")]
        public static void OpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) Generate();
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Dodge & Dislodge/M0a/Generate missing test assets")]
        public static void Generate()
        {
            if (File.Exists(ScenePath)) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            var floorMaterial = MaterialAsset("Court", new Color(0.16f, 0.26f, 0.31f));
            var lineMaterial = MaterialAsset("Lines", new Color(0.88f, 0.91f, 0.85f));
            var leftMaterial = MaterialAsset("LeftBlue", new Color(0.1f, 0.62f, 1f));
            var rightMaterial = MaterialAsset("RightOrange", new Color(1f, 0.42f, 0.13f));

            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "M0aPlayer";
            // Movement in this spike uses a fixed floor height and radius-aware clamping, not shared physics.
            UnityEngine.Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            var networkObject = player.AddComponent<NetworkObject>();
            var serializedObject = new SerializedObject(networkObject);
            serializedObject.FindProperty("Ownership").intValue = (int)NetworkObject.OwnershipStatus.None;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            networkObject.DontDestroyWithOwner = false;
            var networkTransform = player.AddComponent<NetworkTransform>();
            networkTransform.Interpolate = true;
            networkTransform.PositionThreshold = 0.01f;
            networkTransform.RotAngleThreshold = 1f;
            networkTransform.SyncScaleX = networkTransform.SyncScaleY = networkTransform.SyncScaleZ = false;
            var capsule = player.AddComponent<M0aCapsule>();
            var capsuleData = new SerializedObject(capsule);
            capsuleData.FindProperty("body").objectReferenceValue = player.GetComponent<Renderer>();
            capsuleData.FindProperty("leftMaterial").objectReferenceValue = leftMaterial;
            capsuleData.FindProperty("rightMaterial").objectReferenceValue = rightMaterial;
            capsuleData.ApplyModifiedPropertiesWithoutUndo();
            player.GetComponent<Renderer>().sharedMaterial = leftMaterial;
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
            UnityEngine.Object.DestroyImmediate(player);
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            // NGO assigns its prefab hash during OnValidate after the prefab has a persistent GlobalObjectId.
            EditorUtility.SetDirty(prefab.GetComponent<NetworkObject>());
            PrefabUtility.SavePrefabAsset(prefab);

            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(Root + "/NetworkPrefabs.asset");
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                list.Add(new NetworkPrefab { Prefab = prefab });
                AssetDatabase.CreateAsset(list, Root + "/NetworkPrefabs.asset");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.65f, 0.65f, 0.65f);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(M0aArenaView));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0, 20, -11.55f), Quaternion.Euler(60, 0, 0));
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.09f, 0.12f);
            var light = new GameObject("Directional Light", typeof(Light));
            light.GetComponent<Light>().type = LightType.Directional;
            light.GetComponent<Light>().intensity = 1.5f;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);

            Block("Court 20 x 12 m", new Vector3(0, -0.15f, 0), new Vector3(20, 0.3f, 12), floorMaterial);
            Block("Center line", new Vector3(0, 0.012f, 0), new Vector3(0.07f, 0.02f, 12), lineMaterial);
            Block("North boundary", new Vector3(0, 0.012f, 5.95f), new Vector3(20, 0.02f, 0.1f), lineMaterial);
            Block("South boundary", new Vector3(0, 0.012f, -5.95f), new Vector3(20, 0.02f, 0.1f), lineMaterial);
            Block("West boundary", new Vector3(-9.95f, 0.012f, 0), new Vector3(0.1f, 0.02f, 12), lineMaterial);
            Block("East boundary", new Vector3(9.95f, 0.012f, 0), new Vector3(0.1f, 0.02f, 12), lineMaterial);
            var preview = new GameObject("Offline preview - hidden while connected");
            Preview("Left preview", -5, leftMaterial, preview.transform);
            Preview("Right preview", 5, rightMaterial, preview.transform);

            var managerObject = new GameObject("M0a Network & Session", typeof(NetworkManager), typeof(UnityTransport));
            var manager = managerObject.GetComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = managerObject.GetComponent<UnityTransport>(),
                NetworkTopology = NetworkTopologyTypes.DistributedAuthority,
                AutoSpawnPlayerPrefabClientSide = true,
                PlayerPrefab = prefab, EnableSceneManagement = true, TickRate = 30
            };
            manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);
            var controller = managerObject.AddComponent<M0aSessionController>();
            var controllerData = new SerializedObject(controller);
            controllerData.FindProperty("previewCapsules").objectReferenceValue = preview;
            controllerData.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("[M0a] Generated scene, capsule prefab and materials.");
        }

        private static Material MaterialAsset(string name, Color color)
        {
            var path = Root + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new BuildFailedException("URP Lit shader is missing.");
            material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Block(string name, Vector3 position, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void Preview(string name, float x, Material material, Transform parent)
        {
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = name;
            capsule.transform.SetParent(parent);
            capsule.transform.position = new Vector3(x, 1, 0);
            capsule.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(capsule.GetComponent<CapsuleCollider>());
        }

        [MenuItem("Dodge & Dislodge/M0a/Validate test assets")]
        public static void Validate()
        {
            if (!File.Exists(ScenePath)) throw new BuildFailedException("M0a scene is missing.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Require(prefab != null && prefab.GetComponent<M0aCapsule>() != null, "Capsule prefab missing.");
            Require(prefab.GetComponent<NetworkTransform>() != null, "Capsule needs NetworkTransform.");
            var obj = new SerializedObject(prefab.GetComponent<NetworkObject>());
            Require(obj.FindProperty("GlobalObjectIdHash").longValue != 0, "Network prefab hash is missing. Reimport the prefab before building.");
            Require(obj.FindProperty("Ownership").intValue == 0, "Player ownership must be None.");
            Require(!prefab.GetComponent<NetworkObject>().DontDestroyWithOwner, "Player must despawn with its owner.");
            var loaded = EditorSceneManager.GetSceneByPath(ScenePath);
            var wasLoaded = loaded.isLoaded;
            if (!wasLoaded) loaded = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var manager = loaded.GetRootGameObjects().Select(x => x.GetComponent<NetworkManager>()).FirstOrDefault(x => x != null);
                Require(manager != null, "Scene needs NetworkManager.");
                Require(manager.GetComponent<M0aSessionController>() != null, "Session UI missing.");
                Require(manager.NetworkConfig.NetworkTopology == NetworkTopologyTypes.DistributedAuthority, "Scene must use DA.");
                Require(manager.NetworkConfig.NetworkTransport is UnityTransport, "Scene needs UnityTransport.");
                Require(manager.NetworkConfig.PlayerPrefab == prefab && manager.NetworkConfig.AutoSpawnPlayerPrefabClientSide, "DA player spawn configuration invalid.");
                Require(manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Any(x => x != null && x.PrefabList != null && x.PrefabList.Any(p => p.Prefab == prefab)), "Player must be registered for late joins.");
            }
            finally { if (!wasLoaded) EditorSceneManager.CloseScene(loaded, true); }
            Debug.Log("[M0a] Asset validation passed.");
        }

        [MenuItem("Dodge & Dislodge/M0a/Build Windows test")]
        public static void BuildWindows()
        {
            Generate();
            Validate();
            Directory.CreateDirectory("Builds/M0aWindows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/M0aWindows/DodgeDislodge.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"M0a Windows build: {report.summary.result}, errors={report.summary.totalErrors}");
            Debug.Log($"[M0a] Windows build passed: {report.summary.outputPath}");
        }

        // Command line entry point: -executeMethod DodgeDislodge.Editor.M0aProjectTools.ValidateAndBuild
        public static void ValidateAndBuild()
        {
            BuildWindows();
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new BuildFailedException(message);
        }
    }
}
