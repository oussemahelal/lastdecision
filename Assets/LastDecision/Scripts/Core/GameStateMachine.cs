using System;
using UnityEngine;

namespace LastDecision.Core
{
    public enum GameState
    {
        Boot,
        Loading,
        Playing,
        Interacting
    }

    /// <summary>
    /// The single source of truth for what the game is doing. Systems check <see cref="Current"/>
    /// or listen to <see cref="StateChanged"/> instead of tracking their own modes.
    /// </summary>
    public sealed class GameStateMachine
    {
        public event Action<GameState, GameState> StateChanged;

        public GameState Current { get; private set; } = GameState.Boot;

        public bool CanTransitionTo(GameState next) => (Current, next) switch
        {
            (GameState.Boot, GameState.Loading) => true,
            (GameState.Loading, GameState.Playing) => true,
            (GameState.Playing, GameState.Loading) => true,
            (GameState.Playing, GameState.Interacting) => true,
            (GameState.Interacting, GameState.Playing) => true,
            _ => false
        };

        public bool TryTransitionTo(GameState next)
        {
            if (!CanTransitionTo(next))
            {
                Debug.LogWarning($"GameStateMachine: transition {Current} -> {next} is not allowed.");
                return false;
            }

            GameState previous = Current;
            Current = next;
            StateChanged?.Invoke(previous, next);
            return true;
        }
    }
}
