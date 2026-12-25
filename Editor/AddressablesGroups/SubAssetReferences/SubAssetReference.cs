using System;
using System.Collections;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    public abstract class SubAssetReference
    {
        public abstract IList GetSubAssets(Object target);

        public abstract GUIContent GetIcon(Object subAsset);

        public virtual string GetName(AddressableAssetEntry parent, Object subAsset) => subAsset.name;

        public abstract bool IsSameType(Type type);

        public abstract bool AreSubAssetsInteractable();
    }
}