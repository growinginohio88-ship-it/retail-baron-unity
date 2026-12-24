using UnityEngine;
using RetailBaron.Simulation;

namespace RetailBaron.Store.LowPoly
{
    /// <summary>
    /// RB-B03 Wave 1 (Mark, 2026-12-24): shelves are OPEN-TOP and simple —
    /// no header/top panel, so top-board stock and fullness read from the
    /// camera above. Fancy dressing (candy frame, gold trim, brass rails,
    /// crowned-cart end-cap) appears only on the Premium fixture style
    /// (style 1, +2 stock in sim); Standard (style 0) is plain walnut/cream.
    /// Cased fixtures (fridge/freezer/bakery/dairy/vending) keep their case
    /// top and sign band — those are functional case parts, not shelf tops. Fridge / Freezer variants (working fixtures:
    /// they hold and sell chilled/frozen stock in sim) keep the frame and add
    /// two framed glass doors, a pale lit interior and a cold sign band — the
    /// 2.8 single flat glass pane read as a flat sheet (Mark, 2.8.1). The flat
    /// show-only decor freezer that stood in the starting store is removed
    /// outright (StoreView.BuildDressing); this is not a replacement for it.
    /// Products are individual low-poly blocks with
    /// DISTINCT silhouettes and label colours per kind (ProductKinds): cereal box,
    /// milk carton (gable top), bread loaf, can, produce crate, frozen box, bottle,
    /// generic box — every one reads at phone size. Each product's primary material
    /// is its own label colour from the shared library (never a shared wash).
    /// Budget: unit ~350 tris, products ≤ ~120 tris each (caps: 3k / 500).
    /// </summary>
    public static class ShelfUnitModel
    {
        public const float Width = 1.9f;
        public const float Height = 1.78f;
        /// <summary>Top-surface Y of the 4 boards (StoreView lays product units on these).</summary>
        public static readonly float[] BoardHeights = { 0.26f, 0.66f, 1.06f, 1.46f };
        public const float UsableWidth = 1.62f;
        public const float FrontZ = 0.10f;

        /// <summary>Frame height for open shelves: posts/back end just above
        /// the 1.46 m top board. Cased fixtures keep the full Height.</summary>
        public const float OpenFrameHeight = 1.58f;

        public static bool IsCased(FixtureKind kind) =>
            kind == FixtureKind.Fridge || kind == FixtureKind.Freezer ||
            kind == FixtureKind.BakeryCase || kind == FixtureKind.BakeryCounter ||
            kind == FixtureKind.DairyCase || kind == FixtureKind.DrinksVending;

