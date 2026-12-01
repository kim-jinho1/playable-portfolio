using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scripts.Editor
{
    /// <summary>
    /// 폴더 구조, WebGL 빌드 설정, 메인 씬과 빌드 목록을 한 번에 맞추는 에디터 도구 클래스입니다.
    /// 여러 번 실행해도 결과가 같도록 이미 있는 것은 건너뜁니다.
    /// </summary>
    public static class ProjectSetup
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        private static readonly string[] _folders =
        {
            "Assets/Scripts/Runtime",
            "Assets/Scripts/Editor",
            "Assets/Data",
            "Assets/Prefabs",
            "Assets/Materials",
            "Assets/Scenes",
            "Assets/ThirdParty",
        };

        /// <summary> 폴더·WebGL 설정·메인 씬을 모두 적용합니다. </summary>
        [MenuItem("Tools/Project Setup/Apply All")]
        public static void ApplyAll()
        {
            CreateFolders();
            ApplyWebGLSettings();
            CreateMainScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] 적용 완료. 빌드 대상이 Web이 아니면 Switch Platform을 이어서 실행합니다.");

            // 플랫폼 전환은 전체 재임포트가 일어나므로 다른 설정을 다 저장한 뒤 마지막에 한다.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }
        }

        private static void CreateFolders()
        {
            foreach (string folder in _folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                    AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
                }

                // 빈 폴더는 git에 안 올라가 .meta만 남으면 클론한 쪽 Unity가 경고를 내므로, Unity가 무시하는 점 파일을 둔다.
                string keepPath = Path.Combine(folder, ".gitkeep");
                if (IsFolderEmpty(folder) && !File.Exists(keepPath))
                {
                    File.WriteAllText(keepPath, string.Empty);
                }
            }
        }

        private static bool IsFolderEmpty(string folder)
        {
            return Directory.GetFileSystemEntries(folder).Length == 0;
        }

        private static void ApplyWebGLSettings()
        {
            // itch.io는 Brotli를 제대로 서빙하지 못해 Gzip을 쓴다.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // 호스팅이 Content-Encoding 헤더를 안 붙여도 로더가 직접 풀 수 있게 한다.
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            // 모바일 브라우저까지 고르게 돌도록 자동 선택에 맡기지 않고 WebGL 2만 명시한다.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
        }

        private static void CreateMainScene()
        {
            if (!File.Exists(MainScenePath))
            {
                // 새 씬을 열면 지금 열린 씬의 저장 안 된 변경이 사라지므로 먼저 묻는다.
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.LogWarning("[ProjectSetup] 씬 저장을 취소해 메인 씬 생성을 건너뜁니다.");
                    return;
                }

                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, MainScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };

            if (File.Exists(SampleScenePath))
            {
                AssetDatabase.DeleteAsset(SampleScenePath);
            }
        }
    }
}
