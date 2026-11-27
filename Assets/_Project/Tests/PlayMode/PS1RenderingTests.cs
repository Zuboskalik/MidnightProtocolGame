#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MidnightProtocol.Rendering;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MidnightProtocol.Tests
{
    public sealed class PS1RenderingTests
    {
        private const string StorePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private Scene loaded;

        [UnityTest]
        public IEnumerator StoreRendersPointFiltered15BitWorldBelowNativeUi()
        {
            if (!SystemInfo.supportsAsyncGPUReadback)
                Assert.Ignore("На этом устройстве недоступно чтение результата GPU.");

            var scene = SceneManager.GetSceneByPath(StorePath);
            if (!scene.isLoaded)
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                    StorePath, new LoadSceneParameters(LoadSceneMode.Additive));
                scene = loaded = SceneManager.GetSceneByPath(StorePath);
            }

            var player = scene.GetRootGameObjects().Single(root => root.GetComponentInChildren<PS1CameraOutput>() != null);
            var world = player.transform.Find("FirstPersonCamera").GetComponent<Camera>();
            var target = world.targetTexture;
            Assert.That(target, Is.Not.Null);
            Assert.That(target.width, Is.EqualTo(480));
            Assert.That(target.height, Is.EqualTo(270));
            Assert.That(target.antiAliasing, Is.EqualTo(1));
            Assert.That(target.filterMode, Is.EqualTo(FilterMode.Point));
            var image = player.transform.Find("PS1WorldCanvas/WorldPicture").GetComponent<RawImage>();
            Assert.That(image.texture, Is.SameAs(target));
            Assert.That(image.canvas.sortingOrder, Is.LessThan(player.transform.Find("NotebookCanvas")
                .GetComponent<Canvas>().sortingOrder));
            var notebook = player.transform.Find("FirstPersonCamera/LeftHandAnchor")
                .GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(notebook.Length, Is.GreaterThan(0));
            Assert.That(notebook.SelectMany(mesh => mesh.sharedMaterials)
                .All(material => material.GetFloat("_PsxJitterMask") == 0f), Is.True);
            var store = scene.GetRootGameObjects().Single(root => root.name == "Greybox").transform;
            foreach (var path in new[] { "Storage/StandardMop", "Storage/RedMop", "SalesFloor/ShelfRow01/Module01" })
                Assert.That(store.Find(path).GetComponentInChildren<MeshRenderer>().bounds.size.y,
                    Is.GreaterThan(1f), path);

            yield return new WaitForSecondsRealtime(0.35f);
            var readback = AsyncGPUReadback.Request(target, 0, TextureFormat.RGBA32);
            yield return new WaitUntil(() => readback.done);
            Assert.That(readback.hasError, Is.False);

            var colors = new HashSet<Color32>();
            var paletteSamples = 0;
            var pixels = readback.GetData<Color32>();
            foreach (var pixel in pixels)
            {
                colors.Add(pixel);
                if (IsPaletteChannel(pixel.r) && IsPaletteChannel(pixel.g) && IsPaletteChannel(pixel.b))
                    paletteSamples++;
            }

            Assert.That(colors.Count, Is.GreaterThan(15));
            Assert.That(paletteSamples, Is.GreaterThan(pixels.Length * 0.99f));
        }

        private static bool IsPaletteChannel(byte channel) =>
            Mathf.Abs(channel - Mathf.Round(channel * (31f / 255f)) * (255f / 31f)) <= 1.1f;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (loaded.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loaded);
        }
    }
}
#endif