        /// <param name="style">Fixture style: 0 Standard (simple), 1 Premium (fancy).</param>
        public static GameObject Build(FixtureKind kind, int style = 0)
        {
            bool chilled = kind == FixtureKind.Fridge || kind == FixtureKind.Freezer;
            bool cased = IsCased(kind);
            bool premium = style == 1;
            float frameH = cased ? Height : OpenFrameHeight;
            var root = new GameObject(chilled ? "ShelfUnit_" + kind : "ShelfUnit");
            var t = root.transform;
            var maroon = LowPolyPalette.MaroonMat;
            var maroonDark = LowPolyPalette.MaroonDarkMat;
            var gold = LowPolyPalette.GoldMat;
            var cream = LowPolyPalette.CreamMat;
            // Standard shelves are plain walnut/cream; Premium earns the candy/gold.
            var frame = premium || cased ? maroon : LowPolyPalette.Mat(LowPolyPalette.WoodLight);
            var frameDark = premium || cased ? maroonDark : LowPolyPalette.Mat(LowPolyPalette.Wood);

            // back panel + side posts (open shelves: no top panel/header)
            LowPolyKit.InsetBoxPart(t, "BackPanel", cased || premium ? maroonDark : cream, new Vector3(0f, frameH / 2f, -0.24f), new Vector3(Width, frameH, 0.07f), 0.06f);
            foreach (float sx in new[] { -1f, 1f })
            {
                LowPolyKit.InsetBoxPart(t, "Post", frame, new Vector3(sx * (Width / 2f - 0.06f), frameH / 2f, 0.16f), new Vector3(0.12f, frameH, 0.12f), 0.2f);
                LowPolyKit.InsetBoxPart(t, "PostBack", frame, new Vector3(sx * (Width / 2f - 0.06f), frameH / 2f, -0.24f), new Vector3(0.12f, frameH, 0.12f), 0.2f);
                if (premium && !cased)
                    LowPolyKit.BoxPart(t, "PremiumRail", gold, new Vector3(sx * (Width / 2f + 0.01f), frameH / 2f, 0.16f), new Vector3(0.035f, frameH - 0.15f, 0.035f));
            }
            // plinth; header only on cased fixtures (functional case top)
            LowPolyKit.BoxPart(t, "Plinth", frameDark, new Vector3(0f, 0.07f, -0.04f), new Vector3(Width, 0.14f, 0.62f));
            if (premium && !cased)
            {
                LowPolyKit.BoxPart(t, "PremiumPlinthTrim", gold, new Vector3(0f, 0.135f, 0.28f), new Vector3(Width, 0.03f, 0.03f));
                for (int i = 0; i < 5; i++)
                    LowPolyKit.BoxPart(t, "PremiumSunburst", gold, new Vector3(-0.24f + i * 0.12f, 0.06f, 0.285f), new Vector3(0.045f, 0.09f, 0.02f));
            }
            if (cased)
            {
                LowPolyKit.InsetBoxPart(t, "Header", maroon, new Vector3(0f, Height - 0.09f, -0.04f), new Vector3(Width, 0.18f, 0.62f), 0.1f);
                LowPolyKit.BoxPart(t, "HeaderTrim", gold, new Vector3(0f, Height - 0.195f, 0.24f), new Vector3(Width, 0.045f, 0.04f));
            }
            // 4 cream boards; gold front strips only when Premium/cased
            for (int i = 0; i < BoardHeights.Length; i++)
            {
                float y = BoardHeights[i];
                LowPolyKit.BoxPart(t, "Board" + i, cream, new Vector3(0f, y - 0.03f, -0.04f), new Vector3(Width - 0.10f, 0.06f, 0.58f));
                if (premium || cased)
                    LowPolyKit.BoxPart(t, "BoardTrim" + i, gold, new Vector3(0f, y - 0.015f, 0.26f), new Vector3(Width - 0.10f, 0.035f, 0.03f));
            }
            if (premium || cased)
            {
                // crowned-cart end-cap on the right end (spec motif)
                var cap = LowPolyKit.CrownedCart(t, "EndCapCart", new Vector3(Width / 2f + 0.045f, frameH - 0.12f, -0.04f), 1.1f, gold);
                cap.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }

            if (chilled)
            {
                bool freezer = kind == FixtureKind.Freezer;
                var steel = LowPolyPalette.Mat(LowPolyPalette.Steel);
                // pale blue-white interior back, SELF-LIT (2.8.1 QA: behind
                // glass in shadow it read dark grey and swallowed the
                // goods): emissive so the case glows like a real fridge and
                // the stock silhouettes against it.
                LowPolyKit.BoxPart(t, "ColdInterior",
                    LowPolyPalette.EmissiveMat(new Color(0.88f, 0.94f, 0.98f), new Color(0.50f, 0.62f, 0.70f)),
                    new Vector3(0f, Height / 2f - 0.02f, -0.195f), new Vector3(Width - 0.22f, Height - 0.32f, 0.02f));
                // two framed glass doors (frames + centre mullion give the front
                // real depth; the 2.8 single pane read flat)
                float doorW = (Width - 0.28f) / 2f, doorH = Height - 0.38f, doorY = Height / 2f - 0.06f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    float cx = sx * (doorW / 2f + 0.035f);
                    var glass = LowPolyKit.BoxPart(t, "GlassDoor", LowPolyPalette.GlassMat,
                        new Vector3(cx, doorY, 0.255f), new Vector3(doorW, doorH, 0.02f));
                    var glassRenderer = glass.GetComponent<MeshRenderer>();
                    glassRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    glassRenderer.receiveShadows = false; // a shadow on glass greys the whole case
                    foreach (float fy in new[] { -1f, 1f })
                        LowPolyKit.BoxPart(t, "DoorFrameH", steel, new Vector3(cx, doorY + fy * doorH / 2f, 0.265f), new Vector3(doorW + 0.05f, 0.055f, 0.035f));
                    foreach (float fx in new[] { -1f, 1f })
                        LowPolyKit.BoxPart(t, "DoorFrameV", steel, new Vector3(cx + fx * doorW / 2f, doorY, 0.265f), new Vector3(0.055f, doorH, 0.035f));
                    LowPolyKit.BoxPart(t, "DoorHandle", steel,
                        new Vector3(sx * 0.10f, 0.95f, 0.29f), new Vector3(0.04f, 0.42f, 0.035f));
                }
                LowPolyKit.BoxPart(t, "DoorMullion", maroon, new Vector3(0f, doorY, 0.265f), new Vector3(0.07f, doorH + 0.05f, 0.04f));
                // Interior light strip, genuinely bright (emissive >1) so
                // the case reads lit from across the store.
                LowPolyKit.BoxPart(t, "LightStrip",
                    LowPolyPalette.EmissiveMat(new Color(0.92f, 0.97f, 1f), new Color(1.35f, 1.45f, 1.5f)),
                    new Vector3(0f, Height - 0.24f, 0.20f), new Vector3(Width - 0.2f, 0.05f, 0.05f));
                // cold sign band across the header, Baron Deco colours: cream
                // (fridge) / deep green #1E4D3B (freezer), six-spoke snowflake
                // so the fixture reads cold at a glance
                var deepGreen = LowPolyPalette.Mat(new Color(0.118f, 0.302f, 0.231f));
                LowPolyKit.BoxPart(t, "ColdSignBand", freezer ? deepGreen : cream,
                    new Vector3(0f, Height - 0.09f, 0.272f), new Vector3(Width - 0.24f, 0.15f, 0.025f));
                var flake = freezer ? cream : deepGreen;
                for (int i = 0; i < 3; i++)
                    LowPolyKit.BoxPart(t, "Snowflake", flake, new Vector3(0f, Height - 0.09f, 0.29f),
                        new Vector3(0.028f, 0.13f, 0.012f), new Vector3(0f, 0f, i * 60f));
                foreach (float sx in new[] { -0.55f, 0.55f })
                    LowPolyKit.BoxPart(t, "ColdSignBar", freezer ? cream : deepGreen,
                        new Vector3(sx, Height - 0.09f, 0.288f), new Vector3(0.42f, 0.035f, 0.012f));
            }
            // RB-2.8.2 Phase 3 department fixtures: each reads as its
            // department at a glance, original Baron Deco geometry.
            if (kind == FixtureKind.BakeryCounter)
            {
                // Glass-domed warm counter: amber glow, valance, EMPTY trays
                // (RB-B03.5: no baked fake goods — real stock only).
                LowPolyKit.BoxPart(t, "BakeryGlow",
                    LowPolyPalette.EmissiveMat(new Color(0.98f, 0.82f, 0.52f), new Color(0.85f, 0.55f, 0.22f)),
                    new Vector3(0f, Height - 0.09f, 0.272f), new Vector3(Width - 0.24f, 0.15f, 0.025f));
                for (int i = 0; i < 8; i++)
                    LowPolyKit.BoxPart(t, "BakeryValance", i % 2 == 0 ? maroon : cream,
                        new Vector3(-0.80f + i * 0.23f, Height - 0.30f, 0.28f), new Vector3(0.23f, 0.16f, 0.03f));
                var dome = LowPolyKit.BoxPart(t, "BakeryDome", LowPolyPalette.GlassMat,
                    new Vector3(0f, 0.98f, 0.10f), new Vector3(Width - 0.30f, 0.78f, 0.34f));
                dome.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (float sx in new[] { -0.55f, 0f, 0.55f })
                {
                    LowPolyKit.BoxPart(t, "BakeryTray", LowPolyPalette.Mat(new Color(0.71f, 0.53f, 0.31f)),
                        new Vector3(sx, 0.62f, 0.12f), new Vector3(0.44f, 0.05f, 0.30f));
                }
            }
            else if (kind == FixtureKind.DrinksVending)
            {
                // Lit vending machine: tall candy-red cabinet front, glowing
                // window with can rows, button column, dispensing slot.
                var red = LowPolyPalette.Mat(new Color(0.78f, 0.10f, 0.16f));
                LowPolyKit.BoxPart(t, "VendingCabinet", red, new Vector3(0f, Height / 2f, 0.20f),
                    new Vector3(Width - 0.16f, Height - 0.10f, 0.14f));
                LowPolyKit.BoxPart(t, "VendingWindow",
                    LowPolyPalette.EmissiveMat(new Color(0.85f, 0.93f, 0.98f), new Color(0.55f, 0.70f, 0.80f)),
                    new Vector3(-0.28f, 1.12f, 0.28f), new Vector3(1.02f, 1.02f, 0.03f));
                for (int i = 0; i < 4; i++)
                    LowPolyKit.EllipsoidPart(t, "VendingButton", gold,
                        new Vector3(0.62f, 1.42f - i * 0.22f, 0.29f), new Vector3(0.09f, 0.09f, 0.04f));
                LowPolyKit.BoxPart(t, "VendingSlot", LowPolyPalette.Mat(new Color(0.12f, 0.12f, 0.14f)),
                    new Vector3(-0.28f, 0.34f, 0.28f), new Vector3(1.02f, 0.30f, 0.04f));
                LowPolyKit.BoxPart(t, "VendingSign", cream, new Vector3(0f, Height - 0.09f, 0.29f),
                    new Vector3(Width - 0.30f, 0.15f, 0.025f));
                foreach (float sx in new[] { -0.45f, 0f, 0.45f })
                    LowPolyKit.CylPart(t, "VendingSignCan", red, new Vector3(sx, Height - 0.09f, 0.31f), 0.045f, 0.045f, 0.11f);
            }
            else if (kind == FixtureKind.DairyCase)
            {
                // Chilled dairy case: cream/blue interior, glass front, milk
                // bottles + butter/yogurt shapes, blue sign band with a drop.
                var blue = LowPolyPalette.Mat(new Color(0.25f, 0.48f, 0.72f));
                LowPolyKit.BoxPart(t, "DairyInterior",
                    LowPolyPalette.EmissiveMat(new Color(0.93f, 0.96f, 0.99f), new Color(0.55f, 0.65f, 0.72f)),
                    new Vector3(0f, Height / 2f - 0.02f, -0.19f), new Vector3(Width - 0.22f, Height - 0.32f, 0.02f));
                var glass = LowPolyKit.BoxPart(t, "DairyGlass", LowPolyPalette.GlassMat,
                    new Vector3(0f, Height / 2f - 0.06f, 0.255f), new Vector3(Width - 0.28f, Height - 0.38f, 0.02f));
                glass.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                LowPolyKit.BoxPart(t, "DairySignBand", blue, new Vector3(0f, Height - 0.09f, 0.272f),
                    new Vector3(Width - 0.24f, 0.15f, 0.025f));
                LowPolyKit.EllipsoidPart(t, "DairyDrop", cream, new Vector3(0f, Height - 0.09f, 0.29f),
                    new Vector3(0.09f, 0.13f, 0.03f));
            }
            else if (kind == FixtureKind.HouseholdShelf)
            {
                // Tall household shelf: teal header, bottle/box silhouettes on
                // the boards, gold house plaque.
                var teal = LowPolyPalette.Mat(new Color(0.08f, 0.48f, 0.44f));
                LowPolyKit.BoxPart(t, "HouseholdHeader", teal, new Vector3(0f, 0.07f, 0.272f),
                    new Vector3(Width - 0.24f, 0.15f, 0.025f));
                LowPolyKit.BoxPart(t, "HousePlaque", gold, new Vector3(0f, 0.07f, 0.29f),
                    new Vector3(0.20f, 0.11f, 0.02f));
                LowPolyKit.BoxPart(t, "HouseRoof", gold, new Vector3(0f, 0.145f, 0.29f),
                    new Vector3(0.24f, 0.05f, 0.02f), new Vector3(0f, 0f, 0f));
            }
            // RB-2.8.2 Phase 4 nothing-generic pass: the remaining fixture
            // kinds each read as their department, not the plain shelf.
            else if (kind == FixtureKind.ProduceTable)
            {
                // Market table: green valance, sloped crate tiers, brass scale.
                var green = LowPolyPalette.Mat(new Color(0.10f, 0.42f, 0.24f));
                LowPolyKit.BoxPart(t, "ProduceValance", green,
                    new Vector3(0f, 0.07f, 0.272f), new Vector3(Width - 0.24f, 0.15f, 0.025f));
                LowPolyKit.EllipsoidPart(t, "ProduceLeaf", LowPolyPalette.Mat(new Color(0.35f, 0.72f, 0.32f)),
                    new Vector3(0f, 0.07f, 0.29f), new Vector3(0.20f, 0.11f, 0.03f),
                    new Vector3(0f, 0f, -24f));
                foreach (float y in new[] { 0.52f, 0.92f, 1.32f })
                {
                    var tierBoard = LowPolyKit.BoxPart(t, "ProduceTier",
                        LowPolyPalette.Mat(LowPolyPalette.WoodLight),
                        new Vector3(0f, y, 0.10f), new Vector3(Width - 0.24f, 0.05f, 0.44f));
                    tierBoard.transform.localRotation = Quaternion.Euler(-13f, 0f, 0f);
                    LowPolyKit.BoxPart(t, "ProduceLip", LowPolyPalette.Mat(LowPolyPalette.Wood),
                        new Vector3(0f, y - 0.10f, 0.30f), new Vector3(Width - 0.24f, 0.13f, 0.04f));
                }
                LowPolyKit.CylPart(t, "ScalePost", gold, new Vector3(0.68f, 1.30f, 0.16f), 0.02f, 0.02f, 0.30f, 8);
                LowPolyKit.CylPart(t, "ScalePan", gold, new Vector3(0.68f, 1.47f, 0.16f), 0.13f, 0.07f, 0.05f, 12);
                LowPolyKit.EllipsoidPart(t, "ScaleDial", cream, new Vector3(0.68f, 1.33f, 0.22f),
                    new Vector3(0.11f, 0.11f, 0.03f));
            }
            else if (kind == FixtureKind.BakeryCase)
            {
                // Warm case (distinct from the Bakery Counter's dome):
                // striped valance, amber header, glass front, loaf trays.
                LowPolyKit.BoxPart(t, "BakeryCaseGlow",
                    LowPolyPalette.EmissiveMat(new Color(0.98f, 0.84f, 0.55f), new Color(0.80f, 0.50f, 0.20f)),
                    new Vector3(0f, 0.07f, 0.272f), new Vector3(Width - 0.24f, 0.15f, 0.025f));
                for (int i = 0; i < 8; i++)
                    LowPolyKit.BoxPart(t, "BakeryCaseValance", i % 2 == 0 ? cream : maroon,
                        new Vector3(-0.80f + i * 0.23f, Height - 0.29f, 0.28f), new Vector3(0.23f, 0.14f, 0.03f));
                var glass = LowPolyKit.BoxPart(t, "BakeryCaseGlass", LowPolyPalette.GlassMat,
                    new Vector3(0f, 0.92f, 0.255f), new Vector3(Width - 0.28f, 0.95f, 0.02f));
                glass.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (float sx in new[] { -0.52f, 0f, 0.52f })
                {
                    LowPolyKit.BoxPart(t, "BakeryCaseTray", LowPolyPalette.Mat(LowPolyPalette.WoodLight),
                        new Vector3(sx, 1.02f, 0.12f), new Vector3(0.42f, 0.04f, 0.28f));
                }
            }
            else if (kind == FixtureKind.ElectronicsRack)
            {
                // Gadget rack: charcoal header, cyan glow strip, glass,
                // headphone + console silhouettes.
                var charcoal = LowPolyPalette.Mat(new Color(0.13f, 0.15f, 0.19f));
                LowPolyKit.BoxPart(t, "ElectronicsHeader", charcoal,
                    new Vector3(0f, 0.07f, 0.272f), new Vector3(Width - 0.24f, 0.15f, 0.025f));
                LowPolyKit.BoxPart(t, "ElectronicsGlow",
                    LowPolyPalette.EmissiveMat(new Color(0.55f, 0.90f, 0.98f), new Color(0.30f, 0.85f, 1.0f)),
                    new Vector3(0f, 0.16f, 0.27f), new Vector3(Width - 0.30f, 0.035f, 0.02f));
                var glass = LowPolyKit.BoxPart(t, "ElectronicsGlass", LowPolyPalette.GlassMat,
                    new Vector3(0f, 0.92f, 0.255f), new Vector3(Width - 0.28f, 1.05f, 0.02f));
                glass.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else if (kind == FixtureKind.AutoRack)
            {
                // Auto rack: steel header, tyre stack, oil cans, wrench plaque.
                var steel = LowPolyPalette.Mat(LowPolyPalette.Steel);
                LowPolyKit.BoxPart(t, "AutoHeader", steel,
                    new Vector3(0f, 0.07f, 0.272f), new Vector3(Width - 0.24f, 0.15f, 0.025f));
            }
            else if (kind == FixtureKind.GardenBench)
            {
                // Garden bench: green header, planter boxes, seedlings, watering can.
                var green = LowPolyPalette.Mat(new Color(0.08f, 0.48f, 0.28f));
                LowPolyKit.BoxPart(t, "GardenHeader", green,
                    new Vector3(0f, 0.07f, 0.272f), new Vector3(Width - 0.24f, 0.15f, 0.025f));
                LowPolyKit.EllipsoidPart(t, "GardenSprout", LowPolyPalette.Mat(new Color(0.40f, 0.78f, 0.36f)),
                    new Vector3(0f, 0.07f, 0.29f), new Vector3(0.10f, 0.16f, 0.03f));
                foreach (float y in new[] { 0.62f, 1.18f })
                {
                    LowPolyKit.BoxPart(t, "PlanterBox", LowPolyPalette.Mat(new Color(0.62f, 0.32f, 0.18f)),
                        new Vector3(-0.25f, y, 0.14f), new Vector3(1.05f, 0.20f, 0.30f));
                }
            }
            else if (kind == FixtureKind.OpenShelf && premium)
            {
                // Premium only: cream plaque with gold pinstripes on the
                // plinth (never a top/header — open-top rule).
                LowPolyKit.BoxPart(t, "ShelfPlaque", cream,
                    new Vector3(0f, 0.07f, 0.272f), new Vector3(0.92f, 0.13f, 0.025f));
                foreach (float sx in new[] { -0.62f, 0.62f })
                    LowPolyKit.BoxPart(t, "ShelfPlaqueStripe", gold,
                        new Vector3(sx, 0.07f, 0.272f), new Vector3(0.34f, 0.035f, 0.025f));
            }
            return root;
        }

