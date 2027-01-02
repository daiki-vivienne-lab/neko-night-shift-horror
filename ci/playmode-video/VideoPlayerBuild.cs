using System.IO;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.TestTools;

[assembly: TestPlayerBuildModifier(typeof(VideoPlayerBuild))]
[assembly: PostBuildCleanup(typeof(VideoPlayerBuild))]

// Copied into an Editor test assembly only in the recording job.
public class VideoPlayerBuild : ITestPlayerBuildModifier, IPostBuildCleanup
{
    private static string playerPath;

    public static void Build()
    {
        var filter = new Filter
        {
            testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.PlayMode,
            targetPlatform = BuildTarget.StandaloneLinux64,
            testNames = new[]
            {
                "TitleTransitionTests.StartGameFromTitleActivatesGameScene",
                "TitleTransitionTests.TitleShowsBuildVersion",
                "MimicClerkTests.MimicRevealsOnlyWhenCatApproachesAndLooks",
                "MimicClerkTests.EarlyArrivalDoesNotSkipTheOpeningOrSpawnTheClerkInView",
                "InvisibleDoorArrivalTests.DoorGuidesOnceAndFirstFootprintRestoresControl",
                "InvisibleDoorArrivalTests.DoorKeepsExistingGazeAndToyDoesNotRequireFollowingFootprints",
                "CustomerEncounterSceneTests.HiddenMagicRepelsOnlyTheSuspiciousCustomerAndAwardsExperience",
                "CustomerEncounterSceneTests.SeenMagicEjectsCatAndRearDoorAllowsRetry",
                "CustomerEncounterSceneTests.StayingOutsideLetsTheCustomerReachTheClerk",
                "NightPrototypeSceneTests.ShoppingClerkWorkAndConcealedMagicLeadToDawn",
                "NightPrototypeSceneTests.WrongTargetIsCarriedOutWhileAMonsterKeepsApproaching",
                "NightPrototypeSceneTests.VisibleMagicFillsGaugeAndClerkCarriesCatBeforeRearReturn",
                "StoreWalkTests.CanWalkFromParkingLotThroughEntranceButNotThroughBackWall",
                "CatControllerTests.CatCanWalkUnderShelfAndStopsAtBackWall",
                "PatrolClockTests.PatrolHighlightsNextPointAndRestartsAfterResolution",
                "PatrolAnomalyTests.PatrolAnomaliesResolveInOrderAndNoMoreAreScheduled",
                "FridgeSoundAnomalyTests.FridgeCueAndFirstHintLeadToLeftPawRepair",
                "AutoDoorAnomalyTests.DoorOpensAndClosesBeforeContinuousAbsenceResolvesAnomaly",
                "ParkingLotLightAnomalyTests.ParkingLightFlickersAndSafeDwellRestoresAmbience",
                "OutdoorAmbienceTests.OutdoorAmbienceFadesAtDoorAndMutesUntilAnomalyResolves",
                "DawnEndingTests.DawnBrightensStoreAndEndingButtonReturnsToTitle",
                "ShiftSmokeTests.ShiftRunsFromTitleThroughAllAnomaliesToDawn",
                "AutonomousClockTests.IdleShiftReachesDawnAndShowsEnding",
                "AutonomousClockTests.ResolvingFridgeDoesNotChangeClockRate",
                "AutonomousClockTests.UnresolvedFridgeIsClearedAtDawn",
                "StoreEmployeeTests.EmployeeAtCheckoutShowsDamageAndDeath",
                "MonsterApproachTests.MonsterApproachesEmployeeAndSpawnsSoonerDuringNeglect",
                "MonsterAttackTests.PunchRepelsAnAttackingMonsterAndStopsDamage",
                "MonsterAttackTests.LethalAttackShowsGameOverInsteadOfDawn",
                "ExpandedShiftSmokeTests.ExpandedShiftSurvivesAttackAndReachesDawn",
                "ExpandedShiftSmokeTests.ExpandedShiftUnopposedAttackEndsInGameOver"
            }
        };
        ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(filter));
    }

    public BuildPlayerOptions ModifyOptions(BuildPlayerOptions options)
    {
        var directory = Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", "video-player"));
        playerPath = Path.Combine(directory.FullName, "Tests.x86_64");
        options.options &= ~(BuildOptions.AutoRunPlayer | BuildOptions.ConnectToHost | BuildOptions.WaitForPlayerConnection);
        options.locationPathName = playerPath;
        options.extraScriptingDefines = new[] { "NEKO_TEST_VIDEO" };
        return options;
    }

    public void Cleanup()
    {
        if (playerPath != null)
            EditorApplication.delayCall += () => EditorApplication.Exit(File.Exists(playerPath) ? 0 : 1);
    }
}
