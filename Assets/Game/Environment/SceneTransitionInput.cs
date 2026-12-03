using Assets.Game.Events;
using Core.Events;
using System.ComponentModel.Design;
using UnityEngine;
using UnityEngine.InputSystem;

public class SceneTransitionInput : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SceneTransitionManager transitionManager;

    [Header("Ambientes")]
    [SerializeField] private string firstScene = "SampleScene";
    [SerializeField] private string secondScene = "Dungeon";

    [Header("SpawnPoints")]
    [SerializeField] private string firstSpawn = "FromDungeon";
    [SerializeField] private string secondSpawn = "FromSample";
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            EventQueue.Enqueue(new EnvironmentChangedEvent("Dungeon", "FromSample"));
            EventQueue.Enqueue(new CameraModeChangedEvent(Assets.Scripts.CameraMode.SideView));

        }
        if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            EventQueue.Enqueue(new EnvironmentChangedEvent("SampleScene", "FromDungeon"));
            EventQueue.Enqueue(new CameraModeChangedEvent(Assets.Scripts.CameraMode.FollowMouse));
        }
    }
}