        /// <summary>One product block for a shelf unit slot. The label colour comes from
        /// the product def's own colourHex — the primary renderer's material IS that
        /// colour's shared-library material, distinct per product colour.</summary>

        // RB-B03.5 item 1: remaining 68 ranked goods. Each shape family is a
        // distinct silhouette (not a recolour); label colour is the product's.
        static void BuildB035(Transform t, string shape, Material label, Material shade,
            Material cream, Material gold, Material charcoal)
        {
            var wood = LowPolyPalette.Mat(LowPolyPalette.WoodLight);
            switch (shape)
            {
                case "blocks":
                    LowPolyKit.BoxPart(t,"B1",label,new Vector3(-0.08f,0.07f,0f),new Vector3(0.14f,0.14f,0.14f));
                    LowPolyKit.BoxPart(t,"B2",gold,new Vector3(0.08f,0.07f,0f),new Vector3(0.14f,0.14f,0.14f));
                    LowPolyKit.Part(t,"B3",LowPolyKit.Prism(0.14f,0.12f,0.14f),cream,new Vector3(0f,0.14f,0f)); break;
                case "train":
                    LowPolyKit.BoxPart(t,"Engine",label,new Vector3(-0.05f,0.11f,0f),new Vector3(0.26f,0.14f,0.14f));
                    LowPolyKit.BoxPart(t,"Cab",shade,new Vector3(-0.14f,0.22f,0f),new Vector3(0.10f,0.12f,0.14f));
                    LowPolyKit.CylPart(t,"Stack",charcoal,new Vector3(0.05f,0.23f,0f),0.035f,0.045f,0.10f,8);
                    foreach(float sx in new[]{-0.13f,0.05f}) LowPolyKit.CylPart(t,"Wheel",charcoal,new Vector3(sx,0.045f,0.075f),0.045f,0.045f,0.03f,10,new Vector3(90f,0f,0f)); break;
                case "bear":
                    LowPolyKit.EllipsoidPart(t,"Body",label,new Vector3(0f,0.11f,0f),new Vector3(0.20f,0.22f,0.16f));
                    LowPolyKit.EllipsoidPart(t,"Head",label,new Vector3(0f,0.27f,0f),new Vector3(0.16f,0.15f,0.14f));
                    foreach(float sx in new[]{-0.07f,0.07f}) LowPolyKit.EllipsoidPart(t,"Ear",shade,new Vector3(sx,0.35f,0f),new Vector3(0.07f,0.07f,0.05f));
                    LowPolyKit.EllipsoidPart(t,"Belly",cream,new Vector3(0f,0.10f,0.07f),new Vector3(0.12f,0.14f,0.05f)); break;
                case "drum":
                    LowPolyKit.CylPart(t,"Drum",label,new Vector3(0f,0.11f,0f),0.14f,0.14f,0.22f,12);
                    LowPolyKit.CylPart(t,"Skin",cream,new Vector3(0f,0.225f,0f),0.14f,0.14f,0.02f,12);
                    foreach(float sx in new[]{-0.06f,0.06f}){var st=LowPolyKit.CylPart(t,"Stick",wood,new Vector3(sx,0.28f,0f),0.014f,0.014f,0.20f,6);st.transform.localRotation=Quaternion.Euler(0f,0f,sx>0?-30f:30f);} break;
                case "yoyo":
                    foreach(float sz in new[]{-0.035f,0.035f}) LowPolyKit.CylPart(t,"Disc",label,new Vector3(0f,0.13f,sz),0.11f,0.11f,0.035f,14,new Vector3(90f,0f,0f));
                    LowPolyKit.CylPart(t,"Axle",gold,new Vector3(0f,0.13f,0f),0.03f,0.03f,0.09f,8,new Vector3(90f,0f,0f));
                    LowPolyKit.BoxPart(t,"String",cream,new Vector3(0.10f,0.26f,0f),new Vector3(0.015f,0.18f,0.015f)); break;
                case "castle":
                    LowPolyKit.BoxPart(t,"Keep",cream,new Vector3(0f,0.13f,0f),new Vector3(0.24f,0.26f,0.18f));
                    foreach(float sx in new[]{-0.13f,0.13f}){LowPolyKit.CylPart(t,"Tower",label,new Vector3(sx,0.17f,0.05f),0.055f,0.06f,0.34f,8);LowPolyKit.CylPart(t,"Roof",shade,new Vector3(sx,0.38f,0.05f),0.01f,0.07f,0.10f,8);}
                    LowPolyKit.BoxPart(t,"Gate",charcoal,new Vector3(0f,0.07f,0.095f),new Vector3(0.08f,0.14f,0.015f)); break;
                case "house":
                    LowPolyKit.BoxPart(t,"House",cream,new Vector3(0f,0.12f,0f),new Vector3(0.26f,0.24f,0.18f));
                    LowPolyKit.Part(t,"Roof",LowPolyKit.Prism(0.30f,0.13f,0.22f),label,new Vector3(0f,0.24f,0f));
                    LowPolyKit.BoxPart(t,"Door",shade,new Vector3(0f,0.08f,0.095f),new Vector3(0.07f,0.16f,0.015f));
                    foreach(float sx in new[]{-0.08f,0.08f}) LowPolyKit.BoxPart(t,"Window",gold,new Vector3(sx,0.16f,0.095f),new Vector3(0.06f,0.06f,0.015f)); break;
                case "sword":
                    var bl=LowPolyKit.BoxPart(t,"Blade",label,new Vector3(0.03f,0.22f,0f),new Vector3(0.07f,0.34f,0.035f)); bl.transform.localRotation=Quaternion.Euler(0f,0f,-18f);
                    LowPolyKit.BoxPart(t,"Guard",gold,new Vector3(-0.03f,0.08f,0f),new Vector3(0.16f,0.035f,0.06f));
                    LowPolyKit.CylPart(t,"Grip",charcoal,new Vector3(-0.05f,0.03f,0f),0.025f,0.025f,0.09f,8); break;
                case "robot":
                    LowPolyKit.BoxPart(t,"Body",label,new Vector3(0f,0.13f,0f),new Vector3(0.20f,0.22f,0.14f));
                    LowPolyKit.BoxPart(t,"Head",shade,new Vector3(0f,0.30f,0f),new Vector3(0.16f,0.12f,0.13f));
                    foreach(float sx in new[]{-0.04f,0.04f}) LowPolyKit.EllipsoidPart(t,"Eye",gold,new Vector3(sx,0.31f,0.07f),new Vector3(0.035f,0.035f,0.02f));
                    LowPolyKit.CylPart(t,"Antenna",charcoal,new Vector3(0f,0.39f,0f),0.012f,0.012f,0.07f,6); break;
                case "tent":
                    LowPolyKit.Part(t,"Tent",LowPolyKit.Prism(0.32f,0.28f,0.28f),label,new Vector3(0f,0f,0f));
                    LowPolyKit.Part(t,"Door",LowPolyKit.Prism(0.14f,0.18f,0.02f),charcoal,new Vector3(0f,0f,0.145f)); break;
                case "crown":
                    LowPolyKit.CylPart(t,"Band",gold,new Vector3(0f,0.08f,0f),0.13f,0.14f,0.10f,12);
                    for(int i=0;i<5;i++){float a=i/5f*Mathf.PI*2f;LowPolyKit.CylPart(t,"Point",gold,new Vector3(Mathf.Sin(a)*0.12f,0.17f,Mathf.Cos(a)*0.12f),0.01f,0.04f,0.10f,6);}
                    LowPolyKit.EllipsoidPart(t,"Gem",label,new Vector3(0f,0.08f,0.135f),new Vector3(0.06f,0.06f,0.03f)); break;
                case "tube": case "tube2": case "tube3":
                    LowPolyKit.CylPart(t,"Tube",label,new Vector3(0f,0.14f,0f),0.055f,0.085f,0.26f,10);
                    LowPolyKit.CylPart(t,"Cap",cream,new Vector3(0f,0.29f,0f),0.05f,0.05f,0.045f,10);
                    LowPolyKit.BoxPart(t,"Stripe",shape=="tube"?cream:gold,new Vector3(0f,0.15f,0.072f),new Vector3(0.09f,0.07f,0.015f)); break;
                case "brush": case "brush2":
                    var hd=LowPolyKit.BoxPart(t,"Handle",label,new Vector3(-0.02f,0.15f,0f),new Vector3(0.045f,0.30f,0.03f)); hd.transform.localRotation=Quaternion.Euler(0f,0f,14f);
                    LowPolyKit.BoxPart(t,"Head",cream,new Vector3(0.055f,0.30f,0f),new Vector3(0.07f,0.09f,0.045f));
                    LowPolyKit.BoxPart(t,"Bristles",shape=="brush"?gold:shade,new Vector3(0.055f,0.30f,0.035f),new Vector3(0.06f,0.08f,0.025f)); break;
                case "rings":
                    for(int i=0;i<3;i++) LowPolyKit.TorusPart(t,"Tie",i==1?gold:label,new Vector3(-0.07f+i*0.07f,0.10f+i*0.02f,0f),0.055f,0.02f,default,default,12,6);
                    LowPolyKit.BoxPart(t,"Card",cream,new Vector3(0f,0.02f,-0.03f),new Vector3(0.26f,0.04f,0.10f)); break;
                case "mask":
                    LowPolyKit.EllipsoidPart(t,"Mask",cream,new Vector3(0f,0.15f,0f),new Vector3(0.20f,0.26f,0.07f));
                    foreach(float sx in new[]{-0.05f,0.05f}) LowPolyKit.EllipsoidPart(t,"EyeHole",charcoal,new Vector3(sx,0.19f,0.035f),new Vector3(0.045f,0.03f,0.02f));
                    LowPolyKit.BoxPart(t,"Band",label,new Vector3(0f,0.15f,0.04f),new Vector3(0.20f,0.04f,0.015f)); break;
                case "boxflat": case "boxflat2":
                    LowPolyKit.InsetBoxPart(t,"Box",label,new Vector3(0f,0.09f,0f),new Vector3(0.30f,0.18f,0.22f),0.1f);
                    LowPolyKit.BoxPart(t,"LidArt",cream,new Vector3(0f,0.185f,0f),new Vector3(0.24f,0.015f,0.16f));
                    LowPolyKit.EllipsoidPart(t,"Motif",shape=="boxflat"?gold:shade,new Vector3(0f,0.20f,0f),new Vector3(0.12f,0.03f,0.10f)); break;
                case "blaster":
                    LowPolyKit.BoxPart(t,"Body",label,new Vector3(0f,0.14f,0f),new Vector3(0.30f,0.11f,0.09f));
                    LowPolyKit.CylPart(t,"Tank",gold,new Vector3(-0.02f,0.24f,0f),0.05f,0.05f,0.20f,10,new Vector3(0f,0f,90f));
                    LowPolyKit.CylPart(t,"Nozzle",charcoal,new Vector3(0.19f,0.14f,0f),0.03f,0.045f,0.09f,8,new Vector3(0f,0f,90f));
                    LowPolyKit.BoxPart(t,"Grip",shade,new Vector3(-0.08f,0.05f,0f),new Vector3(0.06f,0.11f,0.07f)); break;
                case "kite":
                    var kt=LowPolyKit.BoxPart(t,"Kite",label,new Vector3(0f,0.20f,0f),new Vector3(0.22f,0.22f,0.02f)); kt.transform.localRotation=Quaternion.Euler(0f,0f,45f);
                    LowPolyKit.BoxPart(t,"CrossV",cream,new Vector3(0f,0.20f,0.015f),new Vector3(0.025f,0.30f,0.012f));
                    LowPolyKit.BoxPart(t,"Tail",gold,new Vector3(0.05f,0.03f,0f),new Vector3(0.02f,0.12f,0.012f)); break;
                case "car":
                    LowPolyKit.BoxPart(t,"CarBody",label,new Vector3(0f,0.08f,0f),new Vector3(0.32f,0.09f,0.16f));
                    LowPolyKit.BoxPart(t,"Cabin",charcoal,new Vector3(-0.02f,0.155f,0f),new Vector3(0.16f,0.07f,0.14f));
                    foreach(float sx in new[]{-0.11f,0.11f}) LowPolyKit.CylPart(t,"Wheel",charcoal,new Vector3(sx,0.045f,0.085f),0.045f,0.045f,0.03f,10,new Vector3(90f,0f,0f));
                    LowPolyKit.BoxPart(t,"Spoiler",gold,new Vector3(-0.17f,0.15f,0f),new Vector3(0.04f,0.03f,0.18f)); break;
                case "marbles":
                    LowPolyKit.CylPart(t,"Jar",cream,new Vector3(0f,0.11f,0f),0.11f,0.11f,0.22f,12);
                    foreach(var o in new[]{new Vector3(-0.05f,0.06f,0.09f),new Vector3(0.04f,0.10f,0.09f),new Vector3(-0.01f,0.16f,0.09f)})
                        LowPolyKit.EllipsoidPart(t,"Marble",label,o,new Vector3(0.07f,0.07f,0.04f));
                    LowPolyKit.CylPart(t,"Lid",gold,new Vector3(0f,0.235f,0f),0.115f,0.115f,0.03f,12); break;
                case "pump": case "pump2":
                    LowPolyKit.CylPart(t,"Bottle",label,new Vector3(0f,0.12f,0f),0.085f,0.09f,0.24f,10);
                    LowPolyKit.CylPart(t,"PumpStem",charcoal,new Vector3(0f,0.27f,0f),0.025f,0.025f,0.07f,8);
                    LowPolyKit.BoxPart(t,"PumpHead",charcoal,new Vector3(0.045f,0.31f,0f),new Vector3(0.12f,0.035f,0.045f));
                    LowPolyKit.BoxPart(t,"LabelBand",cream,new Vector3(0f,0.12f,0.088f),new Vector3(0.11f,0.10f,0.015f)); break;
                case "bottle": case "bottle2": case "bottle3":
                    LowPolyKit.CylPart(t,"Bottle",label,new Vector3(0f,0.13f,0f),0.08f,0.09f,0.26f,10);
                    LowPolyKit.CylPart(t,"Cap",shape=="bottle"?gold:cream,new Vector3(0f,0.285f,0f),0.055f,0.065f,0.05f,10);
                    LowPolyKit.BoxPart(t,"LabelBand",cream,new Vector3(0f,0.13f,0.088f),new Vector3(0.11f,0.12f,0.015f)); break;
                case "jarwide": case "jar": case "jar2":
                    LowPolyKit.CylPart(t,"Jar",shape=="jar"?label:cream,new Vector3(0f,0.09f,0f),0.11f,0.105f,0.18f,12);
                    LowPolyKit.CylPart(t,"Lid",label,new Vector3(0f,0.195f,0f),0.115f,0.115f,0.035f,12);
                    LowPolyKit.BoxPart(t,"LabelBand",shape=="jar"?cream:label,new Vector3(0f,0.09f,0.108f),new Vector3(0.13f,0.08f,0.015f)); break;
                case "stick":
                    LowPolyKit.CylPart(t,"Stick",label,new Vector3(0f,0.13f,0f),0.065f,0.065f,0.26f,10);
                    LowPolyKit.CylPart(t,"Cap",cream,new Vector3(0f,0.285f,0f),0.068f,0.068f,0.06f,10); break;
                case "pads":
                    LowPolyKit.CylPart(t,"Stack",cream,new Vector3(0f,0.11f,0f),0.11f,0.11f,0.22f,14);
                    LowPolyKit.TorusPart(t,"Band",label,new Vector3(0f,0.11f,0f),0.112f,0.018f,default,new Vector3(90f,0f,0f),16,6); break;
                case "case":
                    LowPolyKit.InsetBoxPart(t,"Case",label,new Vector3(0f,0.07f,0f),new Vector3(0.28f,0.14f,0.18f),0.12f);
                    LowPolyKit.BoxPart(t,"Clasp",gold,new Vector3(0f,0.07f,0.095f),new Vector3(0.08f,0.05f,0.015f)); break;
                case "spray":
                    LowPolyKit.CylPart(t,"Bottle",label,new Vector3(0f,0.11f,0f),0.07f,0.08f,0.22f,10);
                    LowPolyKit.CylPart(t,"Neck",gold,new Vector3(0f,0.25f,0f),0.03f,0.05f,0.06f,8);
                    LowPolyKit.CylPart(t,"Atomiser",gold,new Vector3(0f,0.30f,0f),0.04f,0.04f,0.045f,8); break;
                case "towel":
                    LowPolyKit.BoxPart(t,"Fold1",label,new Vector3(0f,0.06f,0f),new Vector3(0.28f,0.12f,0.20f));
                    LowPolyKit.BoxPart(t,"Fold2",cream,new Vector3(0f,0.16f,0f),new Vector3(0.24f,0.09f,0.17f));
                    LowPolyKit.BoxPart(t,"Stripe",gold,new Vector3(0f,0.16f,0.09f),new Vector3(0.24f,0.03f,0.015f)); break;
                case "tub":
                    LowPolyKit.CylPart(t,"Tub",label,new Vector3(0f,0.10f,0f),0.11f,0.09f,0.20f,12);
                    LowPolyKit.CylPart(t,"Lid",cream,new Vector3(0f,0.21f,0f),0.115f,0.115f,0.03f,12);
                    LowPolyKit.EllipsoidPart(t,"Fish",gold,new Vector3(0f,0.10f,0.10f),new Vector3(0.12f,0.06f,0.03f)); break;
                case "bone":
                    LowPolyKit.CylPart(t,"Bone",cream,new Vector3(0f,0.09f,0f),0.04f,0.04f,0.26f,8,new Vector3(0f,0f,90f));
                    foreach(float sx in new[]{-0.14f,0.14f}) foreach(float sy in new[]{0.05f,0.13f})
                        LowPolyKit.EllipsoidPart(t,"Knob",cream,new Vector3(sx,sy,0f),new Vector3(0.09f,0.09f,0.09f));
                    LowPolyKit.TorusPart(t,"Band",label,new Vector3(0f,0.09f,0f),0.05f,0.018f,default,new Vector3(0f,90f,0f),12,6); break;
                case "leash":
                    LowPolyKit.TorusPart(t,"Loop",label,new Vector3(0f,0.16f,0f),0.11f,0.025f,default,default,14,6);
                    LowPolyKit.BoxPart(t,"Clip",gold,new Vector3(0f,0.04f,0f),new Vector3(0.06f,0.08f,0.04f)); break;
                case "bed":
                    LowPolyKit.CylPart(t,"Bed",label,new Vector3(0f,0.06f,0f),0.17f,0.15f,0.12f,14);
                    LowPolyKit.CylPart(t,"Cushion",cream,new Vector3(0f,0.115f,0f),0.13f,0.13f,0.05f,14); break;
                case "duck": case "duck2":
                    LowPolyKit.EllipsoidPart(t,"Body",label,new Vector3(0f,0.09f,0f),new Vector3(0.20f,0.16f,0.16f));
                    LowPolyKit.EllipsoidPart(t,"Head",label,new Vector3(0.07f,0.20f,0f),new Vector3(0.12f,0.12f,0.12f));
                    LowPolyKit.EllipsoidPart(t,"Beak",gold,new Vector3(0.15f,0.19f,0f),new Vector3(0.08f,0.04f,0.07f)); break;
                case "wheel":
                    LowPolyKit.TorusPart(t,"Wheel",label,new Vector3(0f,0.17f,0f),0.13f,0.03f,default,default,16,6);
                    LowPolyKit.BoxPart(t,"Stand",charcoal,new Vector3(0f,0.03f,0f),new Vector3(0.22f,0.06f,0.14f));
                    LowPolyKit.CylPart(t,"Hub",gold,new Vector3(0f,0.17f,0f),0.035f,0.035f,0.08f,8,new Vector3(90f,0f,0f)); break;
                case "post":
                    LowPolyKit.BoxPart(t,"Base",wood,new Vector3(0f,0.03f,0f),new Vector3(0.26f,0.06f,0.22f));
                    LowPolyKit.CylPart(t,"Post",label,new Vector3(0f,0.20f,0f),0.06f,0.06f,0.30f,10);
                    LowPolyKit.BoxPart(t,"Perch",cream,new Vector3(0f,0.36f,0f),new Vector3(0.20f,0.05f,0.18f)); break;
                case "bowl":
                    LowPolyKit.CylPart(t,"Bowl",label,new Vector3(0f,0.07f,0f),0.15f,0.09f,0.14f,14);
                    LowPolyKit.CylPart(t,"Food",wood,new Vector3(0f,0.145f,0f),0.13f,0.13f,0.03f,14); break;
                case "crate":
                    LowPolyKit.InsetBoxPart(t,"Crate",label,new Vector3(0f,0.13f,0f),new Vector3(0.30f,0.26f,0.22f),0.08f);
                    foreach(float sx in new[]{-0.08f,0f,0.08f}) LowPolyKit.BoxPart(t,"Bar",charcoal,new Vector3(sx,0.13f,0.115f),new Vector3(0.025f,0.20f,0.015f));
                    LowPolyKit.TorusPart(t,"Handle",charcoal,new Vector3(0f,0.30f,0f),0.07f,0.018f,default,default,12,6); break;
                case "ball":
                    LowPolyKit.EllipsoidPart(t,"Ball",label,new Vector3(0f,0.12f,0f),new Vector3(0.24f,0.24f,0.24f));
                    LowPolyKit.TorusPart(t,"Stripe",cream,new Vector3(0f,0.12f,0f),0.12f,0.02f,default,new Vector3(90f,0f,0f),16,6); break;
                case "sippy":
                    LowPolyKit.CylPart(t,"Cup",label,new Vector3(0f,0.11f,0f),0.085f,0.07f,0.22f,12);
                    LowPolyKit.CylPart(t,"Lid",cream,new Vector3(0f,0.235f,0f),0.09f,0.09f,0.035f,12);
                    LowPolyKit.CylPart(t,"Spout",gold,new Vector3(0.03f,0.28f,0f),0.02f,0.035f,0.07f,8);
                    foreach(float sx in new[]{-0.11f,0.11f}) LowPolyKit.TorusPart(t,"Handle",shade,new Vector3(sx,0.14f,0f),0.045f,0.016f,default,default,10,5); break;
                case "lamp":
                    LowPolyKit.CylPart(t,"Base",charcoal,new Vector3(0f,0.03f,0f),0.10f,0.12f,0.06f,12);
                    LowPolyKit.EllipsoidPart(t,"Globe",LowPolyPalette.EmissiveMat(new Color(1f,0.9f,0.6f),new Color(0.9f,0.7f,0.3f)),new Vector3(0f,0.19f,0f),new Vector3(0.20f,0.24f,0.20f));
                    LowPolyKit.EllipsoidPart(t,"Star",label,new Vector3(0f,0.19f,0.10f),new Vector3(0.09f,0.09f,0.03f)); break;
                case "socks":
                    foreach(float sx in new[]{-0.06f,0.06f}){
                        LowPolyKit.BoxPart(t,"SockLeg",label,new Vector3(sx,0.16f,0f),new Vector3(0.09f,0.22f,0.05f));
                        LowPolyKit.BoxPart(t,"SockFoot",label,new Vector3(sx+0.035f,0.045f,0f),new Vector3(0.16f,0.07f,0.05f));
                        LowPolyKit.BoxPart(t,"Cuff",cream,new Vector3(sx,0.26f,0f),new Vector3(0.095f,0.045f,0.055f));} break;
                case "cap":
                    LowPolyKit.EllipsoidPart(t,"Cap",label,new Vector3(0f,0.11f,0f),new Vector3(0.24f,0.16f,0.22f));
                    LowPolyKit.BoxPart(t,"Peak",shade,new Vector3(0f,0.07f,0.15f),new Vector3(0.20f,0.03f,0.12f));
                    LowPolyKit.EllipsoidPart(t,"Button",gold,new Vector3(0f,0.20f,0f),new Vector3(0.05f,0.04f,0.05f)); break;
                case "bagbig": case "bagbig2": case "bagbig3": case "bag": case "bag2":
                    float bh=shape.StartsWith("bagbig")?0.34f:0.26f;
                    LowPolyKit.InsetBoxPart(t,"Bag",label,new Vector3(0f,bh/2f,0f),new Vector3(0.26f,bh,0.16f),0.14f);
                    LowPolyKit.BoxPart(t,"FoldTop",shade,new Vector3(0f,bh+0.02f,0f),new Vector3(0.24f,0.05f,0.14f));
                    LowPolyKit.EllipsoidPart(t,"Motif",cream,new Vector3(0f,bh*0.55f,0.085f),new Vector3(0.13f,0.13f,0.03f)); break;
                case "plant":
                    LowPolyKit.CylPart(t,"Pot",wood,new Vector3(0f,0.06f,0f),0.10f,0.08f,0.12f,10);
                    for(int i=0;i<5;i++){float a=(i-2)*0.45f;var lf=LowPolyKit.EllipsoidPart(t,"Leaf",label,new Vector3(Mathf.Sin(a)*0.09f,0.22f,0f),new Vector3(0.07f,0.22f,0.04f));lf.transform.localRotation=Quaternion.Euler(0f,0f,-a*40f);} break;
                case "pack": case "packflat":
                    LowPolyKit.InsetBoxPart(t,"Pack",label,new Vector3(0f,0.11f,0f),new Vector3(0.28f,0.22f,shape=="pack"?0.18f:0.08f),0.12f);
                    LowPolyKit.BoxPart(t,"Band",cream,new Vector3(0f,0.11f,shape=="pack"?0.095f:0.045f),new Vector3(0.20f,0.09f,0.015f)); break;
                case "wipes":
                    LowPolyKit.InsetBoxPart(t,"Wipes",label,new Vector3(0f,0.09f,0f),new Vector3(0.28f,0.18f,0.18f),0.15f);
                    LowPolyKit.BoxPart(t,"Flap",cream,new Vector3(0f,0.19f,0f),new Vector3(0.16f,0.03f,0.12f));
                    LowPolyKit.EllipsoidPart(t,"Wipe",cream,new Vector3(0f,0.24f,0f),new Vector3(0.10f,0.09f,0.04f)); break;
                case "book": case "book2":
                    var bk=LowPolyKit.BoxPart(t,"Book",label,new Vector3(0f,0.15f,0f),new Vector3(0.22f,0.30f,0.05f)); bk.transform.localRotation=Quaternion.Euler(-10f,0f,0f);
                    LowPolyKit.BoxPart(t,"Pages",cream,new Vector3(0.015f,0.15f,0.02f),new Vector3(0.20f,0.28f,0.02f),new Vector3(-10f,0f,0f));
                    LowPolyKit.EllipsoidPart(t,"CoverArt",shape=="book"?gold:shade,new Vector3(0f,0.18f,0.045f),new Vector3(0.12f,0.12f,0.02f)); break;
                case "crayons":
                    LowPolyKit.BoxPart(t,"Box",cream,new Vector3(0f,0.07f,0f),new Vector3(0.26f,0.14f,0.10f));
                    var cols=new[]{label,gold,shade,charcoal};
                    for(int i=0;i<4;i++){LowPolyKit.CylPart(t,"Crayon",cols[i],new Vector3(-0.09f+i*0.06f,0.20f,0f),0.02f,0.02f,0.14f,8);
                        LowPolyKit.CylPart(t,"Tip",cols[i],new Vector3(-0.09f+i*0.06f,0.29f,0f),0.001f,0.02f,0.04f,8);} break;
                case "backpack":
                    LowPolyKit.InsetBoxPart(t,"Pack",label,new Vector3(0f,0.16f,0f),new Vector3(0.26f,0.32f,0.16f),0.2f);
                    LowPolyKit.BoxPart(t,"Pocket",shade,new Vector3(0f,0.12f,0.09f),new Vector3(0.16f,0.16f,0.04f));
                    LowPolyKit.TorusPart(t,"Loop",charcoal,new Vector3(0f,0.35f,0f),0.05f,0.016f,default,default,10,5); break;
                case "lunchbox":
                    LowPolyKit.InsetBoxPart(t,"Box",label,new Vector3(0f,0.10f,0f),new Vector3(0.28f,0.20f,0.18f),0.12f);
                    LowPolyKit.TorusPart(t,"Handle",charcoal,new Vector3(0f,0.23f,0f),0.08f,0.018f,default,default,12,5);
                    LowPolyKit.BoxPart(t,"Latch",gold,new Vector3(0f,0.14f,0.095f),new Vector3(0.07f,0.06f,0.015f)); break;
                case "flask":
                    LowPolyKit.CylPart(t,"Flask",label,new Vector3(0f,0.15f,0f),0.075f,0.085f,0.30f,12);
                    LowPolyKit.CylPart(t,"Cap",charcoal,new Vector3(0f,0.325f,0f),0.05f,0.05f,0.05f,10);
                    LowPolyKit.TorusPart(t,"Band",cream,new Vector3(0f,0.15f,0f),0.083f,0.016f,default,new Vector3(90f,0f,0f),14,6); break;
                case "tubs":
                    foreach(float sx in new[]{-0.09f,0.09f}){
                        LowPolyKit.CylPart(t,"Tub",sx<0?label:gold,new Vector3(sx,0.08f,0f),0.085f,0.075f,0.16f,12);
                        LowPolyKit.CylPart(t,"Lid",cream,new Vector3(sx,0.17f,0f),0.09f,0.09f,0.03f,12);} break;
                default:
                    LowPolyKit.InsetBoxPart(t,"Box",label,new Vector3(0f,0.13f,0f),new Vector3(0.24f,0.26f,0.16f),0.12f); break;
            }
            // Shelf-sprite polish (Mark: look good from a distance): a dark
            // base rim grounds every item on its board, and packaged goods
            // get one bold cream label plate with a gold dot — the same
            // read at normal zoom as the picker icon.
            LowPolyKit.CylPart(t,"BaseRim",shade,new Vector3(0f,0.012f,0f),0.15f,0.16f,0.024f,14);
            switch (shape)
            {
                case "boxflat": case "boxflat2": case "case": case "pack": case "packflat":
                case "wipes": case "bagbig": case "bagbig2": case "bagbig3": case "bag": case "bag2":
                case "backpack": case "lunchbox": case "crate": case "tub": case "tubs":
                    LowPolyKit.BoxPart(t,"LabelPlate",cream,new Vector3(0f,0.15f,0.115f),new Vector3(0.15f,0.11f,0.016f));
                    LowPolyKit.EllipsoidPart(t,"LabelDot",gold,new Vector3(0f,0.15f,0.128f),new Vector3(0.06f,0.06f,0.02f));
                    break;
            }
        }

