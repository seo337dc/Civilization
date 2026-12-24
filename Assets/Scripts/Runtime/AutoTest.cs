using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Civ
{
    /// <summary>
    /// Headless smoke test: run the player with "-civ-autotest" and it plays EP.1 start to finish,
    /// logging "[AUTOTEST] PASS" or "[AUTOTEST] FAIL ..." and quitting.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Environment.GetCommandLineArgs().Contains("-civ-autotest")) return;
            var go = new GameObject("AutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoTest>();
        }

        IEnumerator Start()
        {
            Time.timeScale = 4f;
            ItemShowcase.AutoClose = true;
            PaperCut.Auto = true;
            if (Environment.GetCommandLineArgs().Contains("-civ-ep1") && SceneManager.GetActiveScene().buildIndex == 0)
            {
                SceneManager.LoadScene(1);
                yield return null;
                yield return null;
            }
            var ep0 = FindAnyObjectByType<EP0Director>();
            if (ep0) { yield return RunEP0(ep0); yield break; }

            var quest = FindAnyObjectByType<QuestManager>();
            var interactor = FindAnyObjectByType<Interactor>();
            var fire = FindAnyObjectByType<FirePit>();
            var hud = FindAnyObjectByType<HUD>();
            if (!quest || !interactor || !fire || !hud) { Fail("missing systems"); yield break; }

            yield return new WaitForSecondsRealtime(1.2f);
            yield return Snap("1_intro");
            float t0 = Time.time;
            while (quest.CurrentStep == QuestManager.Step.Intro)
            {
                if (Time.time - t0 > 60f) { Fail("intro never finished"); yield break; }
                yield return null;
            }
            Debug.Log("[AUTOTEST] intro done, step=" + quest.CurrentStep);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Snap("2_gameplay");
            var cc = interactor.GetComponent<CharacterController>();

            // step 1: find shelter. Two wrong spots first, then the lot behind the wall
            if (quest.CurrentStep != QuestManager.Step.Shelter) { Fail("expected the shelter step"); yield break; }
            var warmth = interactor.GetComponent<Warmth>();
            foreach (var name in new[] { "OpenRoad", "Flooded", "BehindWall" })
            {
                var spot = ShelterSpot.All.FirstOrDefault(x => x.name == name);
                if (!spot) { Fail("no shelter spot " + name); yield break; }
                Teleport(cc, spot.transform.position + new Vector3(0.6f, 0.1f, -0.6f));
                yield return WaitFor(() => spot.Visited, 5f, "visit " + name);
                if (failed) yield break;
                yield return new WaitForSecondsRealtime(0.5f);
                Debug.Log($"[AUTOTEST] spot {name} step={quest.CurrentStep} cold={warmth.ColdScale}");
                yield return Snap("2_spot_" + name);
                if (!spot.correct && quest.CurrentStep != QuestManager.Step.Shelter) { Fail("a wrong spot ended the shelter step"); yield break; }
            }
            if (quest.CurrentStep != QuestManager.Step.Gather) { Fail("expected Gather after finding shelter"); yield break; }

            // the cold at its worst: frost, haze, sway and a slow walk, then back to normal
            Teleport(cc, new Vector3(0f, 0.1f, 20f));
            warmth.value = warmth.max * 0.04f;
            yield return new WaitForSecondsRealtime(1.5f);
            float slow = interactor.GetComponent<PlayerController>().SpeedMultiplier;
            Debug.Log($"[AUTOTEST] freezing speed={slow:0.00}");
            yield return Snap("2_freezing");
            if (slow > 0.7f) { Fail("freezing should slow the walk"); yield break; }
            warmth.value = warmth.max * 0.7f;

            bool cardShot = false;
            foreach (var p in Interactables.All.OfType<Pickup>().ToList())
            {
                Teleport(cc, p.transform.position + Vector3.back * 0.8f);
                yield return null;
                yield return null;
                p.Interact(interactor);
                yield return null;
                if (ItemShowcase.Busy && !cardShot) { cardShot = true; yield return new WaitForSecondsRealtime(0.7f); yield return Snap("item_card"); }
            }
            var inv = interactor.Inventory;
            Debug.Log($"[AUTOTEST] inventory stick={inv.Count(ItemIds.Stick)} grass={inv.Count(ItemIds.Grass)} stone={inv.Count(ItemIds.Stone)} step={quest.CurrentStep}");
            if (quest.CurrentStep != QuestManager.Step.Build) { Fail("expected Build step"); yield break; }
            yield return WaitFor(() => !ItemShowcase.Busy, 30f, "item cards");
            if (failed) yield break;
            foreach (var id in new[] { ItemIds.Stick, ItemIds.Grass, ItemIds.Stone })
                if (!Journal.Has("item_" + id)) { Fail("no record page for " + id); yield break; }

            Teleport(cc, fire.transform.position + Vector3.right * 1.5f);
            yield return null;
            fire.Interact(interactor);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Snap("3_built");
            if (fire.CurrentState != FirePit.State.Built) { Fail("fire pit not built"); yield break; }

            if (!interactor.Inventory.Has(ItemIds.Knife, 1)) { Fail("knife not carried over from EP.0"); yield break; }
            if (!interactor.Inventory.HasBag || !interactor.Inventory.Has(ItemIds.Salt, 1)) { Fail("bag/salt not carried over from EP.0"); yield break; }
            foreach (var id in CarryOver.Pages)
                if (!Journal.Has("item_" + id)) { Fail("EP.0 record page missing: " + id); yield break; }
            if (quest.CurrentStep != QuestManager.Step.Carve) { Fail("expected Carve step"); yield break; }
            for (float h = 0f; h < 0.6f; h += 0.05f) { fire.SetHoldProgress(h); yield return null; }
            yield return Snap("3b_carving");
            fire.Interact(interactor);
            yield return null;
            if (fire.CurrentState != FirePit.State.Carved || quest.CurrentStep != QuestManager.Step.Ignite) { Fail("groove not carved"); yield break; }

            // first attempt: the long slow push fails
            for (float h = 0f; h < 1f; h += 0.05f) { fire.SetHoldProgress(h); yield return null; }
            fire.Interact(interactor);
            yield return null;
            if (fire.CurrentState != FirePit.State.Carved || !fire.Learned || quest.CurrentStep != QuestManager.Step.Rhythm) { Fail("first rub should fail"); yield break; }
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Snap("3c_failed");

            // second attempt: the stroke game, auto-played
            FireRub.Auto = true;
            fire.Interact(interactor);
            yield return null;
            if (!fire.rub || !fire.rub.Running) { Fail("stroke game did not start"); yield break; }
            yield return WaitFor(() => fire.rub.Heat > 60f, 30f, "rub heat");
            if (failed) yield break;
            yield return Snap("3d_rubbing");
            if (fire.bench && !fire.bench.Active) { Fail("rubbing should be in the close-up view"); yield break; }
            yield return WaitFor(() => fire.CurrentState == FirePit.State.Ember, 30f, "rub to ember");
            if (failed) yield break;
            if (quest.CurrentStep != QuestManager.Step.Ember || fire.rub.Running) { Fail("expected the ember step, standing"); yield break; }
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snap("3e_ember");

            // move the ember into the grass: blowing starts by itself
            FireBlow.Auto = true;
            fire.Interact(interactor);
            yield return null;
            if (fire.CurrentState != FirePit.State.Nest || !fire.blow || !fire.blow.Running) { Fail("blowing did not start"); yield break; }
            yield return WaitFor(() => fire.blow.Glow > 30f, 30f, "blow smoke");
            if (failed) yield break;
            yield return Snap("3f0_smoke");
            yield return WaitFor(() => fire.blow.Glow > 55f, 30f, "blow glow");
            if (failed) yield break;
            yield return Snap("3f_blowing");
            yield return WaitFor(() => fire.CurrentState == FirePit.State.Flame, 30f, "blow to flame");
            if (failed) yield break;
            if (quest.CurrentStep != QuestManager.Step.Kindle) { Fail("expected the kindle step"); yield break; }
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snap("3g_flame");

            // left alone the grass burns down to a glow, and has to be blown on again
            yield return WaitFor(() => fire.CurrentState == FirePit.State.Nest, 30f, "grass burning down");
            if (failed) yield break;
            if (!fire.Smouldering || quest.CurrentStep != QuestManager.Step.Blow) { Fail("expected to blow again after burning down"); yield break; }
            fire.Interact(interactor);
            yield return null;
            if (!fire.blow.Running) { Fail("second blowing did not start"); yield break; }
            yield return WaitFor(() => fire.CurrentState == FirePit.State.Flame, 30f, "second blow to flame");
            if (failed) yield break;

            fire.Interact(interactor);
            yield return null;
            if (fire.CurrentState != FirePit.State.Kindled || quest.CurrentStep != QuestManager.Step.Feed) { Fail("twigs not laid"); yield break; }
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Snap("3h_kindled");
            fire.Interact(interactor);
            yield return null;
            if (fire.CurrentState != FirePit.State.Lit || quest.CurrentStep != QuestManager.Step.Done) { Fail("fire not lit"); yield break; }
            if (!FirePit.IsWarmAt(interactor.transform.position)) { Fail("player not warm near fire"); yield break; }

            yield return new WaitForSecondsRealtime(3f);
            yield return Snap("4_fire");
            yield return new WaitForSecondsRealtime(3.6f); // the ending runs at 4x speed: rain starts here
            yield return Snap("5_rain");
            yield return WaitFor(() => quest.director && quest.director.Finished, 90f, "ending");
            if (failed) yield break;
            yield return Snap("6_end");
            Debug.Log("[AUTOTEST] PASS");
            Application.Quit(0);
        }

        IEnumerator RunEP0(EP0Director dir)
        {
            var interactor = FindAnyObjectByType<Interactor>();
            var pack = FindAnyObjectByType<BackpackPickup>();
            var cc = interactor ? interactor.GetComponent<CharacterController>() : null;
            if (!interactor || !pack || !cc || !dir.hud) { Fail("EP0 missing systems"); yield break; }

            yield return new WaitForSecondsRealtime(1.5f);
            yield return Snap("ep0_1_lying");
            float t0 = Time.time;
            bool sitShot = false;
            float lowest = 1f, lowestAt = 0f;
            while (dir.CurrentStage == EP0Director.Stage.Intro)
            {
                if (dir.player.GetUp >= 0f)
                {
                    float l = dir.player.LowestAboveGround();
                    if (l < lowest) { lowest = l; lowestAt = dir.player.GetUp; }
                }
                if (!sitShot && dir.player.GetUp >= 0.3f) { sitShot = true; yield return Snap("ep0_2_sitting"); }
                if (Time.time - t0 > 120f) { Fail("EP0 intro never finished"); yield break; }
                yield return null;
            }
            Debug.Log($"[AUTOTEST] EP0 intro done: lowest body point during get-up {lowest * 100f:F1}cm above ground (at t={lowestAt:F2}); standing sole {dir.player.LowestAboveGround() * 100f:F1}cm");
            if (lowest < -0.01f) Fail("body went through the ground while getting up");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Snap("ep0_3_explore");

            var pois = FindObjectsByType<Examine>(FindObjectsSortMode.None);
            if (pois.Length < dir.examineGoal) { Fail("not enough points of interest: " + pois.Length); yield break; }
            var markPoi = System.Array.Find(pois, x => x.IsAvailable && !string.IsNullOrEmpty(x.label)) ?? pois[0];
            Teleport(cc, markPoi.transform.position + new Vector3(-Mathf.Sign(markPoi.transform.position.x) * 2.2f, 0f, -1.4f));
            cc.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(markPoi.transform.position - cc.transform.position, Vector3.up));
            yield return new WaitForSecondsRealtime(1f);
            if (interactor.Current == null) Debug.Log("[AUTOTEST] marker shot: nothing targeted");
            yield return Snap("ep0_marker");
            foreach (var e in pois)
            {
                Teleport(cc, e.transform.position + new Vector3(-Mathf.Sign(e.transform.position.x) * 1.6f, 0f, 0f));
                yield return null;
                e.Interact(interactor);
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Debug.Log("[AUTOTEST] examined=" + dir.ExaminedCount + " stage=" + dir.CurrentStage);
            if (dir.CurrentStage != EP0Director.Stage.GoInside) { Fail("expected GoInside"); yield break; }

            Teleport(cc, new Vector3(-8.5f, 0.15f, 69.6f));
            cc.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snap("ep0_4_door");
            Teleport(cc, new Vector3(-17f, 0.05f, 70f));
            yield return null;
            yield return null;
            if (dir.CurrentStage != EP0Director.Stage.Search) { Fail("expected Search inside the shop"); yield break; }
            cc.transform.rotation = Quaternion.LookRotation(pack.transform.position - cc.transform.position);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snap("ep0_5_inside");

            pack.Interact(interactor);
            yield return null;
            yield return WaitFor(() => ItemShowcase.Busy, 20f, "backpack card");
            if (failed) yield break;
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Snap("ep0_item_backpack");
            if (dir.player.backpackGear && !dir.player.backpackGear.activeSelf) { Fail("backpack not equipped"); yield break; }
            yield return WaitFor(() => dir.CurrentStage == EP0Director.Stage.GoMart && !dir.Busy, 90f, "backpack scene");
            if (failed) yield break;
            yield return Snap("ep0_6_backpack");

            // walk out of the shop, then into the supermarket
            Teleport(cc, new Vector3(-4f, 0.1f, 70f));
            yield return new WaitForSecondsRealtime(1f);
            if (!dir.martGlint || !dir.martGlint.activeSelf) { Fail("mart glint not shown"); yield break; }
            Teleport(cc, new Vector3(8.5f, 0.2f, 107.5f));
            cc.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snap("ep0_7_martfront");
            Teleport(cc, new Vector3(13f, 0.1f, 107.5f));
            yield return WaitFor(() => dir.CurrentStage == EP0Director.Stage.Mart && !dir.Busy, 30f, "enter mart");
            if (failed) yield break;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Snap("ep0_8_mart");

            var stories = FindObjectsByType<Examine>(FindObjectsSortMode.None).Where(e => !string.IsNullOrEmpty(e.id)).ToList();
            foreach (var id in new[] { "showcase", "snack", "grain", "cans", "salt", "knife", "paper" })
            {
                var e = stories.FirstOrDefault(x => x.id == id);
                if (!e) { Fail("missing story point " + id); yield break; }
                if (!e.IsAvailable) { Fail(id + " not available"); yield break; }
                Vector3 to = e.transform.position;
                Teleport(cc, to + (new Vector3(13f, 0f, 110f) - to).normalized * 1.3f);
                yield return null;
                e.Interact(interactor);
                yield return null;
                if (id == "cans")
                {
                    yield return WaitFor(() => ItemShowcase.Busy, 60f, "can card");
                    if (failed) yield break;
                    yield return new WaitForSecondsRealtime(0.7f);
                    yield return Snap("ep0_can_card");
                    yield return WaitFor(() => dir.AwaitingChoice, 60f, "can choice");
                    if (failed) yield break;
                    yield return Snap("ep0_9_cans");
                    dir.Choose(true);
                }
                if (id == "snack")
                {
                    yield return WaitFor(() => ItemShowcase.Busy, 30f, "snack card");
                    if (failed) yield break;
                    yield return new WaitForSecondsRealtime(0.7f);
                    yield return Snap("ep0_snack_card");
                    yield return WaitFor(() => Journal.Has("item_snack"), 60f, "snack record");
                    if (failed) yield break;
                    yield return Snap("ep0_snack_after");
                    if (!Journal.Entries.Find(x => x.id == "item_snack").picture) { Fail("snack record has no picture"); yield break; }
                    if (!System.IO.File.Exists(System.IO.Path.Combine(Journal.Folder, "records.json"))) { Fail("records.json not written"); yield break; }
                }
                if (id == "knife")
                {
                    yield return WaitFor(() => !dir.Busy, 90f, "knife");
                    if (failed) yield break;
                    yield return Snap("ep0_knife_taken");
                }
                if (id == "paper")
                {
                    if (!dir.paperCut) { Fail("paper cut not wired"); yield break; }
                    yield return WaitFor(() => dir.paperCut.Progress > 0.5f, 60f, "paper cut start");
                    if (failed) yield break;
                    yield return Snap("ep0_paper_cutting");
                    yield return WaitFor(() => dir.paperCut.Progress >= 1f, 30f, "paper cut end");
                    if (failed) yield break;
                    yield return new WaitForSecondsRealtime(1.2f);
                    yield return Snap("ep0_paper_cut");
                }
                yield return WaitFor(() => !dir.Busy, 90f, id);
                if (failed) yield break;
                Debug.Log("[AUTOTEST] " + id + " done, keyFinds=" + dir.KeyFinds + " stage=" + dir.CurrentStage);
            }
            if (dir.CurrentStage != EP0Director.Stage.Drawer) { Fail("expected Drawer stage"); yield break; }
            if (interactor.Inventory.Count(ItemIds.Salt) != 1 || interactor.Inventory.Count(ItemIds.Knife) != 1) { Fail("salt/knife not in inventory"); yield break; }
            if (!interactor.Inventory.HasBag) { Fail("bag flag not set"); yield break; }
            dir.hud.SetBagOpen(true);
            yield return new WaitForSecondsRealtime(0.4f);
            if (!UIState.Modal) { Fail("bag window did not open"); yield break; }
            yield return Snap("ep0_bag");
            dir.hud.SetBagOpen(false);
            yield return new WaitForSecondsRealtime(0.3f);
            if (interactor.Inventory.Count(ItemIds.Can) != 0) { Fail("the rotten can went into the bag"); yield break; }
            foreach (var id in new[] { ItemIds.Backpack, ItemIds.Can, ItemIds.Salt, ItemIds.Knife })
                if (!Journal.Has("item_" + id)) { Fail("no record page for " + id); yield break; }
            dir.hud.SetJournalOpen(true);
            yield return new WaitForSecondsRealtime(0.4f);
            if (!dir.hud.JournalOpen) { Fail("journal window did not open"); yield break; }
            yield return Snap("ep0_journal");
            dir.hud.ShowJournalPage("item_salt");
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Snap("ep0_journal_salt");
            dir.hud.ShowJournalPage("item_snack");
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Snap("ep0_journal_snack");
            dir.hud.ShowJournalPage("item_can");
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Snap("ep0_journal_can");
            dir.hud.SetJournalOpen(false);
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[AUTOTEST] records saved to " + Journal.Folder);

            var drawer = stories.First(x => x.id == "drawer");
            Teleport(cc, drawer.transform.position + Vector3.forward * 1f);
            yield return null;
            drawer.Interact(interactor);
            yield return WaitFor(() => !dir.Busy, 60f, "drawer");
            if (failed) yield break;
            if (dir.CurrentStage != EP0Director.Stage.Storage) { Fail("expected Storage stage"); yield break; }
            var storage = stories.First(x => x.id == "storage");
            Teleport(cc, storage.transform.position + Vector3.left * 1.2f);
            yield return null;
            storage.Interact(interactor);
            yield return WaitFor(() => dir.CurrentStage == EP0Director.Stage.Escape, 90f, "storage / sunset");
            if (failed) yield break;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Snap("ep0_10_sunset");

            Teleport(cc, new Vector3(7f, 0.2f, 107.5f));
            t0 = Time.time;
            bool endShot = false, seriesShot = false;
            var endHud = FindFirstObjectByType<HUD>();
            while (!dir.Finished)
            {
                if (!endShot && Time.time - t0 > 8f) { endShot = true; yield return Snap("ep0_11_outside"); }
                if (!seriesShot && endHud && endHud.SeriesTitleUp) { seriesShot = true; yield return Snap("ep0_11_series"); }
                if (Time.time - t0 > 150f) { Fail("EP0 ending never finished"); yield break; }
                yield return null;
            }
            yield return Snap("ep0_12_title");
            Debug.Log("[AUTOTEST] PASS");
            Application.Quit(0);
        }

        bool failed;

        IEnumerator WaitFor(Func<bool> cond, float timeout, string what)
        {
            float t0 = Time.time;
            while (!cond())
            {
                if (Time.time - t0 > timeout) { failed = true; Fail("timed out waiting for " + what); yield break; }
                yield return null;
            }
        }

        static IEnumerator Snap(string name)
        {
            if (Application.isBatchMode) yield break;
            yield return new WaitForEndOfFrame();
            string dir = System.IO.Path.Combine(Application.dataPath, "..", "..", "Screens");
            System.IO.Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "game_" + name + ".png"));
            yield return null;
        }

        static void Teleport(CharacterController cc, Vector3 pos)
        {
            cc.enabled = false;
            cc.transform.position = pos + Vector3.up * 0.1f;
            cc.enabled = true;
        }

        static void Fail(string why)
        {
            Debug.LogError("[AUTOTEST] FAIL " + why);
            Application.Quit(1);
        }
    }
}
