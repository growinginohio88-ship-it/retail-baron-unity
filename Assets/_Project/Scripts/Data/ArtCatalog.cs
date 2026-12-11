using System;
using UnityEngine;

namespace RetailBaron.Data
{
    /// <summary>
    /// Points the game at the team's art. Every slot is optional: anything left empty falls back to
    /// greybox shapes, so art can drop in one piece at a time without code changes.
    /// Imported .glb files (via glTFast) can be dragged into these slots, or filled automatically
    /// from file names with Retail Baron > 3. Auto-fill Art Catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Retail Baron/Art Catalog", fileName = "ArtCatalog")]
    public class ArtCatalog : ScriptableObject
    {
        [Serializable]
        public class ProductArt
        {
            public string productId;      // matches ProductDef.id, e.g. "apples"
            public GameObject prefab;     // one unit of the product (RB_PRD_*)
        }

        [Header("Store")]
        [Tooltip("One per department row, in Economy order (RB_ENV_Gondola_*). Front faces +z.")]
        public GameObject[] gondolaPerDepartment = new GameObject[4];
        public GameObject register;       // RB_ENV_CheckoutLane
        [Tooltip("Floor tile per store tier (RB_ENV_FloorTier1..5), tiled to fill the floor.")]
        public GameObject[] floorTilePerTier = new GameObject[5];
        public float floorTileSize = 2f;
        public GameObject lowStockMarker; // RB_ENV_MarkerLowStock
        public GameObject patienceGreen, patienceYellow, patienceRed;

        [Header("Product layout on a gondola")]
        [Tooltip("Heights of the shelf boards products sit on, front side of the gondola.")]
        public float[] shelfBoardHeights = { 0.42f, 0.82f };
        public float shelfUsableWidth = 1.3f;
        public float shelfFrontZ = 0.22f;

        [Header("Characters")]
        public GameObject baron;          // RB_CHR_Baron
        public GameObject[] shoppers;     // picked at random per shopper
        public GameObject cashier;        // RB_CHR_Cashier_Variant*
        public GameObject stocker;        // RB_CHR_Stocker_Variant*
        public GameObject basketProp;     // RB_CHR_PropBasketFull

        [Header("Products")]
        public ProductArt[] products;

        public GameObject ProductPrefab(string id)
        {
            if (products == null) return null;
            foreach (var p in products) if (p != null && p.productId == id) return p.prefab;
            return null;
        }

        public GameObject Gondola(int row) =>
            gondolaPerDepartment != null && row >= 0 && row < gondolaPerDepartment.Length ? gondolaPerDepartment[row] : null;

        public GameObject FloorTile(int tier) =>
            floorTilePerTier != null && tier >= 1 && tier <= floorTilePerTier.Length ? floorTilePerTier[tier - 1] : null;

        /// <summary>The asset name the team's pipeline uses for a display name: "Pantry &amp; Drinks" -> "PantryDrinks".</summary>
        public static string PascalKey(string displayName)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var ch in displayName) if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }
    }
}
