using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public class AudioContainerAssetReference : SubAssetReference
    {
        public override IList GetSubAssets(Object asset)
        {
            if (asset is not AudioContainer audioContainer) return Array.Empty<AudioClip>();
            return audioContainer.sounds;
        }

        public override bool AreSubAssetsInteractable() => true;

        public override bool IsSameType(Type type) => type == typeof(AudioContainer);

        public override GUIContent GetIcon(Object subAsset) => EditorGUIUtility.ObjectContent(subAsset, typeof(AudioClip));
    }
}