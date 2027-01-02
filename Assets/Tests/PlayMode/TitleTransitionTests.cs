using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TitleTransitionTests
{
    [UnityTest]
    public IEnumerator StartGameFromTitleActivatesGameScene()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(StartGameFromTitleActivatesGameScene));
#endif
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        var title = SceneManager.GetActiveScene();
        Assert.That(title.name, Is.EqualTo("Title"));

        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.gameObject.scene, Is.EqualTo(title));
        Assert.That(menu.isActiveAndEnabled, Is.True);

#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
        VideoCapture.MarkPreview();
#endif
        menu.StartGame();
        yield return null;

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
        Assert.That(Object.FindFirstObjectByType<StoreEmployee>(), Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<PatrolClock>(), Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<MimicClerkEncounter>(), Is.Null);
        Assert.That(Object.FindFirstObjectByType<InvisibleDoorArrival>(), Is.Null);
        Assert.That(Object.FindFirstObjectByType<PrototypeCaseFault>(), Is.Null);
        Assert.That(Object.FindFirstObjectByType<CustomerEncounterScene>(), Is.Null);
        Assert.That(Object.FindFirstObjectByType<NightPrototypeScene>(), Is.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    [UnityTest]
    public IEnumerator TitleShowsBuildVersion()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(TitleShowsBuildVersion));
#endif
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);

        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.isActiveAndEnabled, Is.True);

        // 版数はプロジェクト設定から自動取得され、手書き文字列と食い違わないこと。
        Assert.That(Application.version, Is.Not.Null.And.Not.Empty);
        Assert.That(TitleMenu.VersionText, Does.StartWith($"ver. {Application.version}"));

        // CI が刻んだビルド元コミットがある場合は、短いIDが表示文字列に含まれること。
        // 刻印が無いローカル実行では、版数のみの表示であること。
        var stamp = Resources.Load<TextAsset>("BuildCommit");
        if (stamp != null)
        {
            var expectedId = stamp.text.Trim().Substring(0, 7).ToLowerInvariant();
            Assert.That(TitleMenu.BuildCommitId, Is.EqualTo(expectedId));
            Assert.That(TitleMenu.VersionText, Does.Contain($"({expectedId})"));
        }
        else
        {
            Assert.That(TitleMenu.BuildCommitId, Is.Empty);
            Assert.That(TitleMenu.VersionText, Is.EqualTo($"ver. {Application.version}"));
        }

#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
        VideoCapture.MarkPreview();
#endif
    }
}
