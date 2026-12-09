using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>네 부서의 공통 정보 (마스터 기획서 §16, §22–25). 전시실 번호는 공간 식별 번호이며 순서를 강제하지 않는다.
    /// 공개 제목(titleKr/titleEn/tagline)은 서비스형 이름으로 게임의 핵심을 숨기고, 실제 주제(themeKr/themeEn)는 진실의 방에서만 공개한다.
    /// id·code·씬 이름·기록 키는 변경하지 않는다.</summary>
    public sealed class ExhibitionInfo
    {
        public string id;          // Weight, Body, Ability, DoNothing
        public int number;         // 1..4
        public string code;        // 내부 식별 코드 WEIGHT, BODY, ABILITY, DO NOTHING (로그·기록 키 — 공개 사인에는 titleEn 사용)
        public string titleKr;     // 공개 제목 (중앙홀 문·부서 사인·입장 패널·목록): 무게를 팝니다
        public string titleEn;     // 공개 영문 제목: WEIGHT FOR SALE
        public string tagline;     // 공개 안내 문구 — 핵심 조작·심리학적 의도를 미리 드러내지 않는다
        public string themeKr;     // 실제 전시 주제 (진실의 방에서만 공개): 감각
        public string themeEn;     // SENSATION
        public string deptEn;      // WEIGHT DISTRIBUTION DEPARTMENT
        public string deptKr;      // 무게 유통 부서
        public string role;        // 임시 상품 감별 직원
        public string task;        // YOUR TASK
        public string module;      // SENSATION RECORD
        public string moduleKr;    // 감각 기록
        public MuseumPalette.Exhibition exhibition;
        public Color Color => MuseumPalette.Accent(exhibition);
        public string Number => number.ToString("00");
    }

    public static class MuseumExhibitions
    {
        public static readonly ExhibitionInfo Weight = new ExhibitionInfo
        {
            id = "Weight", number = 1, code = "WEIGHT", titleKr = "무게를 팝니다", titleEn = "WEIGHT FOR SALE", tagline = "고객이 원하는 무게를 감별해 드립니다.", themeKr = "감각", themeEn = "PERCEPTION", deptEn = "WEIGHT DISTRIBUTION DEPARTMENT", deptKr = "무게 유통 부서",
            role = "임시 상품 감별 직원", task = "상품의 무게를 확인하고 고객의 주문을 처리하십시오.",
            module = "SENSATION RECORD", moduleKr = "감각 기록", exhibition = MuseumPalette.Exhibition.Weight
        };
        public static readonly ExhibitionInfo Body = new ExhibitionInfo
        {
            id = "Body", number = 2, code = "BODY", titleKr = "신체를 대여합니다", titleEn = "BODY RENTAL", tagline = "귀하에게 필요한 신체를 제공해 드립니다.", themeKr = "신체", themeEn = "EMBODIMENT", deptEn = "BODY EXTENSION DEPARTMENT", deptKr = "신체 확장 부서",
            role = "신규 신체 확장 프로그램 참가자", task = "지급받은 신체 확장 장치로 조립 업무를 수행하십시오.",
            module = "BODY RECORD", moduleKr = "신체 기록", exhibition = MuseumPalette.Exhibition.Body
        };
        public static readonly ExhibitionInfo Ability = new ExhibitionInfo
        {
            id = "Ability", number = 3, code = "ABILITY", titleKr = "재능을 보증합니다", titleEn = "TALENT GUARANTEE", tagline = "귀하의 능력을 확인하고 인증해 드립니다.", themeKr = "자아", themeEn = "AGENCY", deptEn = "ABILITY TESTING DEPARTMENT", deptKr = "능력 검정 부서",
            role = "능력 검정 응시자", task = "능력 검정을 수행하고 검정 기록을 발급받으십시오.",
            module = "ABILITY RECORD", moduleKr = "능력 기록", exhibition = MuseumPalette.Exhibition.Ability
        };
        public static readonly ExhibitionInfo DoNothing = new ExhibitionInfo
        {
            id = "DoNothing", number = 4, code = "DO NOTHING", titleKr = "잠시만 기다려 주십시오", titleEn = "PLEASE WAIT", tagline = "곧 다음 안내가 제공될 예정입니다.", themeKr = "의지", themeEn = "VOLITION", deptEn = "WAITING MANAGEMENT DEPARTMENT", deptKr = "대기 관리 부서",
            role = "무행동 유지 업무 담당자", task = "정해진 시간 동안 아무것도 하지 마십시오.",
            module = "WILL RECORD", moduleKr = "의지 기록", exhibition = MuseumPalette.Exhibition.DoNothing
        };

        public static readonly IReadOnlyList<ExhibitionInfo> All = new[] { Weight, Body, Ability, DoNothing };

        public static ExhibitionInfo Get(string id)
        {
            foreach (var e in All) if (e.id == id) return e;
            return null;
        }
    }
}
