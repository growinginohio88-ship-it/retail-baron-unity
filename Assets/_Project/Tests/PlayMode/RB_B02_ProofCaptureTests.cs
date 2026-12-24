using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RetailBaron.Characters;
using RetailBaron.Core;
using RetailBaron.Simulation;
using RetailBaron.Store;
using RetailBaron.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RetailBaron.Tests.PlayMode
{
    /// <summary>
    /// RB-B02 PlayMode proof capture suite: captures live after-state screenshots at
    /// phone portrait aspect (1080x1920) into RB_B02_PROOF_DIR (or temp fallback).
    /// Covers Title/Help, Starter Rank 1 vs Rank 5 progression, Baron stages 1/3/4/5,
    /// cast lineup, and unified Price/Shopper cards.
    /// </summary>
    public class RB_B02_ProofCaptureTests
    {
        static string OutDir =>
            Environment.GetEnvironmentVariable("RB_B02_PROOF_DIR")
            ?? Path.Combine(Path.GetTempPath(), "rb_b02_proof");

        static UiButton FindButton(Component root, string name)
        {
            foreach (var b in root.GetComponentsInChildren<UiButton>(true))
                if (b.name == name) return b;
            return null;
        }

        static void SnapCam(Camera cam, string fileName, int w = 720, int h = 1280)
        {
            Directory.CreateDirectory(OutDir);
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture;
            var prevAct = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, fileName + ".png"), tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = prevAct;
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator CaptureB02VisualProofFrames()
        {
            SaveService.Delete();
            yield return SceneManager.LoadSceneAsync("Store");
            yield return new WaitForSecondsRealtime(1.2f);
            var loop = UnityEngine.Object.FindFirstObjectByType<GameLoop>();
            var view = UnityEngine.Object.FindFirstObjectByType<StoreView>();
            var hud = UnityEngine.Object.FindFirstObjectByType<GameHud>();
            Assert.IsNotNull(loop); Assert.IsNotNull(view); Assert.IsNotNull(hud);

            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (canvas != null && view.cam != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = view.cam;
                canvas.planeDistance = 2f;
            }

            // Wait for title PLAY + Settings + Help to go live
            UiButton play = null;
            for (int i = 0; i < 60 && play == null; i++)
            {
                var c = FindButton(hud, "Play");
                if (c != null && c.gameObject.activeInHierarchy) play = c;
                else yield return new WaitForSecondsRealtime(0.15f);
            }
            Assert.IsNotNull(play, "Title PLAY became live");
            yield return null;
            SnapCam(view.cam, "01_b02_title_ready");

            // Tap Help on title screen and capture modal
            var help = FindButton(hud, "TitleHelp");
            Assert.IsNotNull(help, "TitleHelp exists");
            help.onClick.Invoke();
            yield return null;
            SnapCam(view.cam, "02_b02_title_help_modal");

            // Dismiss modal via _modalBtn & enter game
            var modalObj = GameObject.Find("Modal");
            if (modalObj != null)
            {
                var ok = modalObj.GetComponentInChildren<UiButton>(false);
                if (ok != null) ok.onClick.Invoke();
            }
            yield return null;
            play.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);

            // Starter Rank 1 modest store (no stray centre pinstripe, rimmed SetupCard)
            yield return null;
            SnapCam(view.cam, "03_b02_starter_rank1");

            // Open store, add a shelf, advance to Rank 5 to prove visual progression
            var sim = loop.Sim;
            sim.Cash = 50000;
            sim.TryBuyFixture(FixtureKind.CashRegister, out _);
            sim.TryBuyFixture(FixtureKind.ProduceTable, out _);
            sim.QuickLayout();
            var shelf = sim.Shelves[sim.Shelves.Count - 1];
            sim.AssignProduct(shelf, 0, out _);
            sim.RestockShelf(shelf);
            sim.TryOpenStore();
            view.SetLayoutMode(false);
            yield return new WaitForSecondsRealtime(0.4f);

            // Capture Price Card (gold-rimmed Baron Deco card)
            var openPrice = typeof(GameHud).GetMethod("OpenPriceCard",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            openPrice?.Invoke(hud, new object[] { shelf.Product });
            yield return null;
            SnapCam(view.cam, "04_b02_price_card");
            var closeCards = typeof(GameHud).GetMethod("CloseCards",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            closeCards?.Invoke(hud, null);

            // Advance to Rank 5 and rebuild dressing to verify material progression
            while (sim.Tier < 5) { sim.Cash += 100000; sim.Tier++; }
            view.RefreshLayoutVisuals();
            yield return new WaitForSecondsRealtime(0.5f);
            SnapCam(view.cam, "05_b02_rank5_empire");

            // Stage shots for Baron stages 1, 3, 4, 5 (front & back) + staff/shopper cast lineup
            var stageRoot = new GameObject("B02Stage");
            stageRoot.transform.position = new Vector3(0f, -140f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.SetParent(stageRoot.transform, false);
            floor.transform.localScale = new Vector3(2f, 1f, 2f);
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.transform.SetParent(stageRoot.transform, false);
            back.transform.localPosition = new Vector3(0f, 3f, -3.5f);
            back.transform.localScale = new Vector3(14f, 7f, 0.2f);
            var backMat = new Material(Shader.Find("Unlit/Color"));
            backMat.color = new Color(0.98f, 0.94f, 0.86f);
            back.GetComponent<MeshRenderer>().sharedMaterial = backMat;
            var sunGo = new GameObject("StageSun");
            sunGo.transform.SetParent(stageRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(38f, -22f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.3f; sun.color = new Color(1f, 0.95f, 0.88f);
            var camGo = new GameObject("StageCam");
            camGo.transform.SetParent(stageRoot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.98f, 0.94f, 0.86f);

            foreach (int st in new[] { 1, 3, 4, 5 })
            {
                var baron = Cast282.Spawn("Baron", "baron", 0);
                Assert.IsNotNull(baron);
                baron.transform.SetParent(stageRoot.transform, false);
                baron.transform.localPosition = Vector3.zero;
                BaronStages.Apply(baron, st);
                var anim = baron.GetComponentInChildren<Animator>();
                if (anim != null) { anim.Play("HappyIdle", 0, 0.3f); anim.speed = 0f; }
                cam.transform.position = stageRoot.transform.position + new Vector3(0.25f, 1.48f, 2.85f);
                cam.transform.LookAt(stageRoot.transform.position + new Vector3(0f, 1.05f, 0f));
                yield return null;
                SnapCam(cam, $"06_b02_baron_stage{st}_front");
                if (st == 5)
                {
                    baron.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    yield return null;
                    SnapCam(cam, "07_b02_baron_stage5_back");
                }
                UnityEngine.Object.Destroy(baron);
                yield return null;
            }

            // Staff + Shopper lineup (with janitor Teal badge & customer spectacles)
            var lineup = new List<GameObject>();
            var specs = new (string v, string r, int seed, float x)[]
            {
                ("MeganCashier", "cashier", 1, -1.6f),
                ("LouiseManager", "manager", 2, -0.8f),
                ("PeteStocker", "stocker", 3, 0.0f),
                ("AdamB", "janitor", 4, 0.8f),
                ("SophieA", "customer", 33, 1.6f), // seed 33 -> pick 3 (glasses)
            };
            foreach (var sp in specs)
            {
                var g = Cast282.Spawn(sp.v, sp.r, sp.seed);
                Assert.IsNotNull(g);
                g.transform.SetParent(stageRoot.transform, false);
                g.transform.localPosition = new Vector3(sp.x, 0f, 0f);
                var anim = g.GetComponentInChildren<Animator>();
                if (anim != null) { anim.Play("HappyIdle", 0, 0.3f); anim.speed = 0f; }
                lineup.Add(g);
            }
            cam.transform.position = stageRoot.transform.position + new Vector3(0f, 1.55f, 6.2f);
            cam.transform.LookAt(stageRoot.transform.position + new Vector3(0f, 0.95f, 0f));
            yield return null;
            SnapCam(cam, "08_b02_cast_lineup");

            foreach (var g in lineup) UnityEngine.Object.Destroy(g);
            UnityEngine.Object.Destroy(stageRoot);
        }
    }
}
