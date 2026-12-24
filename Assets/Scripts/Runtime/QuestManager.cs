using UnityEngine;

namespace Civ
{
    /// <summary>EP.1 objective flow: find a place out of the wind → gather → build the fire pit → carve the groove → rub (and fail) → rub in rhythm →
    /// move the ember into the grass and blow → thin twigs → thick sticks.</summary>
    public class QuestManager : MonoBehaviour
    {
        public enum Step { Intro, Shelter, Gather, Build, Carve, Ignite, Rhythm, Ember, Blow, Kindle, Feed, Done }

        public Inventory inventory;
        public FirePit firePit;
        public HUD hud;
        public GameDirector director;

        public Step CurrentStep { get; private set; } = Step.Intro;
        bool saidStick, saidGrass, saidStone;

        void OnEnable()
        {
            if (inventory) inventory.Changed += OnInventory;
            if (firePit) firePit.StateChanged += OnFire;
            if (firePit) firePit.FirstRubFailed += OnFirstFail;
            if (firePit && firePit.rub) firePit.rub.Cooling += OnCooling;
            if (firePit && firePit.blow) firePit.blow.OutOfBreath += OnOutOfBreath;
            if (firePit) firePit.FlameDying += OnFlameDying;
            if (firePit) firePit.BurnedDown += OnBurnedDown;
        }

        void OnDisable()
        {
            if (inventory) inventory.Changed -= OnInventory;
            if (firePit) firePit.StateChanged -= OnFire;
            if (firePit) firePit.FirstRubFailed -= OnFirstFail;
            if (firePit && firePit.rub) firePit.rub.Cooling -= OnCooling;
            if (firePit && firePit.blow) firePit.blow.OutOfBreath -= OnOutOfBreath;
            if (firePit) firePit.FlameDying -= OnFlameDying;
            if (firePit) firePit.BurnedDown -= OnBurnedDown;
        }

        void OnOutOfBreath() => hud.Say("숨이 달린다. 들이마시고 다시.", 2.4f);

        void OnFlameDying() => hud.Say("풀이 금방 타 버린다. 가지를 올려야 해.", 2.8f);

        void OnBurnedDown()
        {
            hud.ClearQueue();
            hud.Say(Rich.Narrate("풀이 오그라들며 불꽃이 잦아든다. 재 속에 붉은 빛만 남았다."), 3.6f);
            hud.Say("아직 살아 있어. 다시 불자.", 2.6f);
        }

        void OnFirstFail()
        {
            CurrentStep = Step.Rhythm;
            hud.Say(Rich.Narrate("연기가 가늘게 오르다 끊긴다."), 3f);
            hud.Say("……팔만 저리네.", 2.4f);
            hud.Say("길게 밀면 열이 다 흩어져.", 2.8f);
            hud.Say("짧게, 빠르게. 한 군데만 계속 달구자.", 3.2f);
            Refresh();
        }

        bool saidCooling;
        void OnCooling()
        {
            if (saidCooling) return;
            saidCooling = true;
            hud.Say("식는다. 멈추면 안 돼.", 2.4f);
        }

        /// <summary>Step 1: look around for a place out of the wind. Every candidate gets a "?" marker.</summary>
        public void BeginShelter()
        {
            CurrentStep = Step.Shelter;
            foreach (var s in ShelterSpot.All) s.ShowWaypoint(true);
            Refresh();
        }

        void Update()
        {
            if (CurrentStep != Step.Shelter || !inventory) return;
            Vector3 p = inventory.transform.position;
            foreach (var s in ShelterSpot.All)
            {
                if (s.Visited || !s.Contains(p)) continue;
                s.Visited = true;
                s.ShowWaypoint(false);
                hud.ClearQueue();
                foreach (var l in s.lines) hud.Say(l.StartsWith(">") ? Rich.Narrate(l.Substring(1)) : l, 3.2f);
                if (s.correct) { FoundShelter(s); return; }
                Refresh();
            }
        }

        void FoundShelter(ShelterSpot spot)
        {
            foreach (var s in ShelterSpot.All) s.ShowWaypoint(false);
            if (spot.waypoint) spot.waypoint.label = "빈터";
            hud.Say("땔감부터 모으자. 오는 길에 마른 게 꽤 있었어.", 3.2f);
            BeginGather();
        }

        public void BeginGather()
        {
            CurrentStep = Step.Gather;
            CheckMaterials();
            Refresh();
        }

        /// <summary>Things may have been picked up already on the way, while looking for shelter.</summary>
        void CheckMaterials()
        {
            if (CurrentStep != Step.Gather || !firePit.HasMaterials(inventory)) return;
            CurrentStep = Step.Build;
            hud.Say("이 정도면 됐다. 벽 뒤 빈터로 돌아가자.");
            foreach (var s in ShelterSpot.All) if (s.correct) s.ShowWaypoint(true);
        }

        void OnInventory(string id, int count)
        {
            if (CurrentStep == Step.Gather || CurrentStep == Step.Shelter)
            {
                if (id == ItemIds.Stick && !saidStick) { saidStick = true; ItemShowcase.SayInCard(id, "바싹 말랐네. 잘 타겠다."); }
                if (id == ItemIds.Grass && !saidGrass) { saidGrass = true; ItemShowcase.SayInCard(id, "바스락거린다. 금방 붙겠어."); }
                if (id == ItemIds.Stone && !saidStone) { saidStone = true; ItemShowcase.SayInCard(id, "둥글고 묵직하다. 손에 꽉 차네."); }
                CheckMaterials();
            }
            Refresh();
        }

