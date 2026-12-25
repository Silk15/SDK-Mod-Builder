using System;
using System.Collections;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public class SpriteAssetReference : SubAssetReference
    {
        public override IList GetSubAssets(Object asset)
        {
            Array blank = Array.Empty<Object>();
            if (asset is not Texture2D texture2D)
                return blank;

            string path = AssetDatabase.GetAssetPath(texture2D);
            TextureImporter textureImporter = AssetImporter.GetAtPath(path) as TextureImporter;
            if (textureImporter == null || textureImporter.textureType != TextureImporterType.Sprite || textureImporter.spriteImportMode != SpriteImportMode.Multiple)
                return blank;

            Object[] subAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(path);
            return subAssets;
        }

        public override bool AreSubAssetsInteractable() => true;

        public override bool IsSameType(Type type) => typeof(Texture2D).IsAssignableFrom(type);

        public override GUIContent GetIcon(Object subAsset)
        {
            Texture2D texture2D = AssetPreview.GetAssetPreview(subAsset);
            if (texture2D == null) return EditorGUIUtility.ObjectContent(subAsset, typeof(Sprite));
            return new GUIContent(texture2D);
        }

        public override string GetName(AddressableAssetEntry parent, Object subAsset) => parent.address + $"[{subAsset.name}]";
    }
}