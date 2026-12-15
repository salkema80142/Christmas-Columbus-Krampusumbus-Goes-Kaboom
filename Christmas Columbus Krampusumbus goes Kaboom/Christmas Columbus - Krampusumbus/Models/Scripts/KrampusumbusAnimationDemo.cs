using UnityEngine;

/// <summary>Optional keyboard test harness. Remove before shipping your game.</summary>
public class KrampusumbusAnimationDemo : MonoBehaviour
{
    public KrampusumbusProceduralAnimator creature;
    void Update()
    {
        if (creature == null) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) creature.Idle();
        if (Input.GetKeyDown(KeyCode.Alpha2)) creature.Search();
        if (Input.GetKeyDown(KeyCode.Alpha3)) creature.Walk();
        if (Input.GetKeyDown(KeyCode.Alpha4)) creature.Run();
        if (Input.GetKeyDown(KeyCode.Alpha5)) creature.Attack();
        if (Input.GetKeyDown(KeyCode.Alpha6)) creature.Roar();
        if (Input.GetKeyDown(KeyCode.Alpha7)) creature.Hit();
        if (Input.GetKeyDown(KeyCode.Alpha8)) creature.Die();
    }
}
