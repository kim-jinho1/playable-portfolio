using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Scripts.Runtime.CelestialBodies;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// 천체 데이터 에셋의 필수값과 천체 목록(카탈로그)의 자동 수집을 확인하는 테스트 클래스입니다.
    /// </summary>
    public class CelestialDataTests
    {
        private const string _bodyFolder = "Assets/Data/CelestialBodies";
        private const string _tempBodyPath = _bodyFolder + "/__CelestialDataTestTemp.asset";

        private static readonly Dictionary<string, CelestialKindEnum> _expectedBodies = new()
        {
            { "HomePort", CelestialKindEnum.HomePort },
            { "AdventurerRPG", CelestialKindEnum.Planet },
            { "UnrealRoguelike", CelestialKindEnum.Planet },
            { "LiegeAndRise", CelestialKindEnum.Planet },
            { "SpaceSurvival", CelestialKindEnum.Planet },
            { "AIPipelineStation", CelestialKindEnum.Station },
        };

        /// <summary> 실패한 테스트가 남긴 임시 천체 에셋을 지웁니다. </summary>
        [TearDown]
        public void TearDown()
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(_tempBodyPath) != null)
            {
                AssetDatabase.DeleteAsset(_tempBodyPath);
            }
        }

        /// <summary> R5: 임시 천체 6개가 있고 각각 기대한 종류입니다. </summary>
        [Test]
        public void ExpectedBodies_Exist()
        {
            foreach ((string file, CelestialKindEnum kind) in _expectedBodies)
            {
                var body = AssetDatabase.LoadAssetAtPath<AbstractCelestialBodySO>($"{_bodyFolder}/{file}.asset");
                Assert.IsNotNull(body, $"천체 에셋이 없습니다: {file}");
                Assert.AreEqual(kind, body.Kind, $"천체 종류가 다릅니다: {file}");
            }
        }

        /// <summary> R1·R5·R6: 모든 천체의 이름·핵심 3줄이 채워져 있고, 링크·영상 주소는 비었거나 http(s)입니다. </summary>
        [Test]
        public void AllBodies_HaveRequiredFields()
        {
            foreach (AbstractCelestialBodySO body in FindAllBodies())
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(body.ProjectName), $"[{body.name}] 프로젝트 이름이 비었습니다");
                Assert.IsNotNull(body.Info, $"[{body.name}] 한 줄 소개 정보가 없습니다");
                Assert.AreEqual(3, body.Highlights.Length, $"[{body.name}] 핵심은 3줄이어야 합니다");
                Assert.IsTrue(
                    body.Highlights.All(line => !string.IsNullOrWhiteSpace(line)),
                    $"[{body.name}] 빈 핵심 줄이 있습니다");
                Assert.IsTrue(
                    string.IsNullOrEmpty(body.HeroVideoUrl) || IsHttpUrl(body.HeroVideoUrl),
                    $"[{body.name}] 영상 주소가 http(s)가 아닙니다");

                foreach (AbstractCelestialBodySO.LinkEntry link in body.Links)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(link.Label), $"[{body.name}] 링크 이름이 비었습니다");
                    Assert.IsTrue(IsHttpUrl(link.Url), $"[{body.name}] 링크 주소가 http(s)가 아닙니다: {link.Url}");
                }
            }
        }

        /// <summary> R3: 카탈로그에 프로젝트의 모든 천체가 빈 칸 없이 들어 있습니다. </summary>
        [Test]
        public void Catalog_ContainsExactlyAllBodies()
        {
            CelestialCatalogSO catalog = LoadCatalog();
            AbstractCelestialBodySO[] bodies = FindAllBodies();

            Assert.IsTrue(catalog.Bodies.All(body => body != null), "카탈로그에 빈 칸이 있습니다");
            CollectionAssert.AreEquivalent(bodies, catalog.Bodies.ToArray());
        }

        /// <summary> R3·R4: 천체 에셋을 만들면 카탈로그에 들어오고, 지우면 빈 칸 없이 빠집니다. </summary>
        [Test]
        public void Catalog_FollowsAssetCreateAndDelete()
        {
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PlanetSO>(), _tempBodyPath);
            AssetDatabase.ImportAsset(_tempBodyPath, ImportAssetOptions.ForceSynchronousImport);
            var temp = AssetDatabase.LoadAssetAtPath<AbstractCelestialBodySO>(_tempBodyPath);
            CollectionAssert.Contains(LoadCatalog().Bodies.ToArray(), temp, "새 천체가 카탈로그에 들어오지 않았습니다");

            AssetDatabase.DeleteAsset(_tempBodyPath);
            CelestialCatalogSO catalog = LoadCatalog();
            Assert.IsTrue(catalog.Bodies.All(body => body != null), "지운 천체가 카탈로그에 빈 칸으로 남았습니다");
            Assert.AreEqual(FindAllBodies().Length, catalog.Bodies.Count);
        }

        private static bool IsHttpUrl(string url)
            => Uri.TryCreate(url, UriKind.Absolute, out Uri uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        private static CelestialCatalogSO LoadCatalog()
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(CelestialCatalogSO)}");
            Assert.AreEqual(1, guids.Length, "카탈로그는 프로젝트에 하나여야 합니다");
            return AssetDatabase.LoadAssetAtPath<CelestialCatalogSO>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static AbstractCelestialBodySO[] FindAllBodies()
            => AssetDatabase.FindAssets($"t:{nameof(AbstractCelestialBodySO)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<AbstractCelestialBodySO>)
                .ToArray();
    }
}
