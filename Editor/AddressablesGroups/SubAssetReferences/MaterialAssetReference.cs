using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public class MaterialAssetReference : SubAssetReference
    {
        public override IList GetSubAssets(Object asset)
        {
            if (asset is not Material material) return Array.Empty<Texture2D>();
            List<Texture2D> textures = new();
            foreach (string name in material.GetTexturePropertyNames())
            {
                if (material.GetTexture(name) is not Texture2D texture) continue;
                textures.Add(texture);
            }

            return textures;
        }

        public override bool AreSubAssetsInteractable() => true;

        public override bool IsSameType(Type type) => type == typeof(Material);

        public override GUIContent GetIcon(Object subAsset) => EditorGUIUtility.ObjectContent(subAsset, typeof(Texture2D));
    }
}