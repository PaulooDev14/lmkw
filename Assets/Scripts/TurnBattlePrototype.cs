using Core.Events;
using Assets.Game.Events;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class TurnBattlePrototype : MonoBehaviour
{
    [Header("Teams")]
    public List<CombatActor> partyMembers = new();
    public List<CombatActor> enemyMembers = new();

    private BattleState _currentState = BattleState.Exploration;
    private List<CombatActor> _activePhaseActors = new();
    private int _currentActorIndex = 0;
    private int _selectedTargetIndex = 0;

    void Update()
    {
        if (Keyboard.current == null)
            return;

        if(Keyboard.current.bKey.wasPressedThisFrame)
        {
            if (_currentState == BattleState.Exploration)
                StartBattle();
            else
                EndBattle();
        }

        if(_currentState == BattleState.PlayerTurn)
        {
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
                CycleTarget(1);

            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
                CycleTarget(-1);

            if (Keyboard.current.enterKey.wasPressedThisFrame)
                NextTurnInBlock();

        }
        else if(_currentState == BattleState.EnemyTurn)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame)
                NextTurnInBlock();
        }
    }

    public void StartBattle() => StartPlayerPhase();

    public void StartPlayerPhase()
    {
        _activePhaseActors = partyMembers.Where(p => p != null && p.IsAlive).ToList();
        if (_activePhaseActors.Count == 0)
        {
            EndBattle();
            return;
        }
        _currentState = BattleState.PlayerTurn;
        _currentActorIndex = 0;
        EventQueue.Enqueue(new BattleStateChangedEvent(BattleState.PlayerTurn));
        ActiveCurrentActor();
    }

    public void StartEnemyPhase()
    {
        _activePhaseActors = enemyMembers.Where(e => e != null && e.IsAlive).ToList();
        if(_activePhaseActors.Count == 0)
        {
            EndBattle();
            return;
        }
        _currentState = BattleState.EnemyTurn;
        _currentActorIndex = 0;
        EventQueue.Enqueue(new BattleStateChangedEvent(BattleState.EnemyTurn));
        ActiveCurrentActor();
    }
    
    private void ActiveCurrentActor()
    {
        CombatActor actor = _activePhaseActors[_currentActorIndex];
        if(_currentState == BattleState.PlayerTurn)
        {
            var aliveEnemies = GetAliveEnemies();
            if(aliveEnemies.Count == 0)
            {
                EndBattle();
                return;
            }

            _selectedTargetIndex = Mathf.Clamp(_selectedTargetIndex, 0, aliveEnemies.Count - 1);
            CombatActor target = aliveEnemies[_selectedTargetIndex];

            EventQueue.Enqueue(new TurnActorFocusEvent(actor.GetCameraAnchor(), target.GetCameraAnchor()));
            Debug.Log($"[Fase da Party - {_currentActorIndex + 1}/{_activePhaseActors.Count}] Vez de {actor.actorName} | Mirando em {target.actorName}");
        }
        else if(_currentState == BattleState.EnemyTurn)
        {
            var aliveAllies = GetAliveAllies();
            if(aliveAllies.Count == 0)
            {
                EndBattle();
                return;
            }

            CombatActor targetAlly = aliveAllies[Random.Range(0, aliveAllies.Count)];

            EventQueue.Enqueue(new TurnActorFocusEvent(actor.GetCameraAnchor(), targetAlly.GetCameraAnchor()));
            Debug.Log($"[Fase Inimiga - {_currentActorIndex + 1}/{_activePhaseActors.Count}] {actor.actorName} atacando {targetAlly.actorName}!");
        }
    }

    public void NextTurnInBlock()
    {
        _currentActorIndex++;

        while(_currentActorIndex < _activePhaseActors.Count && !_activePhaseActors[_currentActorIndex].IsAlive)
        {
            _currentActorIndex++;
        }

        if(_currentActorIndex < _activePhaseActors.Count)
        {
            ActiveCurrentActor();
        }
        else
        {
            if (_currentState == BattleState.PlayerTurn)
                StartEnemyPhase();
            else
                StartPlayerPhase();
        }
    }

    private void CycleTarget(int step)
    {
        var aliveEnemies = GetAliveEnemies();
        if (aliveEnemies.Count <= 1) return;

        _selectedTargetIndex = (_selectedTargetIndex + step + aliveEnemies.Count) % aliveEnemies.Count;
        CombatActor newTarget = aliveEnemies[_selectedTargetIndex];
        EventQueue.Enqueue(new TurnAimTargetChangedEvent(newTarget.GetCameraAnchor()));
    }

    public void EndBattle()
    {
        _currentState = BattleState.Exploration;
        EventQueue.Enqueue(new BattleStateChangedEvent(BattleState.Exploration));
        Debug.Log("[Batalha encerrada]");
    }

    private List<CombatActor> GetAliveEnemies() => enemyMembers.Where(p => p != null && p.IsAlive).ToList();
    private List<CombatActor> GetAliveAllies() => partyMembers.Where(p => p != null && p.IsAlive).ToList();
}
