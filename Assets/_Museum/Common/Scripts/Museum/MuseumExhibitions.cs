using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>네 부서의 공통 정보 (마스터 기획서 §16, §22–25). 전시실 번호는 공간 식별 번호이며 순서를 강제하지 않는다.</summary>
    public sealed class ExhibitionInfo
    {
        public string id;          // Weight, Body, Ability, DoNothing
        public int number;         // 1..4
        public string code;        // WEIGHT, BODY, ABILITY, DO NOTHING
        public string titleKr;     // 무게를 팝니다
        public string deptEn;      // SENSATION DEPARTMENT
        public string deptKr;      // 감각 유통 부서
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
            id = "Weight", number = 1, code = "WEIGHT", titleKr = "무게를 팝니다", deptEn = "SENSATION DEPARTMENT", deptKr = "감각 유통 부서",
            role = "임시 상품 감별 직원", task = "상품의 무게를 확인하고 고객의 주문을 처리하십시오.",
            module = "SENSATION RECORD", moduleKr = "감각 기록", exhibition = MuseumPalette.Exhibition.Weight
        };
        public static readonly ExhibitionInfo Body = new ExhibitionInfo
        {
            id = "Body", number = 2, code = "BODY", titleKr = "내 몸은 몇 개까지 가능할까?", deptEn = "BODY EXTENSION DEPARTMENT", deptKr = "신체 확장 부서",
            role = "신규 신체 확장 프로그램 참가자", task = "지급받은 신체 확장 장치로 조립 업무를 수행하십시오.",
            module = "BODY RECORD", moduleKr = "신체 기록", exhibition = MuseumPalette.Exhibition.Body
        };
        public static readonly ExhibitionInfo Ability = new ExhibitionInfo
        {
            id = "Ability", number = 3, code = "ABILITY", titleKr = "내 손이 먼저 알고 있었다", deptEn = "ABILITY CERTIFICATION DEPARTMENT", deptKr = "능력 인증 부서",
            role = "능력 인증 시험 응시자", task = "능력 인증 시험을 수행하고 능력 인증 기록을 발급받으십시오.",
            module = "ABILITY RECORD", moduleKr = "능력 기록", exhibition = MuseumPalette.Exhibition.Ability
        };
        public static readonly ExhibitionInfo DoNothing = new ExhibitionInfo
        {
            id = "DoNothing", number = 4, code = "DO NOTHING", titleKr = "아무것도 하지 않는 게임", deptEn = "INACTIVITY CONTROL DEPARTMENT", deptKr = "무행동 관리 부서",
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
