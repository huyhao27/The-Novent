using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Novent.UI.Theme
{
    /// <summary>
    /// Every colour, font, size and frame sprite of the UI. Reskin by editing this asset and the
    /// widget prefabs; code only ever names roles. Defaults are the look of the web demo.
    /// </summary>
    [CreateAssetMenu(menuName = "Novent/UI/Theme", fileName = "UiTheme")]
    public sealed class UiTheme : ScriptableObject
    {
        /// <summary>A plain white square; made by the prefab builder.</summary>
        public const string FlatSprite = "Flat";

        /// <summary>A plain white ring for round gauges; made by the prefab builder.</summary>
        public const string NeedleSprite = "Needle";

        public const string DashSprite = "Dash";

        public const string StripeSprite = "Stripe";

        public const string RingSprite = "Ring";

        [SerializeField] private List<ColorEntry> _colors = DefaultColors();

        [SerializeField] private List<TextStyleEntry> _textStyles = DefaultTextStyles();

        [Tooltip("Frames, buttons, badges and gauges. Filled by Novent/UI/Rebuild Prefabs.")]
        [SerializeField] private List<SpriteEntry> _sprites = new();

        [Tooltip("TMP sprite asset with the TALLY coin named TALLY.")]
        [SerializeField] private TMP_SpriteAsset _tallySprites;

        [Tooltip("Ids the UI shows that the visual catalog knows under another name.")]
        [SerializeField] private List<IconAlias> _iconAliases = DefaultAliases();

        [Tooltip("Seconds a pressed or appearing element takes to move. 0 with reduced motion.")]
        [SerializeField] private float _motionSeconds = 0.12f;

        private readonly Dictionary<ColorRole, Color> _colorByRole = new();
        private readonly Dictionary<string, Sprite> _spriteByName = new();
        private readonly Dictionary<string, string> _aliasById = new();
        private bool _isIndexed;

        public float MotionSeconds => _motionSeconds;

        public TMP_SpriteAsset TallySprites => _tallySprites;

        public Color Color(ColorRole role)
        {
            Index();
            // Magenta like Unity's missing shader: a role without a colour must be seen, not guessed.
            return _colorByRole.TryGetValue(role, out var color) ? color : UnityEngine.Color.magenta;
        }

        public TextStyleEntry Text(TextStyle style)
        {
            for (var i = 0; i < _textStyles.Count; i++)
            {
                if (_textStyles[i].Style == style)
                {
                    return _textStyles[i];
                }
            }
            return new TextStyleEntry(style, 22f);
        }

        /// <summary>Null when the art is not there; callers then draw a flat colour.</summary>
        public Sprite Sprite(string spriteName)
        {
            Index();
            return !string.IsNullOrEmpty(spriteName) && _spriteByName.TryGetValue(spriteName, out var sprite) ? sprite : null;
        }

        public string ArtIdOf(string id)
        {
            Index();
            return id != null && _aliasById.TryGetValue(id, out var artId) ? artId : id;
        }

        private void OnValidate()
        {
            _isIndexed = false;
        }

        private void OnEnable()
        {
            _isIndexed = false;
        }

        private void Index()
        {
            if (_isIndexed)
            {
                return;
            }
            _isIndexed = true;
            _colorByRole.Clear();
            foreach (var entry in _colors)
            {
                _colorByRole[entry.Role] = entry.Color;
            }
            _spriteByName.Clear();
            foreach (var entry in _sprites)
            {
                if (!string.IsNullOrEmpty(entry.Name) && entry.Sprite != null)
                {
                    _spriteByName[entry.Name] = entry.Sprite;
                }
            }
            _aliasById.Clear();
            foreach (var alias in _iconAliases)
            {
                if (!string.IsNullOrEmpty(alias.Id))
                {
                    _aliasById[alias.Id] = alias.ArtId;
                }
            }
        }

        private static List<ColorEntry> DefaultColors()
        {
            return new List<ColorEntry>
            {
                Entry(ColorRole.Background, 0x12, 0x12, 0x36),
                Entry(ColorRole.Panel, 0x1B, 0x20, 0x50),
                Entry(ColorRole.Cell, 0x25, 0x2F, 0x63),
                Entry(ColorRole.Cream, 0xF3, 0xEF, 0xE6),
                Entry(ColorRole.Ink, 0x1D, 0x20, 0x45),
                Entry(ColorRole.InkSecondary, 0x56, 0x5A, 0x80),
                Entry(ColorRole.InkMissing, 0xB3, 0x26, 0x1E),
                Entry(ColorRole.InkEnough, 0x17, 0x6B, 0x58),
                Entry(ColorRole.Border, 0x4E, 0x5A, 0x8A),
                Entry(ColorRole.ButtonBorder, 0x7C, 0x8A, 0xC4),
                Entry(ColorRole.Text, 0xEA, 0xF1, 0xFF),
                Entry(ColorRole.TextSecondary, 0xAA, 0xB6, 0xDC),
                Entry(ColorRole.Accent, 0xF2, 0x6B, 0x1D),
                Entry(ColorRole.Oxygen, 0x62, 0xDD, 0xEB),
                Entry(ColorRole.Warning, 0xFF, 0xF0, 0x8A),
                Entry(ColorRole.Danger, 0xFF, 0x6B, 0x6B),
                Entry(ColorRole.Good, 0x6F, 0xDD, 0xA0),
                Entry(ColorRole.Locked, 0x7F, 0x89, 0xAD),
                Entry(ColorRole.Scrim, 0x12, 0x12, 0x36, 0xDB),
                Entry(ColorRole.HudBack, 0x12, 0x12, 0x36, 0xC2),
                Entry(ColorRole.MapBack, 0x0E, 0x10, 0x30),
                Entry(ColorRole.White, 0xFF, 0xFF, 0xFF),
                Entry(ColorRole.Clear, 0xFF, 0xFF, 0xFF, 0x00),
                Entry(ColorRole.PlayerViet, 0xF2, 0x6B, 0x1D),
                Entry(ColorRole.PlayerNiamh, 0xD6, 0x2F, 0x9B)
            };
        }

        private static ColorEntry Entry(ColorRole role, byte r, byte g, byte b, byte a = 0xFF)
        {
            return new ColorEntry(role, new Color32(r, g, b, a));
        }

        private static List<IconAlias> DefaultAliases()
        {
            return new List<IconAlias>
            {
                new("DL-G01/live", "LIV-111"),
                new("DL-G02/live", "LIV-112"),
                new("DL-G04/live", "LIV-113"),
                new("DL-G05/live", "LIV-114"),
                new("DL-G01/dead", "SMP-111"),
                new("DL-G02/dead", "SMP-112"),
                new("DL-G04/dead", "SMP-113"),
                new("DL-G05/dead", "SMP-114"),
                new("Oxygen", "UPG-OXY-1"),
                new("Cargo", "UPG-BAG-1"),
                new("Thruster", "UPG-THR-1"),
                new("Suit", "UPG-ENV-1"),
                new("evening/trade", "ILL_EveningTrade"),
                new("evening/night", "ILL_EveningNightRun"),
                new("evening/sleep", "ILL_EveningSleep"),
                new("scene/UI-05", "ILL_Hibernation"),
                new("map/You", "UI_Map_Self_Viet"),
                new("map/Home", "UI_Map_Home"),
                new("map/Entrance", "UI_Map_Entrance"),
                new("map/BeaconOn", "UI_Map_Beacon_On"),
                new("map/BeaconOff", "UI_Map_Beacon_Off"),
                new("map/Cache", "UI_Map_OxygenCache"),
                new("map/NookOpen", "UI_Map_Nook_1"),
                new("map/NookClosed", "UI_Map_Nook_1_Row")
            };
        }

        /// <summary>Letter size on key caps, px at 1080p.</summary>
        public const float KeySize = 20f;

        private static List<TextStyleEntry> DefaultTextStyles()
        {
            return new List<TextStyleEntry>
            {
                new(TextStyle.Body, 22f),
                new(TextStyle.Strong, 22f),
                new(TextStyle.Small, 20f),
                new(TextStyle.Heading, 30f),
                new(TextStyle.Title, 42f),
                new(TextStyle.Number, 56f),
                new(TextStyle.Button, 26f),
                new(TextStyle.Dialogue, 32f),
                new(TextStyle.Key, KeySize)
            };
        }
    }
}
