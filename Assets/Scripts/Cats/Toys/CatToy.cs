using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    public enum CatTouch { None, RightPaw, BothPaws, Body }

    /// <summary>A household object a paw can set off. Subclasses say when, and what happens.</summary>
    public abstract class CatToy : MonoBehaviour, IRoundResettable
    {
        public static readonly List<CatToy> All = new List<CatToy>();
        [Tooltip("Horizontal reach of the paw, and how far above / below the cat the point may be.")]
        public float reach = 1.1f, up = 1.1f, down = 0.6f;
        public abstract string Verb { get; }
        public virtual Vector3 Point => transform.position + Vector3.up * 0.2f;
        /// <summary>The cat's clip for this toy; every one of them lands on frame 5.</summary>
        public virtual string Clip => "Swat";
        /// <summary>What touches <see cref="Point"/> at that moment.</summary>
        public virtual CatTouch Touch => CatTouch.RightPaw;
        /// <summary>For clips that land elsewhere: the frame, the speed, and how long the cat is busy.</summary>
        public virtual int Frame => 5;
        public virtual float Pace => 1.25f;
        public virtual float Lock => 0.3f;
        /// <summary>The cat turns its back on it: the tail does the work.</summary>
        public virtual bool Backwards => false;
        public abstract bool CanUse(PlayerCat cat);
        public abstract void Use(PlayerCat cat);

        protected static PainterBrain Painter => CatsRound.Instance != null ? CatsRound.Instance.painter : null;
        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);
        protected virtual void Start() => MatchStateController.Instance?.RegisterResettable(this);
        public virtual void ResetForRound(bool full) { }
    }
}
