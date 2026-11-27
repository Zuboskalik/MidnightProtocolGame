using System.IO;
using UnityEditor;
using UnityEngine;

namespace MidnightProtocol.Editor
{
    internal sealed class PS1PropModelPostprocessor : AssetPostprocessor
    {
        private const string ModelFolder = "Assets/_Project/Art/Models/";

        internal static bool AppliesTo(string path) =>
            path.StartsWith(ModelFolder, System.StringComparison.Ordinal) &&
            Path.GetFileNameWithoutExtension(path) is "SM_CheckoutCounter" or "SM_Item_Can" or "SM_Item_MeatTray"
                or "SM_LightSwitch" or "SM_MeatCooler" or "SM_Mop_Red" or "SM_Mop_Standard" or "SM_Shelf";

        public override uint GetVersion() => 1;

        private void OnPostprocessModel(GameObject root)
        {
            if (!AppliesTo(assetPath) || !root.TryGetComponent<MeshFilter>(out var filter))
                return;

            var orientation = root.transform.localRotation;
            var mesh = filter.sharedMesh;
            mesh.vertices = Rotate(mesh.vertices, orientation);
            var normals = mesh.normals;
            if (normals.Length > 0)
                mesh.normals = Rotate(normals, orientation);
            var tangents = mesh.tangents;
            if (tangents.Length > 0)
            {
                for (var index = 0; index < tangents.Length; index++)
                {
                    var tangent = tangents[index];
                    var axis = orientation * new Vector3(tangent.x, tangent.y, tangent.z);
                    tangents[index] = new Vector4(axis.x, axis.y, axis.z, tangent.w);
                }
                mesh.tangents = tangents;
            }
            mesh.RecalculateBounds();
            root.transform.localRotation = Quaternion.identity;
        }

        private static Vector3[] Rotate(Vector3[] vectors, Quaternion orientation)
        {
            for (var index = 0; index < vectors.Length; index++)
                vectors[index] = orientation * vectors[index];
            return vectors;
        }
    }
}
