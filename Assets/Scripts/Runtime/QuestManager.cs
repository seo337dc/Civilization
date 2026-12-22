using UnityEngine;

namespace Civ
{
    /// <summary>EP.1 objective flow: gather → build the fire pit → carve the groove → rub (and fail) → rub in rhythm.</summary>
    public class QuestManager : MonoBehaviour
    {
        public enum Step { Intro, Gather, Build, Carve, Ignite, Rhythm, Done }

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
        }

        void OnDisable()
        {
            if (inventory) inventory.Changed -= OnInventory;
            if (firePit) firePit.StateChanged -= OnFire;
            if (firePit) firePit.FirstRubFailed -= OnFirstFail;
            if (firePit && firePit.rub) firePit.rub.Cooling -= OnCooling;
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

        public void BeginGather()
        {
            CurrentStep = Step.Gather;
            Refresh();
        }

        void OnInventory(string id, int count)
        {
            if (CurrentStep == Step.Gather)
            {
                if (id == ItemIds.Stick && !saidStick) { saidStick = true; ItemShowcase.SayInCard(id, "바싹 말랐네. 잘 타겠다."); }
                if (id == ItemIds.Grass && !saidGrass) { saidGrass = true; ItemShowcase.SayInCard(id, "바스락거린다. 금방 붙겠어."); }
                if (id == ItemIds.Stone && !saidStone) { saidStone = true; ItemShowcase.SayInCard(id, "둥글고 묵직하다. 손에 꽉 차네."); }
                if (firePit.HasMaterials(inventory))
                {
                    CurrentStep = Step.Build;
                    hud.Say("이 정도면 됐다. 왼쪽 빈터로 가자.");
                }
            }
            Refresh();
        }

        void OnFire(FirePit.State s)
        {
            if (s == FirePit.State.Built)
            {
                CurrentStep = Step.Carve;
                hud.Say("자리는 됐다.", 2.2f);
                hud.Say("넓적한 판에 홈부터 내자. 막대가 안 미끄러지게.", 3.4f);
            }
            else if (s == FirePit.State.Carved)
            {
                CurrentStep = Step.Ignite;
                hud.Say("됐다. 이제 막대로 홈을 따라 힘껏 밀자.", 3.2f);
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
                case Step.Gather:
                    hud.SetObjective("불을 피울 재료를 모으자",
                        Line(ItemIds.Stick, firePit.needSticks) + "\n" +
                        Line(ItemIds.Grass, firePit.needGrass) + "\n" +
                        Line(ItemIds.Stone, firePit.needStones));
                    break;
                case Step.Build:
                    hud.SetObjective("빈터에 모닥불 자리를 만들자", "<color=#bdbdbd>고가도로 앞, 길 왼편 빈터</color>");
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
                default:
                    hud.SetObjective(null, null);
                    break;
            }
        }

        string Line(string id, int need)
        {
            int have = Mathf.Min(inventory.Count(id), need);
            string text = $"{ItemIds.DisplayName(id)}  {have} / {need}";
            return have >= need ? $"<color=#a8d98c>{text}</color>" : text;
        }
    }
}
