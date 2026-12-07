using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class StoreEmployeeTests
{
    [UnityTest]
    public IEnumerator EmployeeAtCheckoutShowsDamageAndDeath()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(EmployeeAtCheckoutShowsDamageAndDeath));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var employees = Object.FindObjectsByType<StoreEmployee>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.That(employees, Has.Length.EqualTo(1));
        var employee = employees[0];
        Assert.That(employee.isActiveAndEnabled, Is.True);
        Assert.That(employee.gameObject.scene, Is.EqualTo(SceneManager.GetActiveScene()));
        var floor = GameObject.Find("StoreFloor").GetComponent<Renderer>().bounds;
        var checkout = GameObject.Find("Checkout").GetComponent<Renderer>().bounds;
        Vector3 position = employee.transform.position;
        Assert.That(position.x, Is.InRange(floor.min.x, floor.max.x));
        Assert.That(position.z, Is.InRange(floor.min.z, floor.max.z));
        Assert.That(position.x, Is.InRange(checkout.min.x, checkout.max.x));
        Assert.That(position.z - checkout.max.z, Is.InRange(0.25f, 1f));
        Assert.That(position.y, Is.EqualTo(floor.max.y).Within(0.01f));
        var torso = employee.transform.Find("Uniform").GetComponent<MeshRenderer>();
        Assert.That(torso.enabled && torso.gameObject.activeInHierarchy, Is.True);

        Assert.That(employee.CurrentHp, Is.EqualTo(100));
        Assert.That(employee.IsDead, Is.False);
        Assert.That(employee.HudText, Is.EqualTo("Employee HP: 100/100"));
#if NEKO_TEST_VIDEO
        var cat = Object.FindFirstObjectByType<CatController>();
        cat.enabled = false;
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(3.6f, 0f, -3.65f));
        var camera = Camera.main.transform;
        // A higher review angle lets the recording show the uniform above the counter.
        camera.position = new Vector3(3.8f, 1.62f, -5.6f);
        camera.rotation = Quaternion.LookRotation(torso.bounds.center - camera.position);
        yield return new WaitForSeconds(1f);
#endif
        employee.TakeDamage(30);
        yield return null;
        Assert.That(employee.CurrentHp, Is.EqualTo(70));
        Assert.That(employee.IsDead, Is.False);
        Assert.That(employee.HudText, Is.EqualTo("Employee HP: 70/100"));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
        VideoCapture.MarkPreview();
#endif
        employee.TakeDamage(100);
        employee.TakeDamage(1);
        employee.TakeDamage(-10);
        yield return null;
        Assert.That(employee.CurrentHp, Is.Zero);
        Assert.That(employee.IsDead, Is.True);
        Assert.That(employee.HudText, Is.EqualTo("Employee HP: 0/100 (Dead)"));
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }
}
