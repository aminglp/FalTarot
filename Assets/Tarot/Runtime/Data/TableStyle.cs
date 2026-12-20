using UnityEngine;
using TMPro;
namespace Tarot.Game
{
    [System.Serializable]
    public sealed class SelectionStyle
    {
        public Rect landscape = new Rect(.055f, .165f, .89f, .633f);
        public Rect portrait = new Rect(.026f, .205f, .948f, .56f);
        [Range(.09f, .32f)] public float gutter = .135f;
        [Range(0, .35f)] public float bend = .24f;
        [Range(0, 6)] public float roll = 3.2f;
        [Range(0, 12)] public float pitch = 5;
        [Range(.1f, .28f)] public float maxHeight = .204f;
        [Header("Tray settings (landscape, portrait)")]
        public Vector2 trayWidth = new Vector2(.42f, .89f);
        public Vector2 trayY = new Vector2(.895f, .825f);
        public Vector2 trayHeight = new Vector2(.119f, .085f);
    }

    [CreateAssetMenu(menuName = "Tarot/Style")]
    public sealed class TableStyle : ScriptableObject
    {
        public Texture2D tent, portrait, table, tableTall, back;
        [Header("Salon")]
        public Texture2D salon, salonTall, seer, blink, gesture, tableLeft;
        public Vector2 seerHeight = new Vector2(.521f, .486f);
        public Vector2 seerBottom = new Vector2(.677f, .646f);
        public float pointerReach = .392f;
        public Material print, backdrop, orb, shadow, metal;
        public TMP_FontAsset body, persian, heading;
        public Sprite panel, pill, gold;
        public Color cream = new Color32(255, 239, 213, 255), goldInk = new Color32(255, 217, 141, 255),
                     ink = new Color32(50, 20, 45, 255);
        public Color panelTint = new Color32(29, 15, 49, 252), buttonTint = new Color32(34, 17, 51, 234);
        [Header("Card dimensions relative to height")]
        [Range(.4f, .8f)]
        public float aspect = .59f;
        [Range(.005f, .06f)]
        public float thickness = .032f, corner = .033f;
        public int stackLayers = 4;
        public SelectionStyle selection = new SelectionStyle();
        [Header("Screen fractions")]
        public float mobileRatio = .91f, tableDepth = 14, fieldOfView = 34;
        public Vector2 fanSpan = new Vector2(.48f, .65f), fanSize = new Vector2(.231f, .20f);
        public float fanBend = .13f, fanTilt = 23, fanPitch = 28, fanYaw = 6;
        public float homeY = .58f, drawY = .54f, pileY = .59f, spreadY = .445f, miniY = .282f;
        public float spreadHeight = .48f, cardHeight = .313f, miniHeight = .18f;
        public float orbY = .338f, orbRadius = .107f, orbPortraitY = .316f;
        public int baseCanvasHeight = 900, portraitWidth = 510;
        public float textScale = 1;
        [Header("Pedestal cross section (radius, height)")]
        [Min(16)]
        public int segments = 96;
        public Vector2[] profile = { new Vector2(.27f, -.375f),  new Vector2(.365f, -.378f),
                                     new Vector2(.38f, -.398f),  new Vector2(.35f, -.414f),
                                     new Vector2(.31f, -.425f),  new Vector2(.28f, -.456f),
                                     new Vector2(.34f, -.464f),  new Vector2(.34f, -.478f),
                                     new Vector2(.29f, -.49f),   new Vector2(.275f, -.548f),
                                     new Vector2(.35f, -.558f),  new Vector2(.415f, -.568f),
                                     new Vector2(.433f, -.585f), new Vector2(.432f, -.60f),
                                     new Vector2(.385f, -.61f),  new Vector2(0, -.61f) };
    }
}
