using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    [CreateAssetMenu(menuName = "Mallow/Game Data Catalog")]
    public sealed class GameDataCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class VisualBinding
        {
            public string Id;
            public Texture2D Texture;
        }

        [SerializeField] private TextAsset tables;
        [SerializeField] private VisualBinding[] visuals;

        public TextAsset Tables => tables;
        public IReadOnlyList<VisualBinding> Visuals => visuals;

#if UNITY_EDITOR
        public void Configure(TextAsset source, VisualBinding[] bindings)
        {
            tables = source;
            visuals = bindings;
        }
#endif
    }
}
