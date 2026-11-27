#if UNITY_EDITOR
using System;
using UnityEngine.InputSystem;

namespace MidnightProtocol.Tests
{
    internal sealed class TestInputFocus : IDisposable
    {
        private readonly InputSettings settings = InputSystem.settings;
        private readonly InputSettings.EditorInputBehaviorInPlayMode editorInput;
        private readonly InputSettings.BackgroundBehavior background;

        public TestInputFocus()
        {
            editorInput = settings.editorInputBehaviorInPlayMode;
            background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        public void Dispose()
        {
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }
    }
}
#endif
