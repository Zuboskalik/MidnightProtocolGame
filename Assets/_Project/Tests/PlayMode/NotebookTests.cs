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
    public sealed class NotebookTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private Keyboard keyboard;
        private Scene scene;
        private bool loadedForTest;
        private bool hadPreference;
        private int previousPreference;
        private TestInputFocus inputFocus;

        [UnityTest]
        public IEnumerator TabRaisesNotebookAndEscapeSwitchesToReadableFontWithoutPausing()
        {
            var key = NotebookController.ReadableFontPreference;
            hadPreference = PlayerPrefs.HasKey(key);
            previousPreference = PlayerPrefs.GetInt(key);
            inputFocus = new TestInputFocus();
            scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                PlayerPrefs.DeleteKey(key);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                    ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
                scene = SceneManager.GetSceneByPath(ScenePath);
                loadedForTest = true;
            }

            keyboard = InputSystem.AddDevice<Keyboard>();
            var player = scene.GetRootGameObjects().Single(go => go.GetComponent<NotebookController>() != null);
            var notebook = player.GetComponent<NotebookController>();
            var movement = player.GetComponent<FirstPersonController>();
            var leftHand = player.transform.Find("FirstPersonCamera/LeftHandAnchor");
            var spread = player.transform.Find("NotebookCanvas/Spread");
            var left = spread.Find("LeftPage/Rules").GetComponent<Text>();
            var right = spread.Find("RightPage/Rules").GetComponent<Text>();
            var closing = spread.Find("RightPage/ClosingChecklist").GetComponent<Text>();
            var greybox = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            var menu = greybox.Find("Shift/SessionMenu/Overlay");
            var settings = menu.Find("Settings");
            var fontToggle = settings.Find("Font/Control").GetComponent<Button>();
            yield return null;

            var originalMode = notebook.ReadableFont;
            var speed = movement.MovementSpeed;
            var timeScale = Time.timeScale;
            var time = Time.time;
            Assert.That(leftHand.gameObject.activeSelf, Is.False);
            Assert.That(spread.gameObject.activeSelf, Is.False);
            Assert.That(closing.enabled, Is.False);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab, Key.LeftShift));
            yield return null;
            yield return null;
            Assert.That(keyboard.leftShiftKey.isPressed, Is.True);
            Assert.That(notebook.IsOpen, Is.True);
            Assert.That(movement.MovementSpeed, Is.EqualTo(speed * 0.5f).Within(0.001f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(0.33f);
            Assert.That(notebook.Lift, Is.EqualTo(1f));
            Assert.That(leftHand.Find("SM_Notebook").gameObject.activeInHierarchy, Is.True);
            Assert.That(spread.gameObject.activeInHierarchy, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(timeScale));
            Assert.That(Time.time, Is.GreaterThan(time));

            yield return Press(Key.Escape);
            Assert.That(menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            menu.Find("Actions/OpenSettings").GetComponent<Button>().onClick.Invoke();
            Assert.That(settings.gameObject.activeInHierarchy, Is.True);
            if (originalMode)
            {
                fontToggle.onClick.Invoke();
                yield return null;
            }

            CheckPage(left, right, closing);
            Assert.That(left.font.name, Does.Contain("Caveat"));
            Assert.That(left.text, Does.Contain("НЕ ОБОРАЧИВАЙСЯ"));
            var handwritten = left.font;

            fontToggle.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(notebook.ReadableFont, Is.True);
            Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(1));
            Assert.That(left.font, Is.Not.SameAs(handwritten));
            Assert.That(left.text, Does.Contain("непробитые товары"));
            Assert.That(new[] { left.fontSize, right.fontSize, closing.fontSize }, Has.All.GreaterThanOrEqualTo(28));
            CheckPage(left, right, closing);

            if (!originalMode)
                fontToggle.onClick.Invoke();
            settings.Find("Back").GetComponent<Button>().onClick.Invoke();
            yield return Press(Key.Escape);
            Assert.That(menu.gameObject.activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(timeScale));
            yield return Press(Key.Tab);
            Assert.That(notebook.IsOpen, Is.False);
            yield return new WaitForSecondsRealtime(0.33f);
            Assert.That(notebook.Lift, Is.Zero);
            Assert.That(leftHand.gameObject.activeSelf, Is.False);
            Assert.That(spread.gameObject.activeSelf, Is.False);
            Assert.That(movement.MovementSpeed, Is.EqualTo(speed).Within(0.001f));
        }

        private static void CheckPage(Text left, Text right, Text closing)
        {
            Canvas.ForceUpdateCanvases();
            Assert.That(left.text, Does.Contain("R-01").And.Contain("R-02").And.Contain("R-03"));
            Assert.That(right.text, Does.Contain("R-04").And.Contain("R-05"));
            Assert.That(closing.text, Does.StartWith("Закрытие смены").And.Contain("засов"));
            foreach (var label in new[] { left, right, closing })
            {
                Assert.That(label.font.HasCharacter('Щ'), Is.True, label.font.name);
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1f),
                    label.transform.parent.name + "/" + label.name);
            }
        }

        private IEnumerator Press(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            inputFocus?.Dispose();
            if (hadPreference)
                PlayerPrefs.SetInt(NotebookController.ReadableFontPreference, previousPreference);
            else
                PlayerPrefs.DeleteKey(NotebookController.ReadableFontPreference);
            PlayerPrefs.Save();
            if (loadedForTest && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
#endif