        public static GameObject BuildProduct(string productId, string colorHex)
        {
            var kind = ProductKinds.For(productId);
            var labelColor = LowPolyPalette.ParseHex(colorHex, Color.white);
            var label = LowPolyPalette.LabelMat(labelColor);
            var labelShade = LowPolyPalette.ShadeMat(labelColor);
            var cream = LowPolyPalette.CreamMat;
            var root = new GameObject("Unit");
            var t = root.transform;

            // RB-B03 Wave 1: distinct silhouettes for the earliest / weakest-
            // fallback goods (Phase-3 nine + electronics trio). Each reads by
            // shape alone at phone size; label colour is the product's own.
            var gold = LowPolyPalette.GoldMat;
            var charcoal = LowPolyPalette.Mat(new Color(0.13f, 0.15f, 0.19f));
            switch (productId)
            {
                case "farmmilk": // tall bottle, cream body, label band, gold cap
                    LowPolyKit.CylPart(t, "MilkBody", cream, new Vector3(0f, 0.13f, 0f), 0.085f, 0.095f, 0.26f, 10);
                    LowPolyKit.CylPart(t, "MilkNeck", cream, new Vector3(0f, 0.285f, 0f), 0.045f, 0.07f, 0.05f, 10);
                    LowPolyKit.CylPart(t, "MilkCap", label, new Vector3(0f, 0.325f, 0f), 0.048f, 0.048f, 0.035f, 10);
                    LowPolyKit.BoxPart(t, "LabelBand", label, new Vector3(0f, 0.13f, 0.092f), new Vector3(0.12f, 0.11f, 0.015f));
                    return root;
                case "butterblock": // low wide block on a dish
                    LowPolyKit.BoxPart(t, "Dish", cream, new Vector3(0f, 0.02f, 0f), new Vector3(0.30f, 0.04f, 0.20f));
                    LowPolyKit.InsetBoxPart(t, "Butter", label, new Vector3(0f, 0.10f, 0f), new Vector3(0.26f, 0.12f, 0.15f), 0.15f);
                    LowPolyKit.BoxPart(t, "ButterStripe", gold, new Vector3(0f, 0.10f, 0.082f), new Vector3(0.26f, 0.035f, 0.012f));
                    return root;
                case "yogurtpots": // two small pots with foil lids
                    foreach (float sx in new[] { -0.075f, 0.075f })
                    {
                        LowPolyKit.CylPart(t, "Pot", cream, new Vector3(sx, 0.08f, 0f), 0.07f, 0.055f, 0.16f, 10);
                        LowPolyKit.CylPart(t, "PotLid", label, new Vector3(sx, 0.17f, 0f), 0.072f, 0.072f, 0.025f, 10);
                        LowPolyKit.BoxPart(t, "PotBand", label, new Vector3(sx, 0.08f, 0.062f), new Vector3(0.08f, 0.06f, 0.012f));
                    }
                    return root;
                case "crowncola": // can with crown cue
                    LowPolyKit.CylPart(t, "CanBody", label, new Vector3(0f, 0.12f, 0f), 0.085f, 0.085f, 0.24f, 10);
                    LowPolyKit.CylPart(t, "CanTop", LowPolyPalette.Mat(LowPolyPalette.Silver), new Vector3(0f, 0.245f, 0f), 0.08f, 0.08f, 0.015f, 10);
                    LowPolyKit.BoxPart(t, "CrownBand", gold, new Vector3(0f, 0.16f, 0.082f), new Vector3(0.13f, 0.05f, 0.015f));
                    foreach (float sx in new[] { -0.04f, 0f, 0.04f })
                        LowPolyKit.BoxPart(t, "CrownPoint", gold, new Vector3(sx, 0.20f, 0.082f), new Vector3(0.025f, 0.035f, 0.015f));
                    return root;
                case "berryfizz": // round bottle, berry cluster label
                    LowPolyKit.CylPart(t, "FizzBody", label, new Vector3(0f, 0.11f, 0f), 0.09f, 0.095f, 0.22f, 10);
                    LowPolyKit.CylPart(t, "FizzNeck", labelShade, new Vector3(0f, 0.255f, 0f), 0.035f, 0.06f, 0.07f, 10);
                    LowPolyKit.CylPart(t, "FizzCap", gold, new Vector3(0f, 0.30f, 0f), 0.038f, 0.038f, 0.03f, 10);
                    foreach (float sx in new[] { -0.035f, 0.035f })
                        LowPolyKit.EllipsoidPart(t, "Berry", cream, new Vector3(sx, 0.11f, 0.09f), new Vector3(0.055f, 0.055f, 0.025f));
                    return root;
                case "goldenlemonade": // jug with lemon slice
                    LowPolyKit.CylPart(t, "Jug", label, new Vector3(0f, 0.13f, 0f), 0.085f, 0.10f, 0.26f, 10);
                    LowPolyKit.CylPart(t, "JugLid", gold, new Vector3(0f, 0.275f, 0f), 0.07f, 0.07f, 0.035f, 10);
                    LowPolyKit.CylPart(t, "LemonSlice", cream, new Vector3(0f, 0.14f, 0.095f), 0.05f, 0.05f, 0.02f, 10, new Vector3(90f, 0f, 0f));
                    LowPolyKit.CylPart(t, "LemonCore", gold, new Vector3(0f, 0.14f, 0.105f), 0.032f, 0.032f, 0.012f, 10, new Vector3(90f, 0f, 0f));
                    return root;
                case "icedtea": // carton with straw
                    LowPolyKit.InsetBoxPart(t, "TeaCarton", label, new Vector3(0f, 0.13f, 0f), new Vector3(0.20f, 0.26f, 0.16f), 0.12f);
                    LowPolyKit.BoxPart(t, "TeaLabel", cream, new Vector3(0f, 0.13f, 0.085f), new Vector3(0.14f, 0.14f, 0.012f));
                    var straw = LowPolyKit.CylPart(t, "Straw", LowPolyPalette.Mat(new Color(0.78f, 0.10f, 0.16f)), new Vector3(0.05f, 0.31f, 0f), 0.016f, 0.016f, 0.14f, 6);
                    straw.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                    return root;
                case "cinnamonswirl": // flat swirl bun on a tray
                    LowPolyKit.CylPart(t, "Tray", cream, new Vector3(0f, 0.02f, 0f), 0.15f, 0.13f, 0.04f, 12);
                    LowPolyKit.CylPart(t, "Swirl", LowPolyPalette.Mat(new Color(0.85f, 0.62f, 0.34f)), new Vector3(0f, 0.09f, 0f), 0.13f, 0.14f, 0.10f, 12);
                    LowPolyKit.TorusPart(t, "SwirlRing", LowPolyPalette.Mat(new Color(0.55f, 0.32f, 0.16f)), new Vector3(0f, 0.145f, 0f), 0.075f, 0.022f, default, new Vector3(90f, 0f, 0f), 14, 6);
                    LowPolyKit.EllipsoidPart(t, "SwirlCentre", label, new Vector3(0f, 0.15f, 0f), new Vector3(0.07f, 0.04f, 0.07f));
                    return root;
                case "seededroll": // oval roll, seed dots, paper band
                    var roll = LowPolyKit.Part(t, "Roll", LowPolyKit.Sphere(0.15f, 8, 6),
                        LowPolyPalette.Mat(new Color(0.88f, 0.66f, 0.38f)), new Vector3(0f, 0.09f, 0f));
                    roll.transform.localScale = new Vector3(1.15f, 0.65f, 0.85f);
                    LowPolyKit.BoxPart(t, "RollBand", label, new Vector3(0f, 0.08f, 0.105f), new Vector3(0.18f, 0.07f, 0.015f));
                    foreach (float sx in new[] { -0.08f, -0.03f, 0.03f, 0.08f })
                        LowPolyKit.EllipsoidPart(t, "Seed", cream, new Vector3(sx, 0.175f, 0.03f), new Vector3(0.035f, 0.02f, 0.05f));
                    return root;
                case "headphones": // band + two cups on a stand
                    LowPolyKit.BoxPart(t, "StandBase", charcoal, new Vector3(0f, 0.02f, 0f), new Vector3(0.26f, 0.04f, 0.18f));
                    LowPolyKit.TorusPart(t, "Band", charcoal, new Vector3(0f, 0.17f, 0f), 0.115f, 0.025f, default, default, 14, 6);
                    foreach (float sx in new[] { -0.115f, 0.115f })
                    {
                        LowPolyKit.EllipsoidPart(t, "Cup", label, new Vector3(sx, 0.14f, 0f), new Vector3(0.09f, 0.16f, 0.12f));
                        LowPolyKit.EllipsoidPart(t, "CupPad", charcoal, new Vector3(sx * 0.82f, 0.14f, 0.045f), new Vector3(0.05f, 0.11f, 0.05f));
                    }
                    return root;
                case "phone": // slab phone, lit screen, camera dot
                    var phone = LowPolyKit.InsetBoxPart(t, "Phone", charcoal, new Vector3(0f, 0.16f, 0f), new Vector3(0.17f, 0.32f, 0.035f), 0.18f);
                    phone.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
                    LowPolyKit.BoxPart(t, "Screen", LowPolyPalette.EmissiveMat(new Color(0.55f, 0.85f, 0.95f), new Color(0.25f, 0.55f, 0.75f)),
                        new Vector3(0f, 0.16f, 0.028f), new Vector3(0.14f, 0.27f, 0.012f), new Vector3(-8f, 0f, 0f));
                    LowPolyKit.BoxPart(t, "ScreenBar", label, new Vector3(0f, 0.24f, 0.038f), new Vector3(0.10f, 0.04f, 0.008f), new Vector3(-8f, 0f, 0f));
                    LowPolyKit.BoxPart(t, "PhoneStand", charcoal, new Vector3(0f, 0.02f, -0.03f), new Vector3(0.20f, 0.04f, 0.16f));
                    return root;
                case "speaker": // box speaker cabinet, two cones (matches picker icon)
                    LowPolyKit.InsetBoxPart(t, "SpeakerBody", LowPolyPalette.Mat(LowPolyPalette.Wood), new Vector3(0f, 0.15f, 0f), new Vector3(0.22f, 0.30f, 0.16f), 0.12f);
                    LowPolyKit.BoxPart(t, "SpeakerFace", cream, new Vector3(0f, 0.15f, 0.085f), new Vector3(0.18f, 0.26f, 0.012f));
                    LowPolyKit.CylPart(t, "SpeakerCone", charcoal, new Vector3(0f, 0.10f, 0.095f), 0.06f, 0.06f, 0.025f, 12, new Vector3(90f, 0f, 0f));
                    LowPolyKit.EllipsoidPart(t, "SpeakerDome", label, new Vector3(0f, 0.10f, 0.11f), new Vector3(0.06f, 0.06f, 0.03f));
                    LowPolyKit.CylPart(t, "SpeakerTweeter", charcoal, new Vector3(0f, 0.235f, 0.095f), 0.032f, 0.032f, 0.025f, 10, new Vector3(90f, 0f, 0f));
                    return root;
                case "x28_toyblocks": BuildB035(t, "blocks", label, labelShade, cream, gold, charcoal); return root;
                case "x28_toytrain": BuildB035(t, "train", label, labelShade, cream, gold, charcoal); return root;
                case "x28_plushbear": BuildB035(t, "bear", label, labelShade, cream, gold, charcoal); return root;
                case "x28_toydrum": BuildB035(t, "drum", label, labelShade, cream, gold, charcoal); return root;
                case "x28_yoyo": BuildB035(t, "yoyo", label, labelShade, cream, gold, charcoal); return root;
                case "x28_toycastle": BuildB035(t, "castle", label, labelShade, cream, gold, charcoal); return root;
                case "x28_dollhouse": BuildB035(t, "house", label, labelShade, cream, gold, charcoal); return root;
                case "x28_foamsword": BuildB035(t, "sword", label, labelShade, cream, gold, charcoal); return root;
                case "x28_toyrobot": BuildB035(t, "robot", label, labelShade, cream, gold, charcoal); return root;
                case "x28_playtent": BuildB035(t, "tent", label, labelShade, cream, gold, charcoal); return root;
                case "x28_toycrown": BuildB035(t, "crown", label, labelShade, cream, gold, charcoal); return root;
                case "x28_toothpaste": BuildB035(t, "tube", label, labelShade, cream, gold, charcoal); return root;
                case "x28_toothbrush": BuildB035(t, "brush", label, labelShade, cream, gold, charcoal); return root;
                case "x28_hairbrush": BuildB035(t, "brush2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_sunscreen": BuildB035(t, "tube2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_hairties": BuildB035(t, "rings", label, labelShade, cream, gold, charcoal); return root;
                case "x28_facemask": BuildB035(t, "mask", label, labelShade, cream, gold, charcoal); return root;
                case "x28_puzzlebox": BuildB035(t, "boxflat", label, labelShade, cream, gold, charcoal); return root;
                case "x28_boardgame": BuildB035(t, "boxflat2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_waterblaster": BuildB035(t, "blaster", label, labelShade, cream, gold, charcoal); return root;
                case "x28_kite": BuildB035(t, "kite", label, labelShade, cream, gold, charcoal); return root;
                case "x28_racecarset": BuildB035(t, "car", label, labelShade, cream, gold, charcoal); return root;
                case "x28_marbleset": BuildB035(t, "marbles", label, labelShade, cream, gold, charcoal); return root;
                case "x28_handsoap": BuildB035(t, "pump", label, labelShade, cream, gold, charcoal); return root;
                case "x28_shampoo": BuildB035(t, "bottle", label, labelShade, cream, gold, charcoal); return root;
                case "x28_bodylotion": BuildB035(t, "pump2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_facecream": BuildB035(t, "jarwide", label, labelShade, cream, gold, charcoal); return root;
                case "x28_lipbalm": BuildB035(t, "stick", label, labelShade, cream, gold, charcoal); return root;
                case "x28_bathsalts": BuildB035(t, "jar", label, labelShade, cream, gold, charcoal); return root;
                case "x28_cottonpads": BuildB035(t, "pads", label, labelShade, cream, gold, charcoal); return root;
                case "x28_nailkit": BuildB035(t, "case", label, labelShade, cream, gold, charcoal); return root;
                case "x28_perfumemist": BuildB035(t, "spray", label, labelShade, cream, gold, charcoal); return root;
                case "x28_handcream": BuildB035(t, "tube3", label, labelShade, cream, gold, charcoal); return root;
                case "x28_bathtowel": BuildB035(t, "towel", label, labelShade, cream, gold, charcoal); return root;
                case "x28_fishflakes": BuildB035(t, "tub", label, labelShade, cream, gold, charcoal); return root;
                case "x28_chewbone": BuildB035(t, "bone", label, labelShade, cream, gold, charcoal); return root;
                case "x28_leash": BuildB035(t, "leash", label, labelShade, cream, gold, charcoal); return root;
                case "x28_petbed": BuildB035(t, "bed", label, labelShade, cream, gold, charcoal); return root;
                case "x28_squeaktoy": BuildB035(t, "duck", label, labelShade, cream, gold, charcoal); return root;
                case "x28_hamsterwheel": BuildB035(t, "wheel", label, labelShade, cream, gold, charcoal); return root;
                case "x28_scratchpost": BuildB035(t, "post", label, labelShade, cream, gold, charcoal); return root;
                case "x28_petbowl": BuildB035(t, "bowl", label, labelShade, cream, gold, charcoal); return root;
                case "x28_travelcrate": BuildB035(t, "crate", label, labelShade, cream, gold, charcoal); return root;
                case "x28_petball": BuildB035(t, "ball", label, labelShade, cream, gold, charcoal); return root;
                case "x28_sippycup": BuildB035(t, "sippy", label, labelShade, cream, gold, charcoal); return root;
                case "x28_nightlight": BuildB035(t, "lamp", label, labelShade, cream, gold, charcoal); return root;
                case "x28_bathtoy": BuildB035(t, "duck2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_kidssocks": BuildB035(t, "socks", label, labelShade, cream, gold, charcoal); return root;
                case "x28_kidscap": BuildB035(t, "cap", label, labelShade, cream, gold, charcoal); return root;
                case "x28_dogkibble": BuildB035(t, "bagbig", label, labelShade, cream, gold, charcoal); return root;
                case "x28_catkibble": BuildB035(t, "bagbig2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_birdseed": BuildB035(t, "bag", label, labelShade, cream, gold, charcoal); return root;
                case "x28_petshampoo": BuildB035(t, "bottle2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_catlitter": BuildB035(t, "bagbig3", label, labelShade, cream, gold, charcoal); return root;
                case "x28_aquariumplant": BuildB035(t, "plant", label, labelShade, cream, gold, charcoal); return root;
                case "x28_pettreats": BuildB035(t, "bag2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_nappies": BuildB035(t, "pack", label, labelShade, cream, gold, charcoal); return root;
                case "x28_babywipes": BuildB035(t, "wipes", label, labelShade, cream, gold, charcoal); return root;
                case "x28_babyfoodjar": BuildB035(t, "jar2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_kidsshampoo": BuildB035(t, "bottle3", label, labelShade, cream, gold, charcoal); return root;
                case "x28_storybook": BuildB035(t, "book", label, labelShade, cream, gold, charcoal); return root;
                case "x28_crayonset": BuildB035(t, "crayons", label, labelShade, cream, gold, charcoal); return root;
                case "x28_kidsbackpack": BuildB035(t, "backpack", label, labelShade, cream, gold, charcoal); return root;
                case "x28_lunchbox": BuildB035(t, "lunchbox", label, labelShade, cream, gold, charcoal); return root;
                case "x28_waterbottle": BuildB035(t, "flask", label, labelShade, cream, gold, charcoal); return root;
                case "x28_stickerpack": BuildB035(t, "packflat", label, labelShade, cream, gold, charcoal); return root;
                case "x28_colouringbook": BuildB035(t, "book2", label, labelShade, cream, gold, charcoal); return root;
                case "x28_playdough": BuildB035(t, "tubs", label, labelShade, cream, gold, charcoal); return root;
            }
            switch (kind)
            {
                case ProductKind.CerealBox:
                    LowPolyKit.InsetBoxPart(t, "Box", label, new Vector3(0f, 0.15f, 0f), new Vector3(0.24f, 0.30f, 0.10f), 0.12f);
                    LowPolyKit.BoxPart(t, "TopFlap", cream, new Vector3(0f, 0.315f, 0f), new Vector3(0.22f, 0.03f, 0.09f));
                    LowPolyKit.BoxPart(t, "Stripe", LowPolyPalette.GoldMat, new Vector3(0f, 0.20f, 0.055f), new Vector3(0.24f, 0.05f, 0.012f));
                    break;
                case ProductKind.MilkCarton:
                    LowPolyKit.InsetBoxPart(t, "Carton", cream, new Vector3(0f, 0.11f, 0f), new Vector3(0.19f, 0.22f, 0.19f), 0.1f);
                    LowPolyKit.Part(t, "Gable", LowPolyKit.Prism(0.19f, 0.09f, 0.19f), label, new Vector3(0f, 0.22f, 0f));
                    LowPolyKit.BoxPart(t, "LabelBand", label, new Vector3(0f, 0.12f, 0.098f), new Vector3(0.17f, 0.10f, 0.012f));
                    break;
                case ProductKind.BreadLoaf:
                    var loaf = LowPolyKit.Part(t, "Loaf", LowPolyKit.Sphere(0.16f, 7, 5),
                        LowPolyPalette.Mat(new Color(0.85f, 0.58f, 0.28f)), new Vector3(0f, 0.10f, 0f));
                    loaf.transform.localScale = new Vector3(1.15f, 0.72f, 0.8f);
                    LowPolyKit.BoxPart(t, "LabelBand", label, new Vector3(0f, 0.09f, 0.115f), new Vector3(0.20f, 0.07f, 0.012f));
                    foreach (float sx in new[] { -0.07f, 0.07f })
                        LowPolyKit.BoxPart(t, "Score", cream, new Vector3(sx, 0.205f, 0f), new Vector3(0.025f, 0.015f, 0.10f), new Vector3(0f, 0f, sx > 0 ? -24f : 24f));
                    break;
                case ProductKind.Can:
                    LowPolyKit.CylPart(t, "CanBody", label, new Vector3(0f, 0.11f, 0f), 0.085f, 0.085f, 0.22f, 9);
                    LowPolyKit.CylPart(t, "CanTop", LowPolyPalette.Mat(LowPolyPalette.Silver), new Vector3(0f, 0.225f, 0f), 0.082f, 0.082f, 0.015f, 9);
                    LowPolyKit.CylPart(t, "CanBase", labelShade, new Vector3(0f, 0.008f, 0f), 0.082f, 0.082f, 0.015f, 9);
                    break;
                case ProductKind.ProduceCrate:
                    // open wooden crate: 4 thin walls + base, produce spheres heaped inside
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        LowPolyKit.BoxPart(t, "CrateWallX", LowPolyPalette.Mat(LowPolyPalette.Wood), new Vector3(sx * 0.115f, 0.07f, 0f), new Vector3(0.03f, 0.14f, 0.26f));
                        LowPolyKit.BoxPart(t, "CrateWallZ", LowPolyPalette.Mat(LowPolyPalette.WoodLight), new Vector3(0f, 0.07f, sx * 0.115f), new Vector3(0.26f, 0.14f, 0.03f));
                    }
                    LowPolyKit.BoxPart(t, "CrateBase", LowPolyPalette.Mat(LowPolyPalette.Wood), new Vector3(0f, 0.015f, 0f), new Vector3(0.26f, 0.03f, 0.26f));
                    LowPolyKit.Part(t, "Produce1", LowPolyKit.Sphere(0.075f, 6, 5), label, new Vector3(-0.06f, 0.16f, 0.02f));
                    LowPolyKit.Part(t, "Produce2", LowPolyKit.Sphere(0.075f, 6, 5), label, new Vector3(0.06f, 0.16f, -0.03f));
                    LowPolyKit.Part(t, "Produce3", LowPolyKit.Sphere(0.07f, 6, 5), labelShade, new Vector3(0f, 0.22f, 0f));
                    break;
                case ProductKind.FrozenBox:
                    LowPolyKit.InsetBoxPart(t, "Box", LowPolyPalette.Mat(new Color(0.88f, 0.94f, 0.98f)), new Vector3(0f, 0.12f, 0f), new Vector3(0.25f, 0.24f, 0.09f), 0.12f);
                    LowPolyKit.BoxPart(t, "LabelBand", label, new Vector3(0f, 0.13f, 0.05f), new Vector3(0.23f, 0.11f, 0.012f));
                    LowPolyKit.BoxPart(t, "FrostTop", cream, new Vector3(0f, 0.245f, 0f), new Vector3(0.23f, 0.02f, 0.08f));
                    break;
                case ProductKind.Bottle:
                    LowPolyKit.CylPart(t, "BottleBody", label, new Vector3(0f, 0.10f, 0f), 0.075f, 0.085f, 0.20f, 8);
                    LowPolyKit.CylPart(t, "BottleNeck", labelShade, new Vector3(0f, 0.245f, 0f), 0.032f, 0.055f, 0.09f, 8);
                    LowPolyKit.CylPart(t, "BottleCap", LowPolyPalette.GoldMat, new Vector3(0f, 0.30f, 0f), 0.036f, 0.036f, 0.03f, 8);
                    break;
                case ProductKind.Jar:
                    LowPolyKit.CylPart(t, "JarBody", label, new Vector3(0f, 0.11f, 0f), 0.095f, 0.10f, 0.22f, 10);
                    LowPolyKit.CylPart(t, "JarLid", LowPolyPalette.GoldMat, new Vector3(0f, 0.245f, 0f), 0.10f, 0.10f, 0.045f, 10);
                    LowPolyKit.BoxPart(t, "LabelBand", cream, new Vector3(0f, 0.11f, 0.098f), new Vector3(0.13f, 0.10f, 0.012f));
                    break;
                case ProductKind.Bag:
                    LowPolyKit.InsetBoxPart(t, "BagBody", label, new Vector3(0f, 0.13f, 0f), new Vector3(0.23f, 0.26f, 0.15f), 0.22f);
                    LowPolyKit.BoxPart(t, "BagFold", labelShade, new Vector3(0f, 0.275f, 0f), new Vector3(0.21f, 0.045f, 0.13f));
                    LowPolyKit.BoxPart(t, "LabelFace", cream, new Vector3(0f, 0.14f, 0.082f), new Vector3(0.14f, 0.13f, 0.012f));
                    LowPolyKit.BoxPart(t, "BagStripe", LowPolyPalette.GoldMat, new Vector3(0f, 0.225f, 0.082f), new Vector3(0.14f, 0.03f, 0.012f));
                    break;
                default: // GenericBox
                    LowPolyKit.InsetBoxPart(t, "Box", label, new Vector3(0f, 0.12f, 0f), new Vector3(0.24f, 0.24f, 0.16f), 0.14f);
                    LowPolyKit.BoxPart(t, "LabelFace", cream, new Vector3(0f, 0.13f, 0.085f), new Vector3(0.16f, 0.12f, 0.012f));
                    break;
            }
            return root;
        }

        /// <summary>The product block's primary (label) material — its first renderer
        /// whose material is not a shared accent (cream/gold/wood/silver).</summary>
        public static Material PrimaryMaterial(GameObject product)
        {
            var rs = product.GetComponentsInChildren<MeshRenderer>(true);
            return rs.Length > 0 ? rs[0].sharedMaterial : null;
        }
    }
}
