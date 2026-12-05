using UnityEditor;
using UnityEngine;
using SandboxUranus.Core;
using SandboxUranus.Runtime;
using SandboxUranus.UI;
using SandboxUranus.View;

namespace SandboxUranus.EditorTools
{
    /// <summary>
    /// Проверка целостности SampleScene: камеры, мусорные корни, состав трёх пресетов,
    /// инстансный рендер частиц и привязки UI. Меню: SandBox -> Validate Scene.
    /// </summary>
    public static class SandboxValidator
    {
        private static int errors;
        private static int warnings;

        [MenuItem("SandBox/Validate Scene")]
        public static void Validate()
        {
            errors = 0;
            warnings = 0;

            Camera[] cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            if (cameras.Length != 1)
            {
                Fail("В сцене " + cameras.Length + " камер(ы), ожидается 1 (Main Camera без импортированных камер из FBX).");
            }

            foreach (string junk in new[] { "1", "Cube", "Global Volume (1)" })
            {
                if (GameObject.Find(junk) != null)
                {
                    Fail("В корне остался объект '" + junk + "' (импорт/примитив/дубль).");
                }
            }

            Transform presets = Find("Simulation/Scene Presets");
            if (presets == null)
            {
                Fail("Не найден 'Simulation/Scene Presets'.");
                Report();
                return;
            }

            if (presets.childCount != 3)
            {
                Fail("Пресетов " + presets.childCount + ", ожидается 3.");
            }

            CheckScene1(presets);
            CheckScene2(presets);
            CheckScene3(presets);
            CheckParticles();
            CheckUi();

            Report();
        }

        private static void CheckScene1(Transform presets)
        {
            Transform scene = presets.Find("Scene 1 - Concrete");
            if (scene == null) { Fail("Нет 'Scene 1 - Concrete'."); return; }

            int attenuators = Count<AttenuatorObject>(scene);
            if (attenuators < 4) Fail("Сцена 1: бетонных блоков " + attenuators + ", ожидается >= 4.");
            if (Count<DosimeterObject>(scene) < 4) Fail("Сцена 1: нет demo-дозиметров.");
            if (scene.Find("Deck") == null) Fail("Сцена 1: нет Deck (пола).");
            if (scene.GetComponent<PresetSceneInfo>() == null) Fail("Сцена 1: нет PresetSceneInfo.");
        }

        private static void CheckScene2(Transform presets)
        {
            Transform scene = presets.Find("Scene 2 - Mirror and Magnet");
            if (scene == null) { Fail("Нет 'Scene 2 - Mirror and Magnet'."); return; }

            int magnets = Count<MagnetObject>(scene);
            if (magnets < 3) Fail("Сцена 2: магнитов " + magnets + ", по ТЗ нужно >= 3.");

            int shields = Count<ShieldObject>(scene);
            if (shields < 9) Fail("Сцена 2: Shield-стен " + shields + ", для закрытой коробки нужно >= 9.");

            if (Count<MirrorObject>(scene) < 1) Fail("Сцена 2: нет зеркала.");
            if (FindChild(scene, "Box dose") == null) Fail("Сцена 2: нет дозиметра 'Box dose' внутри коробки.");
            if (scene.Find("Deck") == null) Fail("Сцена 2: нет Deck (пола).");

            int active = 0;
            int off = 0;
            foreach (MagnetObject magnet in scene.GetComponentsInChildren<MagnetObject>(true))
            {
                if (magnet.MagnetStrength > 0.01f) active++;
                else off++;
            }
            if (active < 1) Fail("Сцена 2: ни один магнит не включён.");
            if (off < 1) Fail("Сцена 2: все магниты включены — по ТЗ в стартовом пресете влияет только один.");

            if (scene.GetComponent<PresetSceneInfo>() == null) Fail("Сцена 2: нет PresetSceneInfo.");
        }

        private static void CheckScene3(Transform presets)
        {
            Transform scene = presets.Find("Scene 3 - Secondary Emission");
            if (scene == null) { Fail("Нет 'Scene 3 - Secondary Emission'."); return; }

            if (Count<ModeratorObject>(scene) < 1) Fail("Сцена 3: нет газового замедлителя.");
            if (Count<SecondaryEmitterObject>(scene) < 1) Fail("Сцена 3: нет графитового стержня.");
            if (Count<DosimeterObject>(scene) < 6) Fail("Сцена 3: меньше 6 дозиметров кольца.");
            if (scene.Find("Deck") == null) Fail("Сцена 3: нет Deck (пола).");
            if (scene.GetComponent<PresetSceneInfo>() == null) Fail("Сцена 3: нет PresetSceneInfo.");
        }

        private static void CheckParticles()
        {
            Transform root = Find("Simulation/Particle Instancing");
            if (root == null) { Fail("Нет 'Simulation/Particle Instancing'."); return; }

            ParticleInstancedRenderer renderer = root.GetComponent<ParticleInstancedRenderer>();
            if (renderer == null) { Fail("Нет ParticleInstancedRenderer."); return; }

            SerializedObject so = new SerializedObject(renderer);
            if (so.FindProperty("particleMesh").objectReferenceValue == null)
            {
                Fail("ParticleInstancedRenderer: не назначен particleMesh.");
            }
            if (so.FindProperty("particleMaterial").objectReferenceValue == null)
            {
                Fail("ParticleInstancedRenderer: не назначен particleMaterial.");
            }
        }

        private static void CheckUi()
        {
            Transform canvas = Find("Canvas");
            if (canvas == null) { Warn("Нет Canvas — UI отключён, симуляция должна работать."); return; }

            UIManager ui = canvas.GetComponent<UIManager>();
            if (ui == null) { Fail("На Canvas нет UIManager."); return; }

            SerializedObject so = new SerializedObject(ui);
            if (so.FindProperty("simulation").objectReferenceValue == null)
            {
                Fail("UIManager: не назначен SimulationRuntime.");
            }

            SerializedProperty buttons = so.FindProperty("sceneButtons");
            if (buttons == null || buttons.arraySize != 3)
            {
                Fail("UIManager: кнопок сцен " + (buttons != null ? buttons.arraySize : 0) + ", ожидается 3.");
            }
        }

        private static int Count<T>(Transform root) where T : Component
        {
            return root.GetComponentsInChildren<T>(true).Length;
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            return null;
        }

        private static Transform Find(string path)
        {
            GameObject go = GameObject.Find(path);
            return go != null ? go.transform : null;
        }

        private static void Fail(string message)
        {
            errors++;
            Debug.LogError("[SandboxValidator] " + message);
        }

        private static void Warn(string message)
        {
            warnings++;
            Debug.LogWarning("[SandboxValidator] " + message);
        }

        private static void Report()
        {
            string summary = "[SandboxValidator] Проверка завершена: ошибок " + errors + ", предупреждений " + warnings + ".";
            if (errors > 0)
            {
                Debug.LogError(summary);
            }
            else
            {
                Debug.Log(summary);
            }
        }
    }
}
