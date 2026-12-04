#region

using TMPro;
using UnityEngine;

#endregion

namespace CatUtilLib;

public static class AnimUtils
{
    public class CatTMPSpriteBuilder : TMP_Sprite
    {
        public CatTMPSpriteBuilder SetName(string name)
        {
            this.name = name;
            hashCode = TMP_TextUtilities.GetSimpleHashCode(name);
            return this;
        }

        public CatTMPSpriteBuilder SetSprite(Sprite sprite)
        {
            this.sprite = sprite;
            return this;
        }

        public CatTMPSpriteBuilder SetId(TMP_SpriteAsset targetSpriteAsset)
        {
            id = targetSpriteAsset.spriteInfoList.Count;
            return this;
        }

        public CatTMPSpriteBuilder SetXY(float x, float y)
        {
            this.x = x;
            this.y = y;
            return this;
        }

        public CatTMPSpriteBuilder SetXY()
        {
            return SetXY(sprite?.rect.x ?? 0.5f, sprite?.rect.y ?? 0.5f);
        }

        public CatTMPSpriteBuilder SetWH(float w, float h)
        {
            width = w;
            height = h;
            xAdvance = w;
            return this;
        }

        public CatTMPSpriteBuilder SetWH()
        {
            return SetWH(sprite?.rect.width ?? 1, sprite?.rect.height ?? 1);
        }

        public CatTMPSpriteBuilder SetPivot(Vector2 pivot)
        {
            this.pivot = pivot;
            return this;
        }

        public CatTMPSpriteBuilder SetPivot()
        {
            return SetPivot(sprite?.pivot ?? default);
        }

        public CatTMPSpriteBuilder SetScale(float scale = 1f)
        {
            this.scale = scale;
            return this;
        }

        public TMP_Sprite ToSprite()
        {
            return this;
        }
    }
}
