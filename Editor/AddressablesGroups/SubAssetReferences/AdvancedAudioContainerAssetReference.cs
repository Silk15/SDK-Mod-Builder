using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public class AdvancedAudioContainerAssetReference : SubAssetReference
    {
        public override IList GetSubAssets(Object asset)
        {
            if (asset is not AdvancedAudioContainer audioContainer) return Array.Empty<AudioClip>();
            List<Object> assets = new();
            foreach (AdvancedAudioContainer.AudioClipData audioClipData in audioContainer.clips)
            {
                assets.Add(audioClipData.audio);
                assets.Add(audioClipData.animation);
            }

            return assets;
        }

        public override bool AreSubAssetsInteractable() => true;

        public override bool IsSameType(Type type) => type == typeof(AdvancedAudioContainer);

        public override GUIContent GetIcon(Object subAsset) => EditorGUIUtility.ObjectContent(subAsset, subAsset is AnimationClip ? typeof(AnimationClip) : typeof(AudioClip));
    }
}