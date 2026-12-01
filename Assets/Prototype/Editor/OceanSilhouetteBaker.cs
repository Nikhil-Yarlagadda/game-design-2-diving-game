using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace DivingPrototype
{
    public static class OceanSilhouetteBaker
    {
        const string Art = "Assets/Prototype/Interactions/Art/";
        [MenuItem("Diving Prototype/Rebuild Smooth Ocean Silhouettes")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Bake outside Play mode.");
            var ocean = UnityEngine.Object.FindAnyObjectByType<OceanInteractions>();
            if (ocean == null) throw new InvalidOperationException("Open Ocean Interactables first.");
            RebuildTerrain(ocean);
            const int size = 256;
            var pixels = new Color32[size*size*2];
            for(int y=0;y<size;y++) for(int x=0;x<size*2;x++)
            {
                float radius = Vector2.Distance(new Vector2(x%size+.5f,y+.5f),Vector2.one*(size*.5f));
                float alpha = Mathf.Clamp01(size*.5f-radius+.5f);
                if(x>=size) alpha *= Mathf.Clamp01(radius-size*.375f+.5f);
                pixels[y*size*2+x] = new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha*255));
            }
            var texture=SaveTexture(Art+"SmoothMarkers.png",size*2,size,pixels);
            Replace(AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Circle.asset"),texture,new Rect(0,0,size,size),Vector2.one*.5f,size);
            Replace(AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Ring.asset"),texture,new Rect(size,0,size,size),Vector2.one*.5f,size);
            AssetDatabase.SaveAssets();
            Debug.Log("Smooth ocean silhouettes and markers rebuilt.");
        }

        /// <summary>Bakes the authored collider paths into the silhouette atlas while preserving sprite pivots.</summary>
        public static void RebuildTerrain(OceanInteractions ocean)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Bake outside Play mode.");
            var polygons = ocean.oceanMap.GetComponentsInChildren<PolygonCollider2D>();
            if (polygons.Any(p => p.GetComponent<SpriteRenderer>().drawMode != SpriteDrawMode.Simple))
                throw new InvalidOperationException("Undo map resizing before rebuilding shared ocean silhouettes. Resized terrain is kept in scene properties only.");
            const float pixelsPerUnit = 40f;
            var first = polygons[0].GetComponent<SpriteRenderer>().sprite;
            float factor = pixelsPerUnit / first.pixelsPerUnit;
            int width = Mathf.RoundToInt(first.texture.width * factor);
            int height = Mathf.RoundToInt(first.texture.height * factor);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255,255,255,0);
            var sprites = new List<(Sprite sprite, Rect rect)>();
            foreach (var polygon in polygons)
            {
                var renderer = polygon.GetComponent<SpriteRenderer>();
                var sprite = renderer.sprite;
                var rect = new Rect(sprite.rect.position * factor, sprite.rect.size * factor);
                var origin = rect.position + sprite.pivot * factor;
                var flip = new Vector2(renderer.flipX ? -1f : 1f, renderer.flipY ? -1f : 1f);
                var paths = new Vector2[polygon.pathCount][];
                for (int i = 0; i < paths.Length; i++)
                    paths[i] = polygon.GetPath(i).Select(p => Vector2.Scale(p + polygon.offset, flip) * pixelsPerUnit + origin).ToArray();
                var crossings = new List<float>();
                var row = new float[Mathf.CeilToInt(rect.width)];
                // Integrate four subpixel scanlines rather than enlarging existing jagged alpha.
                for (int y = (int)rect.yMin; y < (int)rect.yMax; y++)
                {
                    Array.Clear(row, 0, row.Length);
                    for (int sample = 0; sample < 4; sample++)
                    {
                        float sy = y + (sample + .5f) / 4f;
                        crossings.Clear();
                        foreach (var points in paths)
                        {
                            for (int i = 0; i < points.Length; i++)
                            {
                                var a = points[i]; var b = points[(i+1)%points.Length];
                                if ((a.y > sy) != (b.y > sy)) crossings.Add(a.x + (sy-a.y)*(b.x-a.x)/(b.y-a.y));
                            }
                        }
                        crossings.Sort();
                        for (int i = 0; i+1 < crossings.Count; i+=2)
                            for (int x = Mathf.Max((int)rect.xMin, Mathf.FloorToInt(crossings[i])); x < Mathf.Min((int)rect.xMax, Mathf.CeilToInt(crossings[i+1])); x++)
                                row[x-(int)rect.xMin] += Mathf.Max(0,Mathf.Min(x+1,crossings[i+1])-Mathf.Max(x,crossings[i]))*.25f;
                    }
                    for (int x = 0; x < row.Length; x++) pixels[y*width+(int)rect.xMin+x].a = (byte)Mathf.RoundToInt(row[x]*255);
                }
                if (polygon.isTrigger)
                    BakeKelpFeather(pixels, width, new RectInt((int)rect.xMin, (int)rect.yMin,
                        Mathf.CeilToInt(rect.width), Mathf.CeilToInt(rect.height)));
                sprites.Add((sprite,rect));
            }
            const string atlasPath = Art + "DraftSeafloor.png";
            if (factor == 1f && AssetDatabase.GetAssetPath(first.texture) == atlasPath &&
                sprites.All(entry => entry.sprite.texture == first.texture))
            {
                WriteTexture(atlasPath, width, height, pixels);
                return;
            }

            var texture = SaveTexture(atlasPath, width, height, pixels);
            foreach (var entry in sprites)
                Replace(entry.sprite, texture, entry.rect, entry.sprite.pivot / entry.sprite.rect.size, pixelsPerUnit);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Stores the inner feather in green while leaving the collider mask intact in alpha.</summary>
        static void BakeKelpFeather(Color32[] atlas, int atlasWidth, RectInt rect)
        {
            // Orthogonal and diagonal steps approximate pixel distance at costs of three and four.
            const byte featherLimit = 64 * 3;
            int stride = rect.width + 2;
            int endY = rect.height + 1;
            int endX = rect.width + 1;
            var distance = new byte[stride * (rect.height + 2)];
            for (int y = 1; y < endY; y++)
            {
                int atlasRow = (rect.y + y - 1) * atlasWidth + rect.x - 1;
                for (int x = 1; x < endX; x++)
                {
                    if (atlas[atlasRow + x].a < 128) continue;
                    int i = y * stride + x;
                    int straight = Math.Min(distance[i - 1], distance[i - stride]) + 3;
                    int diagonal = Math.Min(distance[i - stride - 1], distance[i - stride + 1]) + 4;
                    distance[i] = (byte)Math.Min(featherLimit, Math.Min(straight, diagonal));
                }
            }

            var encoded = new byte[featherLimit + 1];
            for (int i = 0; i < encoded.Length; i++)
                encoded[i] = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace((float)i / featherLimit) * 255f);

            for (int y = endY - 1; y >= 1; y--)
            {
                int atlasRow = (rect.y + y - 1) * atlasWidth + rect.x - 1;
                for (int x = endX - 1; x >= 1; x--)
                {
                    int i = y * stride + x;
                    int straight = Math.Min(distance[i + 1], distance[i + stride]) + 3;
                    int diagonal = Math.Min(distance[i + stride - 1], distance[i + stride + 1]) + 4;
                    distance[i] = (byte)Math.Min(distance[i], Math.Min(straight, diagonal));
                    atlas[atlasRow + x].g = encoded[distance[i]];
                }
            }
        }

        /// <summary>Writes the mask pixels and reimports them with the existing texture settings.</summary>
        static void WriteTexture(string path, int width, int height, Color32[] pixels)
        {
            var generated = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                generated.SetPixels32(pixels);
                generated.Apply();
                System.IO.File.WriteAllBytes(path, generated.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(generated);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        static Texture2D SaveTexture(string path,int width,int height,Color32[] pixels)
        {
            WriteTexture(path, width, height, pixels);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default; importer.maxTextureSize=Mathf.NextPowerOfTwo(Mathf.Max(width,height));
            importer.textureCompression=TextureImporterCompression.Uncompressed; importer.mipmapEnabled=false;
            importer.filterMode=FilterMode.Bilinear; importer.wrapMode=TextureWrapMode.Clamp;
            importer.alphaIsTransparency=true; importer.isReadable=false;
            var platform=importer.GetDefaultPlatformTextureSettings();
            platform.format=width>512 ? TextureImporterFormat.BC7 : TextureImporterFormat.RGBA32;
            platform.textureCompression=width>512 ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            platform.compressionQuality=100; importer.SetPlatformTextureSettings(platform); importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void Replace(Sprite target,Texture2D texture,Rect rect,Vector2 pivot,float ppu)
        {
            var generated=Sprite.Create(texture,rect,pivot,ppu,0,SpriteMeshType.FullRect);
            generated.name=target.name; EditorUtility.CopySerialized(generated,target);
            EditorUtility.SetDirty(target); UnityEngine.Object.DestroyImmediate(generated);
        }
    }
}
