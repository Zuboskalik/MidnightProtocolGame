#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MidnightProtocol.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MidnightProtocol.Tests
{
    public sealed class PlayerInteractionTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private Scene scene;
        private bool loadedForTest;
        private Keyboard keyboard;
        private Mouse mouse;
        private TestInputFocus inputFocus;

        [UnityTest]
        public IEnumerator PlayerMovesAimsPicksUpAndDropsTheSceneMop()
        {
            scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                    ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
                scene = SceneManager.GetSceneByPath(ScenePath);
                loadedForTest = true;
            }

            inputFocus = new TestInputFocus();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            var player = scene.GetRootGameObjects().Single(go => go.GetComponent<FirstPersonController>() != null);
            var greybox = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            var spawn = greybox.Find("Checkout/PlayerSpawn");
            var standard = greybox.Find("Storage/StandardMop").GetComponent<PickupItem>();
            var red = greybox.Find("Storage/RedMop").GetComponent<PickupItem>();
            var controller = player.GetComponent<FirstPersonController>();
            var character = player.GetComponent<CharacterController>();
            var hand = player.transform.Find("FirstPersonCamera/RightHandAnchor");
            var inventory = player.GetComponent<HandInventory>();
            var prompt = player.GetComponentInChildren<Text>();
            var crosshair = player.GetComponentInChildren<Image>();
            yield return null;

            Assert.That(Vector3.Distance(player.transform.position, spawn.position), Is.LessThan(0.06f));
            Assert.That(crosshair.rectTransform.rect.size, Is.EqualTo(new Vector2(4f, 4f)));
            Assert.That(prompt.text, Is.Empty);

            var start = player.transform.position;
            var walkSpeed = controller.MovementSpeed;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
            yield return new WaitForSeconds(0.15f);
            Assert.That(player.transform.position.x, Is.LessThan(start.x - 0.15f));
            Assert.That(controller.MovementSpeed, Is.GreaterThan(walkSpeed));
            controller.SetNotebookOpen(true);
            Assert.That(controller.MovementSpeed, Is.EqualTo(walkSpeed * 0.5f).Within(0.001f));
            controller.SetNotebookOpen(false);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            var forward = player.transform.forward;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(75f, -80f) });
            yield return null;
            yield return null;
            Assert.That(Vector3.Angle(forward, player.transform.forward), Is.GreaterThan(5f));

            character.enabled = false;
            player.transform.SetPositionAndRotation(new Vector3(0.54f, 0f, 11.35f), Quaternion.Euler(0f, -8f, 0f));
            character.enabled = true;
            yield return null;
            Assert.That(prompt.text, Is.EqualTo("[E] Взять обычную швабру"));
            Assert.That(crosshair.rectTransform.rect.size, Is.EqualTo(new Vector2(6f, 6f)));

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            yield return null;
            Assert.That(inventory.HeldItem, Is.SameAs(standard));
            Assert.That(inventory.HeldItem.Kind, Is.EqualTo(HandItemKind.StandardMop));
            Assert.That(standard.transform.parent, Is.EqualTo(hand));
            Assert.That(standard.GetComponent<BoxCollider>().enabled, Is.False);
            var materialProperties = new MaterialPropertyBlock();
            var mopRenderer = standard.GetComponentInChildren<Renderer>();
            mopRenderer.GetPropertyBlock(materialProperties);
            Assert.That(materialProperties.GetFloat("_PsxJitterMask"), Is.Zero);
            Assert.That(inventory.TryPickUp(red), Is.False);
            Assert.That(prompt.text, Is.Empty);

            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
            yield return null;
            yield return null;
            Assert.That(inventory.HeldItem, Is.Null);
            Assert.That(standard.transform.parent, Is.Null);
            Assert.That(standard.GetComponent<BoxCollider>().enabled, Is.True);
            mopRenderer.GetPropertyBlock(materialProperties);
            Assert.That(materialProperties.GetFloat("_PsxJitterMask"), Is.EqualTo(1f));
            Assert.That(standard.GetComponent<Rigidbody>().isKinematic, Is.False);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            if (mouse != null)
                InputSystem.RemoveDevice(mouse);
            inputFocus?.Dispose();
            if (loadedForTest && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
#endif
