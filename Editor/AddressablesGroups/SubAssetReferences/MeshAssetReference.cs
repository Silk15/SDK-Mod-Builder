using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public class MeshAssetReference : SubAssetReference
    {
        public override IList GetSubAssets(Object asset)
        {
            if (asset is not GameObject gameObject)
                return Array.Empty<Mesh>();

            string path = AssetDatabase.GetAssetPath(gameObject);
            ModelImporter modelImporter = AssetImporter.GetAtPath(path) as ModelImporter;
            if (modelImporter == null)
                return Array.Empty<Mesh>();

            Object[] subAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(path);
            return subAssets;
        }

        public override bool AreSubAssetsInteractable() => true;

        public override bool IsSameType(Type type) => type == typeof(GameObject);

        public override GUIContent GetIcon(Object subAsset) => EditorGUIUtility.ObjectContent(subAsset, typeof(Mesh));
    }
}