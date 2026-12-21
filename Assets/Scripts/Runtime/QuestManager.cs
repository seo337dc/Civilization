using UnityEngine;

namespace Civ
{
    /// <summary>EP.1 objective flow: gather → build the fire pit → ignite.</summary>
    public class QuestManager : MonoBehaviour
    {
        public enum Step { Intro, Gather, Build, Ignite, Done }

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
        }

        void OnDisable()
        {
            if (inventory) inventory.Changed -= OnInventory;
            if (firePit) firePit.StateChanged -= OnFire;
        }

        public void BeginGather()
        {
            CurrentStep = Step.Gather;
            Refresh();
        }

        bool HasAll() =>
            inventory.Has(ItemIds.Stick, firePit.needSticks) &&
            inventory.Has(ItemIds.Grass, firePit.needGrass) &&
            inventory.Has(ItemIds.Stone, firePit.needStones);

        void OnInventory(string id, int count)
        {
            if (CurrentStep == Step.Gather)
            {
                if (id == ItemIds.Stick && !saidStick) { saidStick = true; ItemShowcase.SayInCard(id, "바싹 마른 나뭇가지. 잘 타겠다."); }
                if (id == ItemIds.Grass && !saidGrass) { saidGrass = true; ItemShowcase.SayInCard(id, "마른 풀이다. 작은 불씨를 키우기 좋겠어."); }
                if (id == ItemIds.Stone && !saidStone) { saidStone = true; ItemShowcase.SayInCard(id, "둥근 돌. 불이 번지지 않게 둘러야지."); }
                if (HasAll())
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
                CurrentStep = Step.Ignite;
                hud.Say("이제… 불을 붙여야 한다.");
                hud.Say("마른 풀 위에서 나뭇가지를 힘껏 비비자.", 3f);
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
                    hud.SetObjective("빈터에 모닥불 자리를 만들자", "<color=#bdbdbd>고가도로 앞, 길 왼편의 공터</color>");
                    break;
                case Step.Ignite:
                    hud.SetObjective("불을 붙이자", "<color=#bdbdbd>[E]를 길게 눌러 나무를 비비기</color>");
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
