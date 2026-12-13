using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>세 부서의 공통 정보 (마스터 기획서 §16, §22–25). 전시실 번호는 공간 식별 번호이며 순서를 강제하지 않는다.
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
        public string role;        // 감각 인증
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
            id = "Weight", number = 1, code = "WEIGHT", titleKr = "무게를 팝니다", titleEn = "WEIGHT FOR SALE", tagline = "상품 무게 감별  ·  전시 모듈 01", themeKr = "감각", themeEn = "PERCEPTION", deptEn = "WEIGHT DISTRIBUTION DEPARTMENT", deptKr = "무게 유통 부서",
            role = "무게 정보 기록", task = "마지막 전시에 필요한 무게 정보를 위해 상품의 무게를 감별하십시오.",
            module = "WEIGHT MODULE", moduleKr = "무게 모듈", exhibition = MuseumPalette.Exhibition.Weight
        };
        public static readonly ExhibitionInfo Body = new ExhibitionInfo
        {
            id = "Body", number = 2, code = "BODY", titleKr = "기본 사양", titleEn = "BASIC SPEC", tagline = "귀하의 기본 사양을 확인해 드립니다.", themeKr = "신체", themeEn = "EMBODIMENT", deptEn = "BODY EXTENSION DEPARTMENT", deptKr = "신체 확장 부서",
            role = "신규 신체 확장 프로그램 참가자", task = "지급받은 신체 확장 장치로 조립 업무를 수행하십시오.",
            module = "BODY RECORD", moduleKr = "신체 기록", exhibition = MuseumPalette.Exhibition.Body
        };
        public static readonly ExhibitionInfo Ability = new ExhibitionInfo
        {
            id = "Ability", number = 2, code = "ABILITY", titleKr = "내 손이 미리 알고 있었다", titleEn = "TALENT GUARANTEE", tagline = "반응 기록  ·  날아오는 공 잡기  ·  전시 모듈 02", themeKr = "자아", themeEn = "AGENCY", deptEn = "ABILITY TESTING DEPARTMENT", deptKr = "능력 검정 부서",
            role = "반응 기록 수집", task = "마지막 전시에 필요한 반응 기록을 위해 버튼을 누르고 날아오는 공을 잡으십시오.",
            module = "ABILITY MODULE", moduleKr = "능력 모듈", exhibition = MuseumPalette.Exhibition.Ability
        };
        public static readonly ExhibitionInfo DoNothing = new ExhibitionInfo
        {
            id = "DoNothing", number = 3, code = "DO NOTHING", titleKr = "잠시만 기다려 주십시오", titleEn = "PLEASE WAIT", tagline = "기록 안정화  ·  60초 대기  ·  전시 모듈 03", themeKr = "의지", themeEn = "VOLITION", deptEn = "WAITING MANAGEMENT DEPARTMENT", deptKr = "대기 관리 부서",
            role = "기록 안정화 절차", task = "전시 기록을 안정화하기 위해 지정된 위치에서 60초 동안 정면의 화면을 바라보십시오.",
            module = "DO NOTHING MODULE", moduleKr = "대기 모듈", exhibition = MuseumPalette.Exhibition.DoNothing
        };

        public static readonly IReadOnlyList<ExhibitionInfo> All = new[] { Weight, Ability, DoNothing };

        public static ExhibitionInfo Get(string id)
        {
            foreach (var e in All) if (e.id == id) return e;
            return null;
        }
    }
}
