using UnityEngine;
using UnityEngine.UI;

namespace MidnightProtocol.Rendering
{
    [RequireComponent(typeof(Camera))]
    public sealed class PS1CameraOutput : MonoBehaviour
    {
        public const int Width = 480;
        public const int Height = 270;

        [SerializeField, RequiredReference] private Camera displayCamera;
        [SerializeField, RequiredReference] private RawImage picture;

        private Camera worldCamera;
        private RenderTexture target;

        private void OnEnable()
        {
            worldCamera = GetComponent<Camera>();
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                name = "PS1 World 480x270",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false
            };
            worldCamera.targetTexture = target;
            picture.texture = target;
            picture.enabled = true;
            displayCamera.enabled = true;
        }

        private void OnDisable()
        {
            picture.enabled = false;
            picture.texture = null;
            displayCamera.enabled = false;
            worldCamera.targetTexture = null;
            target.Release();
            Destroy(target);
        }
    }
}
