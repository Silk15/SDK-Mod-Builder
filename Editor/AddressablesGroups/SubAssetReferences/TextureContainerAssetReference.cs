using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public class TextureContainerAssetReference : SubAssetReference
    {
        public override IList GetSubAssets(Object asset)
        {
            if (asset is not TextureContainer textureContainer) return Array.Empty<Texture>();
            return textureContainer.textures;
        }

        public override bool AreSubAssetsInteractable() => true;

        public override bool IsSameType(Type type) => type == typeof(TextureContainer);

        public override GUIContent GetIcon(Object subAsset) => EditorGUIUtility.ObjectContent(subAsset, typeof(Texture));
    }
}