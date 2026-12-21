using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Civ
{
    /// <summary>
    /// EP.0 "깨어남": the survivor wakes alone in a city fifty years dead, finds a backpack,
    /// searches a ruined supermarket for food (finds only salt and a knife), loses track of time
    /// and has to run out as the sun goes down. Leads into EP.1 "첫 번째 불".
    /// </summary>
    public class EP0Director : MonoBehaviour
    {
        public enum Stage { Intro, Explore, GoInside, Search, GoMart, Mart, Drawer, Storage, Escape, Done }

        public PlayerController player;
        public Interactor interactor;
        public ThirdPersonCamera cam;
        public HUD hud;
        public Light sun;
        public GameObject doorGlint;
        public GameObject martGlint;

        [Header("Shop interior (world XZ bounds)")]
        public Vector2 shopMin = new(-23.8f, 60.2f);
        public Vector2 shopMax = new(-10.9f, 79.8f);

        [Header("Supermarket")]
        public Vector2 martMin = new(10.9f, 99.3f);
        public Vector2 martMax = new(33.7f, 121.7f);
        public Light[] martLights;
        public Renderer[] martBeams;
        public PaperCut paperCut;
        public SnackBagScene snackScene;

        [Header("Flow")]
        public int examineGoal = 2;
        public bool skipIntro;

        public Stage CurrentStage { get; private set; } = Stage.Intro;
        public bool Finished { get; private set; }
        public bool Busy { get; private set; }
        public bool AwaitingChoice { get; private set; }
        public int ExaminedCount { get; private set; }
        public int KeyFinds { get; private set; }

        bool canLeave, choiceOpen, choiceMade;
        Examine drawer, storage, paper;
        bool paperPending;
        float sunset;          // 0 morning … 1 deep red dusk
        bool sunsetRunning;
        Color[] lightColor0;
        float[] lightIntensity0;
        Material sky;

        const string Gold = "#e8c98a";
        static string N(string s) => $"<color={Gold}><i>{s}</i></color>";   // narrator

        void OnEnable()
        {
            Examine.Examined += OnExamined;
            BackpackPickup.PickedUp += OnBackpack;
        }

        void OnDisable()
        {
            Examine.Examined -= OnExamined;
            BackpackPickup.PickedUp -= OnBackpack;
        }

        void Start()
        {
            player.SetBackpack(false);
            player.SetStaff(false);
            if (doorGlint) doorGlint.SetActive(false);
            if (martGlint) martGlint.SetActive(false);

            // supermarket interactions stay locked until the survivor gets there
            foreach (var e in FindObjectsByType<Examine>(FindObjectsSortMode.None))
            {
                if (string.IsNullOrEmpty(e.id)) continue;
                e.SetLocked(true);
                if (e.id == "drawer") drawer = e;
                if (e.id == "storage") storage = e;
                if (e.id == "paper") paper = e;
            }

            if (martLights != null)
            {
                lightColor0 = new Color[martLights.Length];
                lightIntensity0 = new float[martLights.Length];
                for (int i = 0; i < martLights.Length; i++)
                {
                    lightColor0[i] = martLights[i].color;
                    lightIntensity0[i] = martLights[i].intensity;
                }
            }
            if (RenderSettings.skybox)
            {
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
            }
            StartCoroutine(Intro());
        }

        void SetInputs(bool on)
        {
            player.InputEnabled = on;
            interactor.InputEnabled = on;
            cam.InputEnabled = on;
        }

        IEnumerator Line(string s, float d = 3.2f) => hud.SayAndWait(s, d);

        static IEnumerator Tween(System.Action<float> set, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                set(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            set(to);
        }

        void Face(Vector3 target)
        {
            Vector3 d = target - player.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) player.transform.rotation = Quaternion.LookRotation(d);
        }

        IEnumerator Kneel(bool down) => Tween(v => player.GetUp = v, down ? 1f : 0.65f, down ? 0.65f : 1f, 0.9f);

        // ================================================================== 1. waking up

        IEnumerator Intro()
        {
            Busy = true;
            SetInputs(false);
            player.GetUp = 0f;
            player.HeadYaw = 0f;
            Transform pt = player.transform;
            Vector3 hip = pt.position - pt.forward * 0.42f + Vector3.up * 0.2f;   // floor poses sit 0.42 behind the transform

            cam.cinematic = true;
            cam.cinePos = hip + Vector3.up * 6.5f + pt.forward * 0.4f;
            cam.cineRot = Quaternion.LookRotation(hip - cam.cinePos, pt.forward);
            cam.transform.SetPositionAndRotation(cam.cinePos, cam.cineRot);
            hud.SetFade(1f);

            if (!skipIntro)
            {
                yield return new WaitForSeconds(1.2f);
                yield return Line(N("세상이 멸망한 지, 50년."), 3.2f);
                StartCoroutine(hud.FadeTo(0f, 6f));
                cam.cinePos = hip + Vector3.up * 3.2f + pt.right * 1.6f + pt.forward * 1.4f;
                cam.cineRot = Quaternion.LookRotation(hip - cam.cinePos);
                yield return Line(N("깨진 아스팔트 틈으로 잡초가 무릎까지 자랐고, 도시는 덩굴에 잠겼다."), 4f);
                yield return new WaitForSeconds(0.6f);
                yield return Line("……으.", 1.8f);
            }
            else hud.SetFade(0f);

            cam.cinePos = pt.position + pt.right * 2.4f + pt.forward * 1.6f + Vector3.up * 1.3f;
            cam.cineRot = Quaternion.LookRotation(pt.position - pt.forward * 0.25f + Vector3.up * 0.6f - cam.cinePos);
            yield return Tween(v => player.GetUp = v, 0f, 0.35f, 2.4f);

            yield return LookAndSay(-50f, "여긴… 어디지?");
            yield return LookAndSay(45f, "아무도 없어?");
            yield return LookAndSay(0f, "왜 나 혼자지?");

            yield return Tween(v => player.GetUp = v, 0.35f, 1f, 2.8f);
            player.GetUp = -1f;
            player.HeadYaw = 0f;

            yield return ToFollowCamera(skipIntro ? 0.2f : 2.2f);
            SetInputs(true);
            CurrentStage = Stage.Explore;
            Busy = false;
            UpdateObjective();
            hud.ShowHint("WASD 이동    마우스 시점    Shift 달리기    Space 점프    E 살펴보기    Esc 커서 해제", 12f);
            yield return new WaitForSeconds(1.5f);
            hud.Say("일단 주변부터 둘러보자.", 3f);
        }

        IEnumerator ToFollowCamera(float wait)
        {
            Transform pt = player.transform;
            cam.yaw = pt.eulerAngles.y;
            cam.pitch = 8f;
            var rot = Quaternion.Euler(cam.pitch, cam.yaw, 0f);
            cam.cinePos = pt.position + Vector3.up * cam.height + rot * Vector3.back * cam.distance;
            cam.cineRot = rot;
            yield return new WaitForSeconds(wait);
            cam.cinematic = false;
        }

        IEnumerator LookAndSay(float yaw, string line)
        {
            hud.Say(line, 2.2f);
            yield return Tween(v => player.HeadYaw = v, player.HeadYaw, yaw, 1.4f);
            while (hud.IsSpeaking) yield return null;
        }

        // ================================================================== 2. exploring the street

        void OnExamined(Examine e)
        {
            if (string.IsNullOrEmpty(e.id))
            {
                ExaminedCount++;
                if (e.lines != null) foreach (var l in e.lines) hud.Say(l, 3.2f);
                if (CurrentStage == Stage.Explore)
                {
                    if (ExaminedCount >= examineGoal) PointAtShop();
                    else UpdateObjective();
                }
                return;
            }
            StartCoroutine(Scripted(e));
        }

        void UpdateObjective()
        {
            switch (CurrentStage)
            {
                case Stage.Explore:
                    hud.SetObjective("주변을 둘러보자", $"이상한 것들을 살펴보기  <color={Gold}>{Mathf.Min(ExaminedCount, examineGoal)} / {examineGoal}</color>");
                    break;
                case Stage.Mart when paperPending:
                    hud.SetObjective("칼이 잘 드는지 시험해 보자", "주방칼 옆 상자 위, 빛바랜 전단지 자르기");
                    break;
                case Stage.Mart:
                    hud.SetObjective("먹을 것을 찾아보자", $"매장 안을 샅샅이 뒤지기  <color={Gold}>{KeyFinds} / 3</color>");
                    break;
            }
        }

        void PointAtShop()
        {
            CurrentStage = Stage.GoInside;
            hud.Say("저 건물, 문이 열려 있네.", 3f);
            hud.Say("안에 뭔가 있을지도 몰라.", 3f);
            hud.SetObjective("건물 안으로 들어가 보자", "길 왼편, 문이 열린 가게");
            if (doorGlint) doorGlint.SetActive(true);
        }

        public bool InsideShop(Vector3 p) => p.x > shopMin.x && p.x < shopMax.x && p.z > shopMin.y && p.z < shopMax.y;
        public bool InsideMart(Vector3 p) => p.x > martMin.x && p.x < martMax.x && p.z > martMin.y && p.z < martMax.y;

        void Update()
        {
            Vector3 pp = player.transform.position;
            if ((CurrentStage == Stage.Explore || CurrentStage == Stage.GoInside) && InsideShop(pp))
            {
                CurrentStage = Stage.Search;
                if (doorGlint) doorGlint.SetActive(false);
                hud.ClearQueue();
                hud.Say("어둡다. 먼지 냄새.", 3f);
                hud.SetObjective("쓸 만한 것을 찾아보자", "가게 안을 뒤져보기");
            }
            if (CurrentStage == Stage.GoMart && !Busy && InsideMart(pp)) StartCoroutine(EnterMart());
            if (CurrentStage == Stage.Escape && !Busy && pp.x < martMin.x - 0.6f) StartCoroutine(Ending());

            if (sunsetRunning) { sunset = Mathf.Clamp01(sunset + Time.deltaTime / 40f); ApplySunset(); }

            var kb = Keyboard.current;
            if (AwaitingChoice && kb != null)
            {
                if (kb.eKey.wasPressedThisFrame) Choose(false);
                else if (kb.fKey.wasPressedThisFrame) Choose(true);
            }
            if (canLeave && kb != null)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    int next = SceneManager.GetActiveScene().buildIndex + 1;
                    if (next < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(next);
                }
                else if (kb.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                else if (kb.escapeKey.wasPressedThisFrame) Quit();
            }
        }

        public void Choose(bool open)
        {
            if (!AwaitingChoice) return;
            choiceOpen = open;
            choiceMade = true;
        }

        // ================================================================== 3. the backpack, then hunger

        void OnBackpack(BackpackPickup b)
        {
            if (CurrentStage >= Stage.GoMart) return;
            StartCoroutine(AfterBackpack());
        }

        IEnumerator AfterBackpack()
        {
            Busy = true;
            CurrentStage = Stage.GoMart;
            hud.BeginTranscript();
            ItemShowcase.DeferRecord(ItemIds.Backpack);
            SetInputs(false);
            hud.ClearQueue();
            hud.SetObjective(null, null);
            player.SetBackpack(true);
            interactor.Inventory.HasBag = true;
            yield return ItemShowcase.OpenHeld(ItemIds.Backpack);
            yield return CardLine("가방이다.", 2.4f);
            yield return CardLine("낡았어도 아직 쓸 만해.", 3f);
            yield return CardLine("……배고프다.", 2.6f);
            yield return CardLine(N("마지막으로 무얼 먹었는지조차 기억나지 않는다."), 3.4f);
            yield return CardLine(N("속이 쓰리다 못해 등가죽에 들러붙는다."), 3.6f);
            yield return ItemShowcase.Release();
            ItemShowcase.RecordNow(ItemIds.Backpack);
            SetInputs(true);
            hud.SetObjective("밖으로 나가 보자", "먹을 것을 찾아야 한다\n<size=22><color=#c9c9c9>I 키를 누르면 가방이 열린다</color></size>");
            Busy = false;

            // wait until he steps back out onto the street, then show the sign
            while (InsideShop(player.transform.position)) yield return null;
            yield return new WaitForSeconds(0.8f);
            hud.Say(N("그때, 덩굴 사이로 빛바랜 간판 하나가 보인다."), 3.6f);
            hud.Say("'대형마트'…", 2.4f);
            hud.Say("예전엔 다들 카트 가득 먹을 걸 싣고 나왔지.", 3.4f);
            hud.Say("구석 어딘가에 통조림 한 캔쯤은 남아 있지 않을까.", 3.6f);
            hud.SetObjective("대형마트로 가 보자", "고가도로 너머, 길 오른편");
            if (martGlint) martGlint.SetActive(true);
        }

        // ================================================================== 4. the supermarket

        IEnumerator EnterMart()
        {
            Busy = true;
            CurrentStage = Stage.Mart;
            if (martGlint) martGlint.SetActive(false);
            hud.ClearQueue();
            foreach (var e in FindObjectsByType<Examine>(FindObjectsSortMode.None))
                if (!string.IsNullOrEmpty(e.id) && e != drawer && e != storage && e != paper) e.SetLocked(false);
            UpdateObjective();
            hud.Say(N("50년 동안 갇혀 있던 서늘하고 퀴퀴한 공기가 훅 밀려온다."), 3.6f);
            hud.Say(N("발밑에서 깨진 타일과 유리 조각이 바스러진다."), 3.2f);
            Busy = false;
            yield break;
        }

        IEnumerator Scripted(Examine e)
        {
            while (Busy) yield return null;
            Busy = true;
            hud.ClearQueue();
            hud.BeginTranscript();
            switch (e.id)
            {
                case "showcase":
                    yield return Line("문이 벌어진 채 멈춘 냉장 쇼케이스.", 3f);
                    yield return Line("말라붙은 갈색 얼룩에 깨진 플라스틱 트레이뿐.", 3.4f);
                    break;

                case "snack":
                    yield return SnackSequence(e);
                    break;

                case "grain":
                    SetInputs(false);
                    Face(e.transform.position);
                    yield return Line("쌀과 밀가루가 놓였을 나무 받침이 시커멓게 썩어 내려앉았다.", 3.6f);
                    yield return Line("자루를 들추자 흙과 뒤섞인 잿빛 잔해가 부스러진다.", 3.4f);
                    yield return Line(N("싹이 텄다가 곰팡이에 먹혔다. 이젠 그냥 흙이다."), 3.6f);
                    SetInputs(true);
                    break;

                case "cans":
                    yield return CansSequence(e);
                    break;

                case "salt":
                    yield return SaltSequence(e);
                    break;

                case "knife":
                    yield return KnifeSequence(e);
                    break;

                case "paper":
                    yield return PaperSequence(e);
                    break;

                case "drawer":
                    SetInputs(false);
                    Face(e.transform.position);
                    yield return Line("혹시… 라이터나 성냥 하나쯤은.", 2.8f);
                    yield return Line("삭은 영수증 뭉치에 푸른 가루 핀 건전지. 쥐들이 모아 둔 쓰레기뿐.", 4f);
                    yield return Line("다른 칸도 마찬가지다.", 2.4f);
                    yield return Line("안쪽 창고까지 뒤져 보면 뭔가 나오지 않을까?", 3.4f);
                    SetInputs(true);
                    CurrentStage = Stage.Storage;
                    if (storage) storage.SetLocked(false);
                    hud.SetObjective("창고를 뒤져보자", "매장 안쪽, 창고 문");
                    break;

                case "storage":
                    yield return StorageSequence(e);
                    break;
            }
            Busy = false;
        }

        void KeyFound()
        {
            KeyFinds++;
            UpdateObjective();
            if (KeyFinds >= 3 && CurrentStage == Stage.Mart)
            {
                CurrentStage = Stage.Drawer;
                if (drawer) drawer.SetLocked(false);
                hud.SetObjective("돌아가기 전에…", "계산대 서랍을 뒤져보자");
            }
        }

        // ------------------------------------------------------------------ close-ups that go into the record

        IEnumerator BeginCloseUp(Transform anchor, string place)
        {
            yield return hud.FadeTo(1f, 0.35f);
            cam.cinematic = true;
            cam.cineLerp = 6f;
            cam.cinePos = anchor.position;
            cam.cineRot = anchor.rotation;
            cam.transform.SetPositionAndRotation(cam.cinePos, cam.cineRot);
            hud.BeginScene(place);
            yield return hud.FadeTo(0f, 0.4f);
        }

        IEnumerator EndCloseUp(System.Action atBlack = null)
        {
            yield return new WaitForSeconds(0.6f);
            yield return hud.FadeTo(1f, 0.35f);
            hud.EndScene();
            atBlack?.Invoke();
            cam.cinematic = false;
            cam.cineLerp = 0.9f;
            cam.yaw = player.transform.eulerAngles.y;
            cam.pitch = 12f;
            yield return hud.FadeTo(0f, 0.35f);
        }

        /// <summary>The picture for the record: the camera turned straight at the subject (the live shot keeps it
        /// left of centre to leave room for the lines).</summary>
        Texture2D Snapshot(Vector3 subject)
        {
            var c = cam.GetComponent<Camera>();
            var t = cam.transform;
            t.GetPositionAndRotation(out var p, out var r);
            t.rotation = Quaternion.LookRotation(subject - p);
            var tex = Journal.Capture(c);
            t.SetPositionAndRotation(p, r);
            return tex;
        }

        /// <summary>A line inside the held item card, or an ordinary subtitle if no card is up.</summary>
        IEnumerator CardLine(string s, float d = 3.2f) => hud.CardShowing ? hud.CardSay(s, d) : Line(s, d);

        // The two things he only looks at (the chip bag, the can) open their item card straight away and the scene's
        // lines play inside it; the card's description and its page in the record come once the lines are done.

        IEnumerator SnackSequence(Examine e)
        {
            SetInputs(false);
            Face(e.transform.position);
            var s = snackScene;
            ItemShowcase.DeferRecord(ItemIds.Snack);
            yield return ItemShowcase.OpenHeld(ItemIds.Snack);
            // behind the card he has lifted it: the crumbs spill and the empty bag ends up on the floor
            if (s) { StartCoroutine(s.Spill()); s.Drop(); }
            yield return CardLine("선반 끝에 걸린 알루미늄 포장. 바삭한 감자 그림…", 3f);
            yield return CardLine("들어 올리자 삭은 바닥이 힘없이 허물어진다.", 3f);
            yield return CardLine("텅 비었다. 쥐들이 다 갉아먹었어.", 2.8f);
            yield return CardLine(N("봉지는 멀쩡한데, 안에 든 건 흔적도 없다."), 3.2f);
            yield return ItemShowcase.Release();
            ItemShowcase.RecordNow(ItemIds.Snack);
            SetInputs(true);
        }

        IEnumerator CansSequence(Examine e)
        {
            SetInputs(false);
            Face(e.transform.position);
            ItemShowcase.DeferRecord(ItemIds.Can);
            yield return ItemShowcase.OpenHeld(ItemIds.Can);
            yield return CardLine(N("숨을 죽이고, 먼지 구덩이 속으로 팔을 깊숙이 뻗는다."), 3.4f);
            yield return CardLine("손끝에… 차갑고 단단한 게 걸린다.", 3f);
            yield return CardLine("통조림이다. 흐릿한 햄 그림. 묵직해. 안 비었어.", 3.6f);
            yield return CardLine(N("입안에 침이 고인다. 짭짤하고 기름진 고기 맛이 떠오른다."), 3.6f);
            yield return CardLine(N("당장 뜯어서 털어 넣고 싶다. 그런데 손이 먼저 멈춘다."), 4.2f);
            yield return CardLine("깨진 천장으로 드는 빛에 비춰 본다.", 2.6f);
            yield return CardLine("이음매를 따라 붉은 녹이 깊다. 한쪽엔 바늘구멍만 한 틈. 밀봉이 깨졌어.", 4f);
            yield return CardLine("옆 틈에서 찾은 다른 캔은 뚜껑이 볼록하게 부풀어 있다.", 3.8f);

            AwaitingChoice = true;
            choiceMade = false;
            const string choice = "<color=#e8c98a>E</color>  내려놓는다            <color=#e8c98a>F</color>  열어 본다";
            if (hud.CardShowing) hud.CardPrompt(choice);
            else hud.ShowHint(choice, 60f);
            while (!choiceMade) yield return null;
            AwaitingChoice = false;
            if (!hud.CardShowing) hud.ShowHint("", 0.1f);

            if (choiceOpen)
            {
                yield return CardLine("……아니.", 1.8f);
                yield return CardLine("부푼 캔은 절대 열면 안 돼.", 2.8f);
            }
            yield return CardLine(N("안에서 균이 자라 가스를 뿜은 거다. 보툴리누스균."), 4f);
            yield return CardLine(N("냄새도 맛도 없다. 조금만 먹어도 신경이 마비된다."), 3.8f);
            yield return CardLine(N("밀봉이 깨진 이상, 손에 쥔 이 묵직한 캔은 독 덩어리다."), 3.8f);
            yield return CardLine("배는 아직도 쓰리다. 그래도… 내려놓는다.", 3.6f);
            yield return ItemShowcase.Release();
            ItemShowcase.RecordNow(ItemIds.Can);
            SetInputs(true);
            KeyFound();
        }

        IEnumerator SaltSequence(Examine e)
        {
            SetInputs(false);
            Face(e.transform.position);
            ItemShowcase.DeferRecord(ItemIds.Salt);
            yield return ItemShowcase.OpenHeld(ItemIds.Salt);
            yield return CardLine("틀어진 합판 문 안쪽에… 두꺼운 유리병 하나.", 3.2f);
            yield return CardLine("먼지를 닦아내자 하얀 알갱이가 비친다.", 3.2f);
            yield return CardLine("'식용 정제염'. 금도 안 갔고, 뚜껑도 단단히 닫혀 있어.", 3.8f);
            yield return CardLine(N("소금은 썩지 않는다. 습기만 피하면 몇백 년도 간다."), 4.4f);
            yield return CardLine(N("오늘 처음 건진 멀쩡한 물건이다."), 3.2f);
            yield return CardLine("…정작 뿌려 먹을 고기 한 점 없지만.", 2.8f);
            yield return CardLine("그래도 두고 갈 순 없지.", 2.4f);
            yield return CardLine(N("배낭을 벗고, 낡은 천으로 감싸 가장 깊은 곳에 단단히 넣는다."), 3.4f);
            interactor.Inventory.Add(ItemIds.Salt, 1);   // already seen by the card, so no second one
            yield return ItemShowcase.Release();
            ItemShowcase.RecordNow(ItemIds.Salt);
            SetInputs(true);
            KeyFound();
        }

        IEnumerator KnifeSequence(Examine e)
        {
            SetInputs(false);
            Face(e.transform.position);
            bool trial = paper && paperCut;
            ItemShowcase.DeferRecord(ItemIds.Knife);
            yield return ItemShowcase.OpenHeld(ItemIds.Knife);
            yield return CardLine("무너진 철제 선반 밑에… 플라스틱 포장된 주방칼.", 3.2f);
            yield return CardLine(N("포장을 뜯고 날을 천천히 뽑아낸다. 서걱."), 3.6f);
            yield return CardLine("얼룩은 좀 있어도 이 빠진 데 없고, 손잡이도 멀쩡해.", 3.8f);
            yield return CardLine(N("맨손으론 못 꺾던 나무도 벨 수 있다. 덫도, 덩굴 밧줄도."), 4.4f);
            interactor.Inventory.Add(ItemIds.Knife, 1);
            if (trial)
            {
                yield return CardLine("그런데 50년이나 묵은 날이다. 정말 들까?", 3.2f);
                yield return CardLine("저 상자 위에 전단지가 있네. 한번 그어 보자.", 3.2f);
            }
            yield return ItemShowcase.Release();
            ItemShowcase.RecordNow(ItemIds.Knife);
            if (!trial)
            {
                SetInputs(true);
                KeyFound();
                yield break;
            }
            paperPending = true;
            paper.SetLocked(false);
            UpdateObjective();
            SetInputs(true);
        }

        IEnumerator PaperSequence(Examine e)
        {
            SetInputs(false);
            Face(e.transform.position);
            yield return hud.FadeTo(1f, 0.35f);
            // stand in front of the box and look down at the flyer
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.transform.SetPositionAndRotation(paperCut.stand.position, paperCut.stand.rotation);
            if (cc) cc.enabled = true;
            cam.cinematic = true;
            cam.cineLockCursor = true;
            cam.cineLerp = 6f;
            cam.cinePos = paperCut.camAnchor.position;
            cam.cineRot = paperCut.camAnchor.rotation;
            cam.transform.SetPositionAndRotation(cam.cinePos, cam.cineRot);
            yield return hud.FadeTo(0f, 0.35f);
            yield return Line(N("'알뜰 특가'. 글씨도 그림도 다 바랬다."), 2.8f);

            yield return paperCut.Run(hud);

            yield return Line("……서걱.", 1.8f);
            yield return Line(N("걸리는 데 하나 없이 종이가 갈라진다."), 3.2f);
            yield return Line("날이 살아 있어. 50년을 묵었는데도.", 3.2f);
            yield return Line("배는 못 채워도, 이거면 며칠은 버티겠다.", 3.2f);

            yield return hud.FadeTo(1f, 0.35f);
            cam.cinematic = false;
            cam.cineLockCursor = false;
            cam.cineLerp = 0.9f;
            cam.yaw = player.transform.eulerAngles.y;
            cam.pitch = 12f;
            yield return hud.FadeTo(0f, 0.35f);
            paperPending = false;
            SetInputs(true);
            KeyFound();
        }

        IEnumerator StorageSequence(Examine e)
        {
            SetInputs(false);
            Face(e.transform.position);
            yield return Line("……", 1.2f);
            yield return hud.FadeTo(1f, 1.4f);
            yield return new WaitForSeconds(1.2f);
            sunset = 0.75f;
            ApplySunset();
            sunsetRunning = true;
            yield return Line(N("문득, 매장이 너무 조용하다."), 3.4f);
            StartCoroutine(hud.FadeTo(0f, 2.2f));
            yield return Line(N("깨진 천장으로 들던 하얀 빛이 붉게 물들어 있다."), 3.6f);
            yield return Line("해가… 지고 있어.", 2.4f);
            yield return Line(N("조금만 더, 하다가 낮을 다 써 버렸다."), 3.8f);
            yield return Line(N("어두워지면 철골도 안 보인다. 들개도 나오고, 춥다."), 4f);
            yield return Line("나가야 해. 지금 당장.", 2.2f);
            CurrentStage = Stage.Escape;
            SetInputs(true);
            hud.SetObjective("<color=#ff7a5a>해가 진다</color>", "마트 밖으로 나가자 (Shift 달리기)");
        }

        void ApplySunset()
        {
            float s = sunset;
            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(24f, 4f, s), Mathf.Lerp(205f, 182f, s), 0f);
                sun.color = Color.Lerp(new Color(1f, 0.88f, 0.74f), new Color(1f, 0.38f, 0.2f), s);
                sun.intensity = Mathf.Lerp(2.4f, 1.3f, s);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.74f, 0.79f, 0.86f), new Color(0.5f, 0.36f, 0.4f), s);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.56f, 0.58f, 0.6f), new Color(0.52f, 0.32f, 0.26f), s);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.26f, 0.25f, 0.23f), new Color(0.12f, 0.09f, 0.09f), s);
            RenderSettings.fogColor = Color.Lerp(new Color(0.72f, 0.75f, 0.78f), new Color(0.62f, 0.32f, 0.24f), s);
            if (sky && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", Mathf.Lerp(1.15f, 0.7f, s));
            if (sky && sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", Color.Lerp(new Color(0.52f, 0.56f, 0.6f), new Color(0.6f, 0.38f, 0.32f), s));

            if (martLights != null)
                for (int i = 0; i < martLights.Length; i++)
                {
                    var l = martLights[i];
                    if (!l) continue;
                    l.color = Color.Lerp(lightColor0[i], new Color(0.95f, 0.22f, 0.1f), s);
                    l.intensity = Mathf.Lerp(lightIntensity0[i], lightIntensity0[i] * 0.45f, s);
                    // the beam climbs the wall as the sun sinks
                    l.transform.rotation = Quaternion.Euler(Mathf.Lerp(84f, 28f, s), 270f, 0f);
                }
            if (martBeams != null)
                foreach (var b in martBeams)
                    if (b) b.enabled = s < 0.5f;
        }

        // ================================================================== 5. out into the dusk

        IEnumerator Ending()
        {
            Busy = true;
            CurrentStage = Stage.Done;
            SetInputs(false);
            hud.ClearQueue();
            hud.SetObjective(null, null);

            Transform pt = player.transform;
            pt.rotation = Quaternion.Euler(0f, 200f, 0f);
            cam.cinematic = true;
            cam.cinePos = pt.position + new Vector3(-3.2f, 2.2f, -6.5f);
            cam.cineRot = Quaternion.LookRotation(pt.position + Vector3.up * 1.4f - cam.cinePos);

            yield return Line(N("차가운 저녁 바람이 땀에 젖은 목덜미를 친다."), 3.6f);
            yield return Line(N("해는 이미 폐허의 능선 너머로 반쯤 가라앉았다."), 3.4f);
            yield return Line("배는 여전히 고프다. 빵 한 조각도 건지지 못했다.", 3.4f);
            yield return Line("그래도 배낭엔 썩지 않는 소금이랑 날 선 칼이 있다.", 3.8f);
            yield return Line("바람 피할 곳부터 찾자. 어둠이랑 추위를 쫓을 불도.", 4f);
            yield return Line("성냥도 라이터도 없다. 비벼서 붙이는 수밖에.", 3.4f);
            yield return Line(N("세상이 멸망한 지 50년."), 3f);
            yield return Line(N("이제 내 손으로, 첫 번째 불을 피우러 간다."), 3.6f);
            yield return new WaitForSeconds(0.4f);

            // the series title over the ruins: the camera cranes up and back while 「문명」 settles in
            Vector3 camFrom = cam.cinePos;
            Vector3 camTo = pt.position + new Vector3(-6.5f, 6.5f, -14f);
            Vector3 lookAt = pt.position + Vector3.up * 2.6f;
            StartCoroutine(Crane(camFrom, camTo, lookAt, 7f));
            yield return new WaitForSeconds(1.2f);
            yield return hud.ShowSeriesTitle(2.8f);
            yield return new WaitForSeconds(3.2f);
            yield return hud.FadeTo(1f, 2.5f);
            yield return new WaitForSeconds(0.6f);
            bool hasNext = SceneManager.GetActiveScene().buildIndex + 1 < SceneManager.sceneCountInBuildSettings;
            string keys = (hasNext ? "Enter  EP.1 첫 번째 불        " : "") + "R  다시 하기        Esc  종료";
            yield return hud.ShowFooter($"다음 이야기 · EP.1 첫 번째 불\n\n<size=22><color=#9a9a9a>{keys}</color></size>", 1.5f, -300f);
            canLeave = true;
            Finished = true;
        }

        IEnumerator Crane(Vector3 from, Vector3 to, Vector3 lookAt, float seconds)
        {
            for (float t = 0f; t < seconds && cam.cinematic; t += Time.deltaTime)
            {
                cam.cinePos = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                cam.cineRot = Quaternion.LookRotation(lookAt - cam.cinePos);
                yield return null;
            }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
