using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace IronPulse.Editor
{
    public static class IPGridSceneBuilder
    {
        public const string ScenePath = "Assets/IronPulse/Scenes/IronPulse_NeonGrid.unity";
        const string Folder = "Assets/IronPulse/NeonGrid";

        [MenuItem("Iron Pulse/Build Neon Grid")]
        public static void Build()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty)
                throw new System.InvalidOperationException("Save the active scene and stop Play Mode before regenerating the grid.");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/IronPulse","NeonGrid");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("IRON PULSE — Neon Grid");
            var game = root.AddComponent<IPGame>();
            game.Level = IPLevelKind.NeonGrid;
            var arena = root.AddComponent<IPGridArena>();
            arena.Decks = new GameObject[IPGridLayout.All.Length];
            var shared = new[]
            {
                Material("Floor", "666B74"), Material("Floor alternate", "5A6069"),
                Material("Wall", "444A55"), Material("Wall alternate", "424853"),
                Material("Panel joint", "808995"), Material("Distant graphite", "283443"),
                null, null
            };
            for (int i = 0; i < arena.Decks.Length; i++)
            {
                var layout = IPGridLayout.All[i];
                var materials = (Material[])shared.Clone();
                materials[IPGridMesh.Accent] = Material("Edge " + i, ColorUtility.ToHtmlStringRGB(layout.Accent), 530);
                materials[IPGridMesh.Signal] = Material("Signal " + i, ColorUtility.ToHtmlStringRGB(layout.Signal), 620);
                var visible = new IPGridMesh(); var collision = new IPGridMesh(1);
                visible.Deck(layout, collision);
                string id = "Deck " + (i + 1);
                var deck = Shape(root.transform, id + " — " + layout.Name, Mesh(id, visible), materials);
                deck.AddComponent<MeshCollider>().sharedMesh = Mesh(id + " collision", collision);
                arena.Decks[i] = deck;
            }
            shared[IPGridMesh.Accent] = Material("Horizon ice", "68C4EE", 370);
            shared[IPGridMesh.Signal] = Material("Horizon ember", "FF8564", 520);
            var skyline = new IPGridMesh(); skyline.Skyline();
            Shape(root.transform, "Horizon — relay and skyline", Mesh("Horizon", skyline), shared);
            var signal = new IPGridMesh(1); signal.SpawnRing();
            arena.SpawnSignal = Shape(root.transform, "Incoming enemy", Mesh("Spawn ring", signal),
                new[]{Material("Spawn warning","FFD784",1300)}).transform;
            arena.SpawnSignal.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var cameraObject = new GameObject("Arena overview");
            cameraObject.transform.SetParent(root.transform, false);
            arena.Overview = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = new Vector3(29,17,-37);
            cameraObject.transform.LookAt(new Vector3(-5.3f,3.8f,-2.8f));
            arena.Overview.fieldOfView = 48;
            IPGame.ConfigureCamera(arena.Overview);
            arena.Overview.GetComponent<HDAdditionalCameraData>().antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            Atmosphere(root.transform);
            arena.Show(0);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Unable to save the Neon Grid scene.");
            IPSceneBuilder.EnsureBuildScenes();
            Selection.activeGameObject = root;
            if (SceneView.lastActiveSceneView)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0,2,0), Quaternion.Euler(23,-34,0), 35);
            Debug.Log("IRON PULSE — four Neon Grid decks saved.");
        }

        static GameObject Shape(Transform root, string name, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go;
        }

        static Mesh Mesh(string name, IPGridMesh source)
        {
            string path = Folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh = new Mesh { name = name }; AssetDatabase.CreateAsset(mesh, path); }
            source.Write(mesh);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static Material Material(string name, string hex, float emission = 0)
        {
            string path = Folder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("HDRP/Lit")) { name = name, enableInstancing = true };
                AssetDatabase.CreateAsset(mat,path);
            }
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", .035f);
            mat.SetFloat("_Smoothness", emission > 0 ? .43f : .27f);
            mat.SetColor("_EmissiveColor", color.linear * emission);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void Atmosphere(Transform root)
        {
            var rig = new GameObject("Twilight lighting");
            rig.transform.SetParent(root,false);
            var volume = rig.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 100;
            string path = Folder + "/Grid atmosphere.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile,path); }
            volume.sharedProfile = profile;
            IPEnvironment.ConfigureVolume(profile);
            profile.TryGet<Exposure>(out var exposure); exposure.fixedExposure.Override(8.4f);
            profile.TryGet<GradientSky>(out var sky);
            sky.top.Override(new Color(.037f,.068f,.16f)); sky.middle.Override(new Color(.19f,.28f,.42f));
            sky.bottom.Override(new Color(.044f,.069f,.13f)); sky.gradientDiffusion.Override(1.05f); sky.exposure.Override(8.3f);
            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(.82f); bloom.intensity.Override(.23f);
            if (!profile.TryGet<Fog>(out var fog)) fog = profile.Add<Fog>(true);
            fog.enabled.Override(true); fog.colorMode.Override(FogColorMode.SkyColor);
            fog.meanFreePath.Override(150f); fog.baseHeight.Override(-9f); fog.maximumHeight.Override(23f);
            fog.enableVolumetricFog.Override(false);
            if (!profile.TryGet<MotionBlur>(out var blur)) blur = profile.Add<MotionBlur>(true);
            blur.intensity.Override(0);
            foreach (var item in profile.components)
            {
                if (!AssetDatabase.Contains(item)) AssetDatabase.AddObjectToAsset(item,profile);
                EditorUtility.SetDirty(item);
            }
            EditorUtility.SetDirty(profile);
            Light(rig.transform, "Key — west", new Vector3(39,53,0), new Color(1f,.93f,.86f), 5000,true);
            Light(rig.transform, "Fill — east", new Vector3(53,-119,0), new Color(.58f,.72f,.91f), 1050,false);
        }

        static void Light(Transform parent, string name, Vector3 angles, Color color, float lux, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false); go.transform.rotation = Quaternion.Euler(angles);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional; light.color = color; light.useColorTemperature = false;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            var hd = go.AddComponent<HDAdditionalLightData>();
            light.lightUnit = LightUnit.Lux; light.intensity = lux;
            hd.angularDiameter = 1.5f; hd.affectsVolumetric = false;
            hd.SetShadowResolution(2048);
        }
    }
}
