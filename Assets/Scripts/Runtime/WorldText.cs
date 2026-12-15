using UnityEngine;

namespace Civ
{
    /// <summary>Korean 3D text (signs) built at runtime from the OS font, since dynamic OS fonts can't be serialized.</summary>
    public class WorldText : MonoBehaviour
    {
        [TextArea] public string text = "";
        public float characterSize = 0.1f;
        public Color color = Color.white;
        [Tooltip("Depth-tested text material (Civ/WorldText). Falls back to the font material.")]
        public Material material;

        void Start()
        {
            var font = GameFont.Get();
            var tm = gameObject.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 96;
            tm.characterSize = characterSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            var mr = GetComponent<MeshRenderer>();
            if (material)
            {
                var m = new Material(material) { mainTexture = font.material.mainTexture };
                mr.sharedMaterial = m;
                // the dynamic font atlas can be rebuilt when new glyphs are added
                Font.textureRebuilt += f => { if (f == font && m) m.mainTexture = font.material.mainTexture; };
            }
            else mr.sharedMaterial = font.material;
        }
    }
}
