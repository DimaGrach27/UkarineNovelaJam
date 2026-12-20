using System;
using ReflectionOfAmber.Scripts.GlobalProject.Translator;
using UnityEngine;

namespace ReflectionOfAmber.Scripts.GameScene
{
    public enum UIHighlightId { None = 0, Camera = 1, Health = 2, Notebook = 3 }

    public enum InfoTextPosition
    {
        Center, Top, Bottom, Left, Right,
        AboveTarget, BelowTarget, LeftOfTarget, RightOfTarget
    }

    [Serializable]
    public class InfoPage
    {
        public TranslatorKeys text;
        [Tooltip("Relative positions use the first available target.")]
        public UIHighlightId[] highlights;
        public InfoTextPosition position;
        public Vector2 offset;
    }
}
