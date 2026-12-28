using System;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>What a prop allows, written in Blender as custom properties and filled in on import (RetroFlatAImporter).</summary>
    public class PropTags : MonoBehaviour
    {
        public string[] interact = Array.Empty<string>();
        [Tooltip("light = one cat carries it, medium = one cat pushes it, heavy = two cats or a lever, static")]
        public string massClass = "static";
        [Range(0, 3)] public int noiseLevel;
        [Tooltip("floor, low, mid, high, top")]
        public string heightTier = "floor";
        public string[] variants = Array.Empty<string>();
        public string room = "";

        public bool Can(string verb) => Array.IndexOf(interact, verb) >= 0;
    }
}
