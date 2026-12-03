using UnityEngine;
using Assets.Scripts;
using Core.Events;
namespace Assets.Game.Events
{
    public enum BattleState
    {
        Exploration,
        PlayerTurn,
        EnemyTurn,
        Victory,
        Defeat
    }

    public readonly struct BattleStateChangedEvent : IEvent
    {
        public readonly BattleState NewState;
        public BattleStateChangedEvent(BattleState newState) => NewState = newState;
    }


    public readonly struct TurnActorFocusEvent : IEvent
    {
        public readonly Transform Actor;
        public readonly Transform AimTarget;
        public readonly bool LookFromFront;

        public TurnActorFocusEvent(Transform actor, Transform aimTarget = null, bool lookFromFront = false)
        {
            Actor = actor;
            AimTarget = aimTarget;
            LookFromFront = lookFromFront;
        }
    }

    public readonly struct TurnAimTargetChangedEvent : IEvent
    {
        public readonly Transform NewTarget;
        public TurnAimTargetChangedEvent(Transform newTarget) => NewTarget = newTarget;
    }


    public readonly struct CameraModeChangedEvent : IEvent
    {
        public readonly CameraMode Mode;
        public CameraModeChangedEvent(CameraMode mode) => Mode = mode;
    }
}

