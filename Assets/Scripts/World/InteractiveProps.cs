using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Anything the Painter can [E] at. Prompt returns null when there is nothing to say.</summary>
    public interface IInteractable
    {
        string GetPrompt(PainterToolSystem painter);
        bool CanInteract(PainterToolSystem painter);
        float HoldSeconds { get; }
        void Interact(PainterToolSystem painter);
    }

}
