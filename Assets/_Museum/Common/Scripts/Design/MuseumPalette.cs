using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// Design tokens from Docs/DESIGN_GUIDELINES.md. Do not hardcode HEX colors elsewhere.
    /// </summary>
    public static class MuseumPalette
    {
        // Base (60% base / 30% secondary / 10% accent)
        public static readonly Color Ivory     = Hex("#F2F1ED"); // background
        public static readonly Color LightGray = Hex("#D9D9D9"); // secondary background
        public static readonly Color Charcoal  = Hex("#262626"); // main text, buttons
        public static readonly Color Black     = Hex("#111111"); // emphasis text

        // Exhibition accents
        public static readonly Color Weight    = Hex("#C98E43"); // 01 감각
        public static readonly Color Body      = Hex("#547EA6"); // 02 신체
        public static readonly Color Ability   = Hex("#648E79"); // 03 능력
        public static readonly Color DoNothing = Hex("#C35D58"); // 04 의지

        // Semantic (always pair with text/icon, never color alone)
        public static readonly Color Success   = Hex("#39845F");
        public static readonly Color Warning   = Hex("#D6A43B");
        public static readonly Color Error     = Hex("#D44B4B");

        // Environment (space) — from interior references: raw concrete gallery + cool gray corridor.
        // UI panels stay on the Base palette (Ivory placards on concrete).
        public static readonly Color ConcreteWall    = Hex("#B0AEA9");
        public static readonly Color ConcreteDark    = Hex("#7E7D7A");
        public static readonly Color FloorPolished   = Hex("#A9ABAE");
        public static readonly Color CeilingPanel    = Hex("#F3F4F5");
        public static readonly Color CorridorWall    = Hex("#C3C8D0");
        public static readonly Color CorridorFloor   = Hex("#A3AAB5");
        public static readonly Color CorridorCeiling = Hex("#5F6672");
        public static readonly Color DoorSteel       = Hex("#A7AAAE");
        public static readonly Color LightCoolWhite  = Hex("#F4F7FF"); // ~6500K

        // 04 DO NOTHING — THE WAITING DEPARTMENT (기획서 04 §6.2)
        public static readonly Color WaitingWall   = Hex("#D9DFDF"); // 벽 기본색
        public static readonly Color WaitingFloor  = Hex("#929FA3"); // 바닥
        public static readonly Color WaitingFrame  = Hex("#344249"); // 문·설비 프레임
        public static Color TemptationRed => SignalRed;                // 유혹 버튼 = Interaction Color (공통 디자인 수정 §7)

        // (구) 03 ABILITY 버튼 색 → 공통 Interaction Color로 통일. 이름만 호환용으로 남김.
        public static Color ButtonRed => SignalRed;
        public static Color ButtonYellow => SignalYellow;
        public static Color ButtonGreen => SignalGreen;
        public static Color ButtonBlue => SignalBlue;

        // INTERACTION COLOR (공통 디자인 시스템 수정): 직접 조작하는 게임 오브젝트 전용 원색 — 버튼·큐브·공·타깃·레버·스위치.
        // 전시실 컬러(Weight/Body/Ability/DoNothing)는 공간 정체성에만, 상태(성공/오류/경고)는 Semantic만. 항상 라벨/기호와 함께.
        public static readonly Color SignalRed    = Hex("#E53935");
        public static readonly Color SignalYellow = Hex("#EBC52F");
        public static readonly Color SignalGreen  = Hex("#45B34A");
        public static readonly Color SignalBlue   = Hex("#3478CE");

        // 공통 인터랙션 원색 (기획서 01 §5.3): 물리 버튼·일반 상품·배송 슬롯 식별. 항상 라벨/기호와 함께.
        public static readonly Color SignalRed    = Hex("#E53935");
        public static readonly Color SignalYellow = Hex("#EBC52F");
        public static readonly Color SignalGreen  = Hex("#45B34A");
        public static readonly Color SignalBlue   = Hex("#3478CE");

        public enum Exhibition { Weight, Body, Ability, DoNothing }
        public enum Signal { Red, Yellow, Green, Blue }

        public static Color SignalColor(Signal s)
        {
            switch (s)
            {
                case Signal.Red: return SignalRed;
                case Signal.Yellow: return SignalYellow;
                case Signal.Green: return SignalGreen;
                default: return SignalBlue;
            }
        }

        public static Color Accent(Exhibition e)
        {
            switch (e)
            {
                case Exhibition.Weight:  return Weight;
                case Exhibition.Body:    return Body;
                case Exhibition.Ability: return Ability;
                default:                 return DoNothing;
            }
        }

        /// <summary>Disabled state: lower saturation, keep readable.</summary>
        public static Color Desaturate(Color c, float amount = 0.7f)
        {
            float g = c.grayscale;
            return Color.Lerp(c, new Color(g, g, g, c.a), amount);
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
