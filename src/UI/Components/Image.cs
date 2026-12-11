using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public static Image CreateItemIcon(Transform parent, string prefabName, Rect rect)
        {
            if (ObjectDB.instance == null || string.IsNullOrEmpty(prefabName))
            {
                return null;
            }

            GameObject prefab = ObjectDB.instance.GetItemPrefab(prefabName);
            ItemDrop drop = prefab == null ? null : prefab.GetComponent<ItemDrop>();
            Sprite sprite = drop?.m_itemData?.GetIcon();
            if (sprite == null)
            {

                return null;
            }

            return CreateImage(parent, sprite, rect);
        }


    }
}
