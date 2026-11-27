using System;
using System.Linq;
using MidnightProtocol.Rendering;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static MidnightProtocol.Editor.PlayerPrefabBuilder;
using static MidnightProtocol.Editor.SessionMenuLayout;

namespace MidnightProtocol.Editor
{
    internal static class PS1SetupBuilder
    {
        private const string RendererPath = "Assets/Settings/PS1_Renderer.asset";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string StorePath = "Assets/_Project/Scenes/Store_Shift01.unity";

        [CliCommand("mp.setup-ps1", "Настраивает рендер 480x270, материалы PS1 и дизеринг URP.",
            Effect = CommandEffect.Idempotent)]
        internal static object Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Настройка PS1 доступна в режиме редактирования.");

            var materialCount = PS1Materials.ConfigureModels();
            var renderer = ConfigureRenderer(PS1Materials.DitherMaterial());
            var rendererIndex = RegisterRenderer(renderer);
            ConfigurePlayer(rendererIndex);
            ConfigureStore();
            AssetDatabase.SaveAssets();
            return new { renderer = RendererPath, rendererIndex, materials = materialCount, width = PS1CameraOutput.Width,
                height = PS1CameraOutput.Height };
        }

        private static UniversalRendererData ConfigureRenderer(Material dither)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            renderer.renderingMode = RenderingMode.Forward;
            var feature = renderer.rendererFeatures.OfType<PS1_DitherPass>().SingleOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<PS1_DitherPass>();
                feature.name = "PS1 Dither Pass";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
            }

            feature.SetActive(true);
            Set(feature, p => SetReference(p, "material", dither));
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long fileId);
            Set(renderer, p =>
            {
                var map = p.FindProperty("m_RendererFeatureMap");
                map.arraySize = renderer.rendererFeatures.Count;
                map.GetArrayElementAtIndex(renderer.rendererFeatures.IndexOf(feature)).longValue = fileId;
            });
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            return renderer;
        }

        private static int RegisterRenderer(UniversalRendererData renderer)
        {
            var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            using var desktop = new SerializedObject(pc);
            using var handheld = new SerializedObject(mobile);
            var desktopList = desktop.FindProperty("m_RendererDataList");
            var handheldList = handheld.FindProperty("m_RendererDataList");
            var desktopIndex = FindSlot(desktopList, renderer);
            var handheldIndex = FindSlot(handheldList, renderer);
            var index = Math.Max(desktopIndex, handheldIndex);
            if (index < 0)
                index = Math.Max(desktopList.arraySize, handheldList.arraySize);

            BindRenderer(desktop, desktopList, index, renderer);
            BindRenderer(handheld, handheldList, index, renderer);
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = pc;
            return index;
        }

        private static int FindSlot(SerializedProperty list, UniversalRendererData renderer)
        {
            for (var index = 0; index < list.arraySize; index++)
                if (list.GetArrayElementAtIndex(index).objectReferenceValue == renderer)
                    return index;
            return -1;
        }

        private static void BindRenderer(SerializedObject pipeline, SerializedProperty list, int index,
            UniversalRendererData renderer)
        {
            if (index < list.arraySize && list.GetArrayElementAtIndex(index).objectReferenceValue != null &&
                list.GetArrayElementAtIndex(index).objectReferenceValue != renderer)
                throw new InvalidOperationException("Слот рендера PS1 занят другим рендерером.");

            if (list.arraySize <= index)
            {
                var oldSize = list.arraySize;
                list.arraySize = index + 1;
                for (var slot = oldSize; slot < index; slot++)
                    list.GetArrayElementAtIndex(slot).objectReferenceValue = null;
            }

            list.GetArrayElementAtIndex(index).objectReferenceValue = renderer;
            pipeline.FindProperty("m_RenderScale").floatValue = 1f;
            pipeline.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerVertex;
            pipeline.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePlayer(int rendererIndex)
        {
            var player = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                var world = player.transform.Find("FirstPersonCamera").GetComponent<Camera>();
                world.allowHDR = false;
                world.allowMSAA = false;
                world.allowDynamicResolution = false;
                world.depth = -1f;
                var cameraData = world.GetUniversalAdditionalCameraData();
                cameraData.SetRenderer(rendererIndex);
                cameraData.renderPostProcessing = false;
                cameraData.antialiasing = AntialiasingMode.None;
                cameraData.requiresColorOption = CameraOverrideOption.Off;
                cameraData.requiresDepthOption = CameraOverrideOption.Off;

                var display = Ensure<Camera>(Child(player.transform, "NativeDisplayCamera").gameObject);
                display.cullingMask = 0;
                display.clearFlags = CameraClearFlags.SolidColor;
                display.backgroundColor = Color.black;
                display.allowHDR = false;
                display.allowMSAA = false;
                display.depth = 0;
                display.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                display.enabled = false;

                var frame = Child(player.transform, "PS1WorldCanvas", rectTransform: true);
                EnsureCanvas(frame, -100);
                var pictureRect = Rect(frame, "WorldPicture", 0f, 0f, 1f, 1f);
                var picture = Ensure<RawImage>(pictureRect.gameObject);
                picture.raycastTarget = false;
                picture.enabled = false;

                Set(Ensure<PS1CameraOutput>(world.gameObject), p =>
                {
                    SetReference(p, "displayCamera", display);
                    SetReference(p, "picture", picture);
                });
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPath, out var saved);
                if (!saved)
                    throw new InvalidOperationException($"Не удалось сохранить {PlayerPath}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        private static void ConfigureStore()
        {
            var store = SceneManager.GetSceneByPath(StorePath);
            if (!store.isLoaded)
                store = EditorSceneManager.OpenScene(StorePath, OpenSceneMode.Additive);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(store);
            try
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogDensity = 0.13f;
                RenderSettings.fogColor = new Color32(14, 17, 16, 255);
                RenderSettings.fogStartDistance = 6f;
                RenderSettings.fogEndDistance = 18f;

                var root = store.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
                PS1Materials.ConfigureStore(root);
                foreach (var lamp in root.Find("Lighting").GetComponentsInChildren<Light>())
                    lamp.color = new Color32(220, 228, 200, 255);
                EditorSceneManager.MarkSceneDirty(store);
                if (!EditorSceneManager.SaveScene(store))
                    throw new InvalidOperationException($"Не удалось сохранить {StorePath}.");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
            }
        }
    }
}
