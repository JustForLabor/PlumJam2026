using System;
using Game.Core;

namespace Game.UI
{
    [Flags] public enum UiScreen { None=0, Menu=1, Hud=2, Pause=4, Result=8 }
    public static class UiScreenRules
    {
        public static UiScreen Resolve(GameState state)
        {
            switch(state)
            {
                case GameState.Boot:return UiScreen.None;
                case GameState.Menu:return UiScreen.Menu;
                case GameState.Playing:return UiScreen.Hud;
                case GameState.Paused:return UiScreen.Hud|UiScreen.Pause;
                case GameState.GameOver:return UiScreen.Result;
                default:throw new ArgumentOutOfRangeException(nameof(state));
            }
        }
    }
}
