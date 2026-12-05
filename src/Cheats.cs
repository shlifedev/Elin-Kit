using System;
using System.Linq;
using UnityEngine;

namespace ElinDevTools {
    public sealed partial class Lab {
        const string FlatFieldId = "local.elin.devtools.flat";
        Vector2 cheatScroll;

        static bool InFlatField => EClass._zone.idUser == FlatFieldId && EClass._zone.IsInstance;

        void RegisterCheats() {
            const string page = "editor.cheats";
            Page("작업 공간", page, "치트", "현재 지역에 적용합니다. 동료와 주민도 전체 처치 대상에 포함됩니다.");
            Cmd(page, "cheat.kill.others", "나 외 전원 처치", "현재 지도에 살아 있는 동료·주민·적에게 게임의 사망 처리를 적용합니다.", true, a => KillMapActors(false));
            Cmd(page, "cheat.kill.hostiles", "적만 처치", "현재 지도에서 플레이어에게 적대적인 인물을 처치합니다.", true, a => KillMapActors(true));
            Cmd(page, "cheat.field.enter", "평지 실험장으로", "새 41×41 흙바닥 실험장 중앙으로 이동합니다. 입장할 때마다 새로 만듭니다.", true, a => EnterFlatField());
            Cmd(page, "cheat.field.return", "출발지로 복귀", "평지 실험장을 떠나 입장 직전 지역과 위치로 돌아갑니다.", true, a => {
                if (!InFlatField || EClass._zone.instance.ReturnZone == null) throw CtError("돌아갈 출발지가 있는 평지 실험장에서 사용하세요.");
                EClass.pc.MoveZone(EClass._zone.instance.ReturnZone);
                return "출발지로 이동 요청";
            });
            RegisterCheatRules(); RegisterCheatPlayer(); RegisterCheatMeter();
        }

        static string EnterFlatField() {
            var origin = EClass._zone;
            if (origin.IsInstance || origin.IsRegion || origin.Region == null)
                throw CtError("월드 지도나 임시 지역을 나와 일반 지역에서 입장하세요.");
            var floor = EClass.sources.floors.map[40];
            int material = floor.DefaultMaterial.id;
            var map = new Map();
            // Build off-screen. The active map owns the game's static tile references until travel.
            map.CreateNew(64, setReference: false);
            map.SetBounds(20);
            map.config.idBiome = "Plain";
            map.ForeachCell(cell => {
                cell._floor = floor.id;
                cell._floorMat = material;
                cell.isSeen = true;
            });
            var field = SpatialGen.CreateInstance("field", new ZoneInstance());
            field.idUser = FlatFieldId;
            field.name = "평지 실험장";
            field.idPrefix = 0;
            field.map = map;
            field.bounds = map.bounds;
            field.isGenerated = true;
            EClass.pc.MoveZone(field, ZoneTransition.EnterState.Center);
            return "41×41 평지 실험장으로 이동 요청";
        }

        static string KillMapActors(bool hostilesOnly) {
            if (EClass._zone.IsRegion) throw CtError("지역 지도에서 사용하세요.");
            var pc = EClass.pc;
            var victims = EClass._map.charas.Where(c => c != null && c != pc && !c.IsPC && c.IsAliveInCurrentZone &&
                (!hostilesOnly || c.IsHostile(pc))).ToArray();
            int dead = 0, skipped = 0, errors = 0;
            foreach (var c in victims) {
                if (c.isDead || c.isDestroyed) { dead++; continue; }
                if (!c.IsAliveInCurrentZone) { skipped++; continue; }
                try {
                    c.Die();
                    if (c.isDead || c.isDestroyed) dead++;
                } catch (Exception ex) {
                    Instance.Logger.LogWarning("처치 실패 #" + c.uid + " " + ex.GetBaseException().Message);
                    errors++;
                }
            }
            return "대상 " + victims.Length + " · 사망 " + dead + " · 생존 " + (victims.Length-dead-skipped-errors) +
                (skipped>0 ? " · 지역 이탈 "+skipped : "") + (errors>0 ? " · 실패 "+errors : "");
        }

