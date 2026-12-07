using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DivingPrototype
{
    /// <summary>Exports the ocean terrain and submarine artwork without copying any gameplay objects or scripts.</summary>
    public static class TitleOceanSceneryBaker
    {
        private const string SceneryPath = "Assets/Prototype/Lighting/Title Ocean Scenery.prefab";

        /// <summary>Refreshes the presentation prefab from the authored ocean scene.</summary>
        [MenuItem("Diving Prototype/Rebuild Title Ocean Scenery")]
        public static void Rebuild()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + SaveManager.OceanScene + ".unity");
            GameObject preview = null;
            try
            {
                var ocean = scene.GetRootGameObjects().Select(root => root.GetComponent<OceanInteractions>())
                    .First(component => component != null);
                var map = ocean.oceanMap.transform;
                preview = new GameObject("Title Ocean Scenery");
                SceneManager.MoveGameObjectToScene(preview, scene);
                preview.transform.SetPositionAndRotation(map.position, map.rotation);
                preview.transform.localScale = map.lossyScale;
                var copies = new Dictionary<Transform, Transform> { [map] = preview.transform };

                foreach (var terrain in map.GetComponentsInChildren<OceanTerrainSprite>())
                {
                    var renderer = terrain.GetComponent<SpriteRenderer>();
                    if (!renderer.enabled) continue;
                    var copy = CopySprite(renderer, copies);
                    EditorUtility.CopySerialized(terrain, copy.gameObject.AddComponent<OceanTerrainSprite>());
                }

                var submarine = ocean.targets.First(target => target.kind == OceanTarget.TargetKind.Submarine);
                CopySprite(submarine.GetComponent<SpriteRenderer>(), copies);

                if (PrefabUtility.SaveAsPrefabAsset(preview, SceneryPath) == null)
                    throw new System.InvalidOperationException("Unable to save the title ocean scenery.");
            }
            finally
            {
                if (preview != null) Object.DestroyImmediate(preview);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>Copies the sprite renderer and the transforms needed to preserve its placement.</summary>
        private static SpriteRenderer CopySprite(SpriteRenderer source, Dictionary<Transform, Transform> copies)
        {
            var copy = CopyTransform(source.transform, copies).gameObject.AddComponent<SpriteRenderer>();
            EditorUtility.CopySerialized(source, copy);
            return copy;
        }

        /// <summary>Recreates the source hierarchy so nested artwork keeps its original rotation and scale.</summary>
        private static Transform CopyTransform(Transform source, Dictionary<Transform, Transform> copies)
        {
            if (copies.TryGetValue(source, out var existing)) return existing;
            var parent = CopyTransform(source.parent, copies);
            var copy = new GameObject(source.name).transform;
            copy.SetParent(parent, false);
            copy.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            copy.localScale = source.localScale;
            copies.Add(source, copy);
            return copy;
        }
    }
}