        void OnFire(FirePit.State s)
        {
            if (s == FirePit.State.Built)
            {
                foreach (var sp in ShelterSpot.All) sp.ShowWaypoint(false);
                CurrentStep = Step.Carve;
                hud.Say("자리는 됐다.", 2.2f);
                hud.Say("넓적한 판에 홈부터 내자. 막대가 안 미끄러지게.", 3.4f);
            }
            else if (s == FirePit.State.Carved)
            {
                CurrentStep = Step.Ignite;
                hud.Say("됐다. 이제 막대로 홈을 따라 힘껏 밀자.", 3.2f);
            }
            else if (s == FirePit.State.Ember)
            {
                CurrentStep = Step.Ember;
                hud.ClearQueue();
                hud.Say(Rich.Narrate("검은 가루 더미 속에서 붉은 점 하나가 깜박인다."), 3.4f);
                hud.Say("……불씨다.", 2.2f);
                hud.Say("아직 불은 아니야. 마른 풀에 옮겨야 해.", 3.2f);
            }
            else if (s == FirePit.State.Nest)
            {
                CurrentStep = Step.Blow;
                if (!firePit.Smouldering)
                {
                    hud.ClearQueue();
                    hud.Say(Rich.Narrate("마른 풀을 헐겁게 오므려 불씨를 감싼다."), 3.2f);
                    hud.Say("세게 불면 날아가. 길고 가늘게.", 3f);
                }
            }
            else if (s == FirePit.State.Flame)
            {
                CurrentStep = Step.Kindle;
                hud.ClearQueue();
                hud.Say(Rich.Narrate("풀 틈새를 뚫고 불꽃이 확 솟는다."), 3f);
                hud.Say("붙었다!", 1.8f);
                hud.Say("가는 가지부터. 굵은 건 아직 일러.", 3f);
            }
            else if (s == FirePit.State.Kindled)
            {
                CurrentStep = Step.Feed;
                hud.ClearQueue();
                hud.Say("옮겨붙는다. 이제 굵은 걸 올리자.", 2.8f);
            }
            else if (s == FirePit.State.Lit)
            {
                CurrentStep = Step.Done;
                if (director) director.PlayEnding();
            }
            Refresh();
        }

        void Refresh()
        {
            switch (CurrentStep)
            {
                case Step.Shelter:
                    hud.SetObjective("바람 피할 곳을 찾자", ShelterBody());
                    break;
                case Step.Gather:
                    hud.SetObjective("불을 피울 재료를 모으자",
                        Line(ItemIds.Stick, firePit.needSticks) + "\n" +
                        Line(ItemIds.Grass, firePit.needGrass) + "\n" +
                        Line(ItemIds.Stone, firePit.needStones));
                    break;
                case Step.Build:
                    hud.SetObjective("빈터에 모닥불 자리를 만들자", "<color=#bdbdbd>무너진 벽 뒤, 길 왼편 빈터</color>");
                    break;
                case Step.Carve:
                    hud.SetObjective("밑판에 홈을 파자", "<color=#bdbdbd>[E]를 길게 눌러 칼로 홈 파기</color>");
                    break;
                case Step.Ignite:
                    hud.SetObjective("불을 붙이자", "<color=#bdbdbd>[E]를 길게 눌러 나무 비비기</color>");
                    break;
                case Step.Rhythm:
                    hud.SetObjective("요령을 바꿔 다시 비비자", "<color=#bdbdbd>[E]로 시작, A와 D를 번갈아 짧고 빠르게</color>");
                    break;
                case Step.Ember:
                    hud.SetObjective("불씨를 옮기자", "<color=#bdbdbd>[E]를 길게 눌러 마른 풀로 옮기기</color>");
                    break;
                case Step.Blow:
                    hud.SetObjective("불씨를 살리자", "<color=#bdbdbd>[E]로 시작, [Space]를 길게 눌러 불고 숨이 차면 놓기</color>");
                    break;
                case Step.Kindle:
                    hud.SetObjective("가는 가지부터 올리자", "<color=#bdbdbd>[E]를 길게 누르기. 풀이 다 타기 전에</color>");
                    break;
                case Step.Feed:
                    hud.SetObjective("굵은 가지를 올리자", "<color=#bdbdbd>[E]를 길게 누르기</color>");
                    break;
                default:
                    hud.SetObjective(null, null);
                    break;
            }
        }

        static string ShelterBody()
        {
            string body = "<color=#bdbdbd>바람이 덜 들고 바닥이 마른 곳</color>";
            foreach (var s in ShelterSpot.All)
                if (s.Visited && !s.correct) body += "\n<color=#8a8a8a>× " + s.note + "</color>";
            return body;
        }

        string Line(string id, int need)
        {
            int have = Mathf.Min(inventory.Count(id), need);
            string text = $"{ItemIds.DisplayName(id)}  {have} / {need}";
            return have >= need ? $"<color=#a8d98c>{text}</color>" : text;
        }
    }
}
