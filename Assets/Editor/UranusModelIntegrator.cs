using System.Collections.Generic;
using SandboxUranus.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SandboxUranus.EditorTools
{
    /// <summary>
    /// Интеграция моделей команды: материалы из текстур, пересборка префабов
    /// на FBX из Assets/Models/Uranus, привязка Shell/Rod, коллайдеры и сцены.
    /// Меню: SandBox -> Integrate Uranus Models.
    /// </summary>
    public static class UranusModelIntegrator
    {
        private const string ModelRoot = "Assets/Models/Uranus/FBX/";
        private const string TexRoot = "Assets/Models/Uranus/Textures/";
        private const string MatRoot = "Assets/Materials/Uranus/";
        private const string PrefabRoot = "Assets/Prefabs/";

        private static Dictionary<string, Material> materials;

        [MenuItem("SandBox/Integrate Uranus Models")]
        public static void Integrate()
        {
            EnsureFolder("Assets/Materials", "Uranus");
            materials = BuildMaterials();

            Rebuild("ConcreteBlock", "SM_Block_Concrete", ConfigureBlock);
            Rebuild("ConcreteWall", "SM_Wall_Shield", ConfigureWall);
            Rebuild("Deck", "SM_Deck_Floor", ConfigureDeck);
            Rebuild("Dosimeter", "SM_Dosimeter_Ball", ConfigureDosimeter);
            Rebuild("Emitter", "SM_Emitter_Reactor", ConfigureEmitter);
            Rebuild("GasModerator", "SM_Moderator_GasChamber", ConfigureModerator);
            Rebuild("GraphiteRod", "SM_GraphiteRod", ConfigureGraphite);
            Rebuild("Magnet", "SM_Magnet_Horseshoe", ConfigureMagnet);
            Rebuild("Mirror", "SM_Mirror_Panel", ConfigureMirror);

            AssetDatabase.SaveAssets();
            UpdateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[UranusModelIntegrator] Готово: префабы пересобраны, сцены обновлены.");
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            return new Dictionary<string, Material>
            {
                { "M_Concrete", Mat("M_Concrete", "T_Concrete", 0f, 0.2f, Color.white) },
                { "M_ConcreteGrid", Mat("M_ConcreteGrid", "T_ConcreteGrid", 0f, 0.25f, Color.white) },
                { "M_DeckGrid", Mat("M_DeckGrid", "T_DeckGrid", 0.2f, 0.3f, Color.white) },
                { "M_DosimeterShell", Mat("M_DosimeterShell", "T_DosimeterShell", 0.5f, 0.5f, Color.white) },
                { "M_EmitterShell", Mat("M_EmitterShell", "T_EmitterShell", 0.7f, 0.4f, Color.white) },
                { "M_Fallout", Mat("M_Fallout", "T_Fallout", 0f, 0.35f, Color.white, true) },
                { "M_Floor", Mat("M_Floor", "T_Floor", 0.1f, 0.3f, Color.white) },
                { "M_GasShell", Mat("M_GasShell", "T_GasShell", 0f, 0.1f, new Color(1f, 1f, 1f, 0.22f), false, true) },
                { "M_Graphite", Mat("M_Graphite", "T_Graphite", 0.2f, 0.25f, Color.white) },
                { "M_Lead", Mat("M_Lead", "T_Lead", 0.7f, 0.4f, Color.white) },
                { "M_MagnetNorth", Mat("M_MagnetNorth", "T_MagnetNorth", 0.3f, 0.45f, Color.white) },
                { "M_MagnetSouth", Mat("M_MagnetSouth", "T_MagnetSouth", 0.3f, 0.45f, Color.white) },
                { "M_Mirror", Mat("M_Mirror", "T_Mirror", 1f, 0.9f, Color.white) },
                { "M_Steel", Mat("M_Steel", "T_Steel", 0.9f, 0.35f, Color.white) },
                { "M_Warning", Mat("M_Warning", "T_Warning", 0.2f, 0.4f, Color.white, true) },
            };
        }

        private static Material Mat(string name, string texture, float metallic, float smoothness,
            Color color, bool emission = false, bool transparent = false)
        {
            string path = MatRoot + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexRoot + texture + ".png");
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.white * 2.5f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", null);
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = -1;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Rebuild(string prefabName, string modelName, System.Action<GameObject, GameObject> configure)
        {
            string prefabPath = PrefabRoot + prefabName + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                Debug.LogError("[UranusModelIntegrator] Не найден префаб " + prefabPath);
                return;
            }

            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            }

            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + modelName + ".fbx");
            if (modelPrefab == null)
            {
                Debug.LogError("[UranusModelIntegrator] Не найдена модель " + modelName);
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;

            AssignMaterials(model);
            RemoveColliders(model);
            configure(root, model);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[UranusModelIntegrator] " + prefabName + " -> " + modelName);
        }

        private static void AssignMaterials(GameObject model)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null)
                    {
                        continue;
                    }
                    Material shared;
                    if (materials.TryGetValue(mat.name, out shared))
                    {
                        mats[i] = shared;
                    }
                    else
                    {
                        Debug.LogWarning("[UranusModelIntegrator] Нет материала " + mat.name + " у " + renderer.name);
                    }
                }
                renderer.sharedMaterials = mats;
            }
        }

        private static void RemoveColliders(GameObject model)
        {
            foreach (var collider in model.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static void SetBox(GameObject root, Vector3 size, Vector3 center)
        {
            var box = root.GetComponent<BoxCollider>();
            if (box == null)
            {
                box = root.AddComponent<BoxCollider>();
            }
            box.size = size;
            box.center = center;
        }

        private static void SetSphere(GameObject root, float radius)
        {
            var sphere = root.GetComponent<SphereCollider>();
            if (sphere == null)
            {
                sphere = root.AddComponent<SphereCollider>();
            }
            sphere.radius = radius;
            sphere.center = Vector3.zero;
        }

        private static void SetCapsule(GameObject root, float radius, float height)
        {
            var capsule = root.GetComponent<CapsuleCollider>();
            if (capsule == null)
            {
                capsule = root.AddComponent<CapsuleCollider>();
            }
            capsule.radius = radius;
            capsule.height = height;
            capsule.center = Vector3.zero;
            capsule.direction = 1;
        }

        private static void SetRendererField(Component component, string field, Renderer renderer)
        {
            if (component == null)
            {
                return;
            }
            var so = new SerializedObject(component);
            var property = so.FindProperty(field);
            if (property != null)
            {
                property.objectReferenceValue = renderer;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Transform FindDeep(GameObject root, string name)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == name)
                {
                    return transform;
                }
            }
            return null;
        }

        private static void ConfigureBlock(GameObject root, GameObject model)
        {
            SetBox(root, Vector3.one, Vector3.zero);
        }

        private static void ConfigureWall(GameObject root, GameObject model)
        {
            SetBox(root, Vector3.one, Vector3.zero);
        }

        private static void ConfigureDeck(GameObject root, GameObject model)
        {
            SetBox(root, new Vector3(18f, 0.3f, 24f), new Vector3(0f, -0.15f, 0f));
        }

        private static void ConfigureDosimeter(GameObject root, GameObject model)
        {
            SetSphere(root, 0.5f);
            var shell = FindDeep(model, "Shell");
            SetRendererField(root.GetComponent<DosimeterObject>(), "shellRenderer",
                shell != null ? shell.GetComponent<Renderer>() : null);
        }

        private static void ConfigureEmitter(GameObject root, GameObject model)
        {
            SetBox(root, new Vector3(1.2f, 1.6f, 1.2f), new Vector3(0f, 0.8f, 0f));
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 1.2f, 0.4f);
            muzzle.transform.localRotation = Quaternion.identity;
        }

        private static void ConfigureModerator(GameObject root, GameObject model)
        {
            SetSphere(root, 0.5f);
        }

        private static void ConfigureGraphite(GameObject root, GameObject model)
        {
            SetCapsule(root, 0.14f, 1.4f);
            var rod = FindDeep(model, "Rod");
            SetRendererField(root.GetComponent<SecondaryEmitterObject>(), "shellRenderer",
                rod != null ? rod.GetComponent<Renderer>() : null);
        }

        private static void ConfigureMagnet(GameObject root, GameObject model)
        {
            SetSphere(root, 0.5f);
        }

        private static void ConfigureMirror(GameObject root, GameObject model)
        {
            var mesh = root.GetComponent<MeshCollider>();
            if (mesh != null)
            {
                Object.DestroyImmediate(mesh, true);
            }
            var box = root.GetComponent<BoxCollider>();
            if (box == null)
            {
                box = root.AddComponent<BoxCollider>();
            }
            box.size = new Vector3(2f, 2f, 0.2f);
            box.center = Vector3.zero;
        }

        private static void UpdateScene()
        {
            var presets = GameObject.Find("Simulation/Scene Presets");
            if (presets == null)
            {
                Debug.LogError("[UranusModelIntegrator] Не найден 'Simulation/Scene Presets'.");
                return;
            }

            SetEmitter(presets.transform.Find("Scene 1 - Concrete"), new Vector3(0f, 0f, -9f), 0f);
            SetEmitter(presets.transform.Find("Scene 2 - Mirror and Magnet"), new Vector3(-6f, 0f, -2f), 90f);
            SetEmitter(presets.transform.Find("Scene 3 - Secondary Emission"), new Vector3(0f, 0f, -9f), 0f);

            foreach (var name in new[] { "Scene 1 - Concrete", "Scene 2 - Mirror and Magnet", "Scene 3 - Secondary Emission" })
            {
                var presetScene = presets.transform.Find(name);
                if (presetScene == null)
                {
                    continue;
                }
                var deck = presetScene.Find("Deck");
                if (deck != null)
                {
                    deck.localPosition = Vector3.zero;
                    deck.localScale = Vector3.one;
                }
            }

            var support = presets.transform.Find("Scene 3 - Secondary Emission/Graphite support");
            if (support != null)
            {
                Object.DestroyImmediate(support.gameObject);
            }

            SetParticleMesh();

            var scene = SceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        private static void SetEmitter(Transform scene, Vector3 position, float yaw)
        {
            if (scene == null)
            {
                return;
            }
            var emitter = scene.Find("Emitter");
            if (emitter == null)
            {
                return;
            }
            emitter.localPosition = position;
            emitter.localRotation = Quaternion.Euler(0f, yaw, 0f);
            emitter.localScale = Vector3.one;
        }

        private static void SetParticleMesh()
        {
            var host = GameObject.Find("Simulation/Particle Instancing");
            if (host == null)
            {
                return;
            }
            var renderer = host.GetComponent<ParticleInstancedRenderer>();
            if (renderer == null)
            {
                return;
            }

            Mesh mesh = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelRoot + "SM_Particle_Core.fbx"))
            {
                var candidate = asset as Mesh;
                if (candidate != null && candidate.name == "Particle")
                {
                    mesh = candidate;
                    break;
                }
            }
            if (mesh == null)
            {
                Debug.LogWarning("[UranusModelIntegrator] Не найден меш Particle.");
                return;
            }

            var so = new SerializedObject(renderer);
            var meshProperty = so.FindProperty("particleMesh");
            if (meshProperty != null)
            {
                meshProperty.objectReferenceValue = mesh;
            }
            var materialProperty = so.FindProperty("particleMaterial");
            if (materialProperty != null && materials.ContainsKey("M_Fallout"))
            {
                materialProperty.objectReferenceValue = materials["M_Fallout"];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
