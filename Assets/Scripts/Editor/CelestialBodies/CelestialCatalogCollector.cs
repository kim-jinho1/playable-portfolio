using System;
using System.Linq;
using Scripts.Runtime.CelestialBodies;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor.CelestialBodies
{
    /// <summary>
    /// 천체 데이터 에셋이 생기거나 지워지거나 옮겨질 때 천체 목록(카탈로그)을 다시 채우는 에디터 클래스입니다.
    /// 천체를 추가할 때 에셋만 만들면 목록에 들어가도록 하는 것이 목적입니다.
    /// </summary>
    public class CelestialCatalogCollector : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            // 지워진 에셋은 타입을 알 수 없으므로 .asset 변화가 있으면 모두 다시 모은다.
            bool hasAssetChange = importedAssets.Concat(deletedAssets).Concat(movedAssets)
                .Any(path => path.EndsWith(".asset"));
            if (hasAssetChange)
            {
                Refresh();
            }
        }

        /// <summary> 프로젝트의 모든 천체 데이터를 찾아 카탈로그 목록을 바꿉니다. 목록이 같으면 저장하지 않습니다. </summary>
        [MenuItem("Tools/Playable Portfolio/Refresh Celestial Catalog")]
        public static void Refresh()
        {
            string[] catalogGuids = AssetDatabase.FindAssets($"t:{nameof(CelestialCatalogSO)}");
            if (catalogGuids.Length == 0)
                return;

            if (catalogGuids.Length > 1)
            {
                Debug.LogWarning(
                    $"[{nameof(CelestialCatalogCollector)}] 카탈로그 중복 ({catalogGuids.Length}개) → 첫 번째만 갱신");
            }

            string catalogPath = AssetDatabase.GUIDToAssetPath(catalogGuids[0]);
            var catalog = AssetDatabase.LoadAssetAtPath<CelestialCatalogSO>(catalogPath);

            // 스크립트가 컴파일되기 전 첫 임포트 등에서는 타입이 아직 없어 null일 수 있다.
            if (catalog == null)
                return;

            AbstractCelestialBodySO[] bodies = FindAllBodies();

            // 카탈로그 저장도 임포트를 일으키므로, 같으면 쓰지 않아야 다시 불리는 고리가 끊긴다.
            if (catalog.Bodies.SequenceEqual(bodies))
                return;

            catalog.EditorReplaceBodies(bodies);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private static AbstractCelestialBodySO[] FindAllBodies()
            => AssetDatabase.FindAssets($"t:{nameof(AbstractCelestialBodySO)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<AbstractCelestialBodySO>)
                .Where(body => body != null)
                .ToArray();
    }
}
