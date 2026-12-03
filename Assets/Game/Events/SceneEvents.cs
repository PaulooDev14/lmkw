using Core.Events;
using UnityEngine;

namespace Assets.Game.Events
{
    public readonly struct EnvironmentChangedEvent : IEvent
    {
        public readonly string TargetScene;
        public readonly string SpawnPoint;

        public EnvironmentChangedEvent(string targetScene, string spawnPoint)
        {
            TargetScene = targetScene;
            SpawnPoint = spawnPoint;
        }
    }

    public readonly struct CinemathicBarsEvent : IEvent
    {
        public readonly bool Activate;
        public readonly float CustomHeight;
        public readonly float CustomDuration;

        public CinemathicBarsEvent(bool activate, float customHeight = -1f, float customDuration = -1f)
        {
            Activate = activate;
            CustomHeight = customHeight;
            CustomDuration = customDuration;
        }
    }
}
