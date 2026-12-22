using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class StoreWalkTests
{
    [UnityTest]
    public IEnumerator CanWalkFromParkingLotThroughEntranceButNotThroughBackWall()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(CanWalkFromParkingLotThroughEntranceButNotThroughBackWall));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        new ControlledAnomalyTime(Object.FindFirstObjectByType<PatrolClock>());
        var cat = Object.FindFirstObjectByType<CatController>();
        var door = Object.FindFirstObjectByType<AutoDoorAnomaly>();
        var body = cat.GetComponent<CharacterController>();
        Assert.That(door.transform.localPosition.x, Is.EqualTo(AutoDoorAnomalyTests.ClosedX));
        cat.enabled = false;
        cat.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.45f);
#endif
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, -5.25f));
        yield return AutoDoorAnomalyTests.WaitForDoor(door, AutoDoorAnomalyTests.OpenX);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, -9.3f));
        Assert.That(cat.transform.position.z, Is.LessThan(-9f));
        Assert.That(body.isGrounded, Is.True, "Parking lot must support the cat.");
        cat.transform.rotation = Quaternion.identity;
        yield return AutoDoorAnomalyTests.WaitForDoor(door, AutoDoorAnomalyTests.ClosedX);

        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, -8.05f));
        yield return AutoDoorAnomalyTests.WaitForDoor(door, AutoDoorAnomalyTests.OpenX);
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, -3.8f));
        Assert.That(cat.transform.position.z, Is.GreaterThan(-4f), "Entrance must be passable from outside.");
        Assert.That(body.isGrounded, Is.True, "Store floor must support the cat.");
        yield return AutoDoorAnomalyTests.WaitForDoor(door, AutoDoorAnomalyTests.ClosedX);

        cat.transform.rotation = Quaternion.identity;
        for (int i = 0; i < 65; i++)
        {
            cat.Step(Vector2.up, Vector2.zero, 0.08f);
#if NEKO_TEST_VIDEO
            yield return null;
#endif
        }

        Assert.That(body.collisionFlags.HasFlag(CollisionFlags.Sides), Is.True);
        Assert.That(cat.transform.position.z, Is.InRange(6.55f, 6.8f), "Back wall must stop the cat.");
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        cat.enabled = true;
    }
}
