using System;
using System.Collections;
using System.Collections.Generic;
using ThunderRoad.Manikin;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public class ManikinWardrobeDataAssetReference : SubAssetReference
    {
        public override IList GetSubAssets(Object asset)
        {
            if (asset is not ManikinWardrobeData manikinWardrobeData) return Array.Empty<GameObject>();
            List<Object> assets = new();
            assets.Add(manikinWardrobeData.assetPrefab.Asset);
            assets.Add(manikinWardrobeData.editorLocationLabels);
            return assets;
        }

        public override bool AreSubAssetsInteractable() => true;

        public override bool IsSameType(Type type) => type == typeof(ManikinWardrobeData);

        public override GUIContent GetIcon(Object subAsset) => EditorGUIUtility.ObjectContent(subAsset, subAsset is GameObject ? typeof(GameObject) : typeof(ManikinEditorLocationLabels));
    }
}