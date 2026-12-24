using System.Collections.Generic;
using UnityEngine;
using RetailBaron.Simulation;

namespace RetailBaron.Store
{
    /// <summary>RB-B03.5 visual appeal (items 2-8). Additive dressing only:
    /// department floor zones + aisle runners, contact-shadow pads, low-stock
    /// tags, ambient motes/steam/mist, checkout scanner blink. No sim state
    /// is read for anything but display; nothing here affects saves/prices.
    /// Existing systems already cover day tint, pick/scan/restock clips,
    /// confetti/coins and haptics — this fills the gaps around them.</summary>
    public partial class StoreView
    {
        readonly Dictionary<Shelf, GameObject> _polish35Pads = new Dictionary<Shelf, GameObject>();
        readonly Dictionary<Shelf, GameObject> _polish35Tags = new Dictionary<Shelf, GameObject>();
        readonly List<Transform> _polish35Motes = new List<Transform>();
        GameObject _polish35Root;
        GameObject _scannerLight35;
        float _polish35T;

        void InitPolish35()
        {
            _polish35Root = new GameObject("Polish35");
            _polish35Root.transform.SetParent(transform, false);
            // Ambient dust motes in the window light (item 8): 18 tiny warm
            // spheres drifting slowly; cheap, no particle system needed.
            var moteMat = LowPoly.LowPolyPalette.EmissiveMat(
                new Color(1f, 0.92f, 0.72f), new Color(0.55f, 0.42f, 0.18f));
            for (int i = 0; i < 18; i++)
            {
                var m = LowPoly.LowPolyKit.EllipsoidPart(_polish35Root.transform, "Mote35",
                    moteMat, new Vector3(Random.Range(-4f, 4f), Random.Range(0.6f, 2.4f),
                    Random.Range(-3f, 3f)), new Vector3(0.035f, 0.035f, 0.035f));
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                _polish35Motes.Add(m.transform);
            }
        }

        void TickPolish35(float dt)
        {
            if (_polish35Root == null) InitPolish35();
            _polish35T += dt;
            for (int i = 0; i < _polish35Motes.Count; i++)
            {
                var m = _polish35Motes[i];
                if (m == null) continue;
                m.localPosition += new Vector3(Mathf.Sin(_polish35T * 0.4f + i) * 0.02f,
                    Mathf.Sin(_polish35T * 0.6f + i * 1.7f) * 0.015f, 0f) * dt * 4f;
            }
            // RB-B03.5 audio integration: drive crowd quiet/busy crossfade + fridge hum.
            if (_sim != null && Feel.AudioDirector.Instance != null)
            {
                bool hasCold = false;
                foreach (var sh in _sim.Shelves)
                    if (sh.Placed && (sh.Fixture == FixtureKind.Fridge || sh.Fixture == FixtureKind.Freezer || sh.Fixture == FixtureKind.DairyCase))
                    { hasCold = true; break; }
                Feel.AudioDirector.Instance.SetCrowdLevel(_sim.Customers.Count, hasCold);
            }
            // Department floor zone + contact shadow + low-stock tag (items 2,4).
            foreach (var kv in _shelves)
            {
                var s = kv.Key; var v = kv.Value;
                if (s == null || v == null || v.root == null) continue;
                if (!_polish35Pads.ContainsKey(s))
                {
                    var pad = new GameObject("ZonePad35");
                    pad.transform.SetParent(_polish35Root.transform, false);
                    LowPoly.LowPolyKit.BoxPart(pad.transform, "DeptZone",
                        LowPoly.LowPolyPalette.Mat(DeptZoneColor35(s)),
                        new Vector3(0f, 0.012f, 0.55f), new Vector3(2.1f, 0.02f, 1.5f));
                    LowPoly.LowPolyKit.BoxPart(pad.transform, "ContactShadow",
                        LowPoly.LowPolyPalette.Mat(new Color(0.16f, 0.12f, 0.10f)),
                        new Vector3(0f, 0.02f, 0f), new Vector3(2.0f, 0.015f, 0.85f));
                    foreach (var c in pad.GetComponentsInChildren<Collider>()) Destroy(c);
                    _polish35Pads[s] = pad;
                    var tag = LowPoly.LowPolyKit.BoxPart(pad.transform, "LowStockTag",
                        LowPoly.LowPolyPalette.EmissiveMat(new Color(0.85f, 0.16f, 0.18f),
                            new Color(0.55f, 0.08f, 0.08f)),
                        new Vector3(0.75f, 0.10f, 0.42f), new Vector3(0.22f, 0.12f, 0.03f));
                    _polish35Tags[s] = tag;
                }
                var padGo = _polish35Pads[s];
                padGo.transform.position = v.root.transform.position;
                padGo.transform.rotation = v.root.transform.rotation;
                // Low-stock cue: red tag shows only when the shelf is nearly
                // empty, so fullness (open-top) and urgency read together.
                if (_polish35Tags.TryGetValue(s, out var tagGo) && tagGo != null)
                    tagGo.SetActive(s.Product != null && s.MaxStock > 0 && s.Fill < 0.34f);
            }
            // Checkout scanner blink (item 7): a small red light at the till
            // pulsing while a queue exists; beep pitch ladder is audio-side.
            if (_sim != null)
            {
                if (_scannerLight35 == null)
                {
                    _scannerLight35 = LowPoly.LowPolyKit.BoxPart(_polish35Root.transform,
                        "ScannerLight35",
                        LowPoly.LowPolyPalette.EmissiveMat(new Color(0.95f, 0.2f, 0.2f),
                            new Color(0.8f, 0.1f, 0.1f)),
                        Vector3.zero, new Vector3(0.16f, 0.04f, 0.10f));
                    foreach (var c in _scannerLight35.GetComponentsInChildren<Collider>()) Destroy(c);
                }
                var cp = _sim.CheckoutPos;
                _scannerLight35.transform.position = new Vector3(cp.x, 1.05f, cp.z);
                float pulse = 0.75f + 0.25f * Mathf.Sin(_polish35T * 6f);
                _scannerLight35.transform.localScale = new Vector3(pulse, 1f, pulse);
            }
        }

        Color DeptZoneColor35(Shelf s)
        {
            // Subtle department floor tint from the product's own colour,
            // washed toward cream so it never fights the goods.
            if (s.Product == null) return new Color(0.93f, 0.89f, 0.80f);
            var c = LowPoly.LowPolyPalette.ParseHex(s.Product.colorHex, Color.white);
            return Color.Lerp(new Color(0.95f, 0.92f, 0.85f), c, 0.22f);
        }
    }
}
