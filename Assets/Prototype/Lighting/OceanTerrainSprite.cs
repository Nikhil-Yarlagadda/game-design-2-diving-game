using UnityEngine;

namespace DivingPrototype
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class OceanTerrainSprite : MonoBehaviour
    {
        // Values identify the texture and shading branch in OceanTerrain.hlsl.
        public enum Surface { Sand = 1, Rock = 2, Kelp = 3, ChasmWall = 4, ChasmFloor = 5 }

        [SerializeField] private Surface surface = Surface.Sand;
        private MaterialPropertyBlock previewProperties;

        /// <summary>Refreshes the Scene view when the renderer or map transform changes.</summary>
        private void Update()
        {
            if (Application.IsPlaying(gameObject)) return;
            var renderer = GetComponent<SpriteRenderer>();
            previewProperties ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(previewProperties);
            WriteProperties(renderer, previewProperties);
            renderer.SetPropertyBlock(previewProperties);
        }

        /// <summary>Applies the surface role and current atlas mapping to the renderer's shader parameters.</summary>
        internal void WriteProperties(SpriteRenderer renderer, MaterialPropertyBlock properties)
        {
            properties.SetFloat("_TerrainSurface", (float)surface);
            WriteSpriteMapping(renderer, properties);
        }

        /// <summary>Maps world offsets to the assigned sprite's atlas rectangle.</summary>
        internal static void WriteSpriteMapping(SpriteRenderer renderer, MaterialPropertyBlock properties)
        {
            var sprite = renderer.sprite;
            if (sprite == null) return;
            properties.SetVector("_SpriteUVRect", UnityEngine.Sprites.DataUtility.GetOuterUV(sprite));
            var inverse = renderer.transform.worldToLocalMatrix;
            float u = sprite.pixelsPerUnit / sprite.texture.width * (renderer.flipX ? -1f : 1f);
            float v = sprite.pixelsPerUnit / sprite.texture.height * (renderer.flipY ? -1f : 1f);
            properties.SetVector("_WorldToSpriteU", new Vector4(inverse.m00 * u, inverse.m01 * u, 0, 0));
            properties.SetVector("_WorldToSpriteV", new Vector4(inverse.m10 * v, inverse.m11 * v, 0, 0));
        }
    }
}