        void ConfirmMapKill(System.Action execute) {
            var zone = EClass._zone;
            int count = EClass._map.charas.Count(c => c != null && !c.IsPC && c.IsAliveInCurrentZone);
            OpenDialog("나 외 전원 처치", string.Format(KitText.Display("{0}의 생존 인물 {1}명이 대상입니다. 동료와 주민도 사망하며 전리품과 퀘스트에 영향을 줄 수 있습니다."),zone.Name,count),
                new MenuItem(IcSkull, "전원 처치", () => { if (WorldReady && EClass._zone == zone) execute(); }),
                new MenuItem(null, "취소", null));
        }

        void DrawCheats(Rect body) {
            GUILayout.BeginArea(body);
            cheatScroll = GUILayout.BeginScrollView(cheatScroll);
            try {
                if (!WorldReady) { Help("세이브를 불러오면 치트를 사용할 수 있습니다.", IcInfo); return; }
                bool local = !EClass._zone.IsRegion;
                DrawCheatRules();
                if (Fold("cheat.player", "플레이어", IcPerson)) DrawCheatPlayer();
                if (Fold("cheat.party", "동료", IcPeople, true, null, deadAllyCount > 0 ? string.Format(KitText.Display("쓰러짐 {0}"), deadAllyCount) : null)) DrawCheatParty();
                if (Fold("cheat.combat", "전투", IcSwords)) {
                    ButtonRow((IcSkull,"나 외 전원 처치…","동료와 주민을 포함합니다.",()=>ConfirmMapKill(()=>Do("cheat.kill.others")),2,local));
                    ButtonRow((IcSwords,"적만 처치","플레이어에게 적대적인 인물만 처치합니다.",()=>Do("cheat.kill.hostiles"),0,local));
                }
                if (Fold("cheat.meter", "피해 측정", IcChart, true, null, meterTarget != null ? "측정 중" : null)) DrawCheatMeter(local);
                if (Fold("cheat.field", "실험장", IcTiles)) {
                    ButtonRow((IcTiles,"평지 실험장으로","새 41×41 흙바닥 지도에서 시작합니다.",()=>Do("cheat.field.enter"),1,local && !EClass._zone.IsInstance));
                    ButtonRow((IcUndo,"출발지로 복귀","실험장 입장 위치로 돌아갑니다.",()=>Do("cheat.field.return"),0,InFlatField));
                }
                if (Fold("cheat.world", "지도·시간", IcMap)) {
                    ButtonRow((IcEye,"주변 밝히기","선택 칸 주변 16칸을 탐색합니다.",()=>Do("world.map.reveal","16"),0,local),
                        (IcClock,"1시간 경과","지역 시뮬레이션을 60분 진행합니다.",()=>Do("world.time.advance","60"),0,true));
                    ButtonRow((IcSun,"맑은 날씨","날씨를 12시간 동안 맑게 합니다.",()=>Do("world.weather.set","Fine","12"),0,true),
                        (IcMap,"지도 요약","현재 지역의 크기와 개체 수를 콘솔에 표시합니다.",()=>{Do("world.map.info");ShowPanel("console");},0,true));
                    ButtonRow((IcTimer,"10턴 넘기기","플레이어가 제자리에서 10턴 기다립니다. 적이 보이면 게임이 멈출 수 있습니다.",()=>Do("cheat.turns.wait","10"),0,local),
                        (IcTimer,"100턴 넘기기","플레이어가 제자리에서 100턴 기다립니다. 적이 보이면 게임이 멈출 수 있습니다.",()=>Do("cheat.turns.wait","100"),0,local));
                }
                if (Fold("cheat.logs", "판정 기록", IcBug, true, null, forwardGameLog ? "켜짐" : null)) DrawCheatLogs();
            } finally { GUILayout.EndScrollView(); GUILayout.EndArea(); }
        }
    }
}
