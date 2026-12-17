using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class WheelDeckEditor : MonoBehaviour
{
    // Una posición seleccionable de la ruleta vertical: un gajo colocado o una mitad libre
    private struct Spot
    {
        public int slot;
        public bool extra;
        public HalfSide side;
        public bool empty;
        public bool fullSlot;   // hueco vacío de tamaño 1 (hueco entero libre)
    }

    [Header("Referencias")]
    [SerializeField] private WheelController wheel;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private Shop shop;

    [Header("Ruleta vertical")]
    [SerializeField] private Transform previewRoot;
    [SerializeField] private float selectedLift = 0.15f;
    [Header("Huecos libres (solo en la tienda)")]
    [Tooltip("Gajo 'vacío' de tamaño 1. Se muestra en los huecos enteros libres. Si está vacío, un hueco libre se muestra como dos mitades")]
    [SerializeField] private WheelTile emptyFullTile;
    [Tooltip("Gajo 'vacío' de tamaño 0.5. Se muestra en cada mitad libre")]
    [SerializeField] private WheelTile emptyHalfTile;

    [Header("Gajos en venta")]
    [SerializeField] private List<WheelTile> tilePool;
    [SerializeField] private Transform offersRoot;
    [SerializeField, Min(1)] private int offerCount = 3;
    [SerializeField] private float offerSpacing = 0.8f;
    [SerializeField] private float offerScale = 0.5f;
    [SerializeField] private TMP_Text[] offerLabels;
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TMP_Text messageText;

    [Header("Restock")]
    [SerializeField] private int restockBaseCost = 50;
    [SerializeField] private int restockCostIncrease = 25;
    [SerializeField] private TMP_Text restockCostText;

    private readonly List<GameObject> previewObjects = new List<GameObject>();
    private readonly List<Spot> previewSpots = new List<Spot>();
    private GameObject[] offerObjects = new GameObject[0];
    private WheelTile[] offers = new WheelTile[0];
    private WheelTile[] starterTiles;
    private HalfSide[] starterSides;
    private WheelTile[] starterExtras;
    private int selectedSpot = -1;
    private int selectedOffer = -1;
    private bool warnedMissingEmpty;
    private Coroutine messageRoutine;
    private readonly List<Transform> anchors = new List<Transform>();

    private int currentRestockCost;

    private void Start()
    {
        int n = wheel.slots.Length;
        starterTiles = new WheelTile[n];
        starterSides = new HalfSide[n];
        starterExtras = new WheelTile[n];

        currentRestockCost = restockBaseCost;
        UpdateRestockCostText();
        HideMessage();

        for (int i = 0; i < n; i++)
        {
            starterTiles[i] = wheel.slots[i].tile;
            starterSides[i] = wheel.slots[i].halfSide;
            starterExtras[i] = wheel.slots[i].extraTile;
        }
    }

    private void OnEnable()
    {
        shop.Opened += HandleOpened;
        shop.Closed += HandleClosed;
        shop.Restocked += RollOffers;
        roundManager.RoundLost += ResetWheel;
    }

    private void OnDisable()
    {
        if (shop != null)
        {
            shop.Opened -= HandleOpened;
            shop.Closed -= HandleClosed;
            shop.Restocked -= RollOffers;
        }

        if (roundManager != null) roundManager.RoundLost -= ResetWheel;
    }

    private void HandleOpened()
    {
        Debug.Log("DeckEditor: tienda abierta");
        wheel.RestoreLayout();

        RebuildPreview();
        Debug.Log($"DeckEditor: {previewSpots.Count} posiciones creadas en {previewRoot.name}");

        RollOffers();
    }

    private void HandleClosed()
    {
        ClearPreview();

        foreach (var o in offerObjects)
        {
            if (o != null)
            {
                Destroy(o);
            }
        }

        offerObjects = new GameObject[0];
        selectedSpot = selectedOffer = -1;

        HideMessage();
    }

    private void ResetWheel()
    {
        if (starterTiles == null) return;

        for (int i = 0; i < starterTiles.Length; i++)
        {
            WheelSlot s = wheel.slots[i];

            if (s.tile != starterTiles[i] || s.halfSide != starterSides[i] || s.extraTile != starterExtras[i])
                wheel.SetSlot(i, starterTiles[i], starterSides[i], starterExtras[i]);
        }
    }

    public void RestockOffers()
    {
        if (!inventory.TrySpend(currentRestockCost))
        {
            Say("No tienes suficiente dinero para reponer las ofertas.");
            return;
        }

        RollOffers();
        currentRestockCost += restockCostIncrease;
        UpdateRestockCostText();
        Say($"Nuevos gajos/comodines han aparecido");
    }

    private void UpdateRestockCostText()
    {
        if (restockCostText != null)
            restockCostText.text = $"Reponer: {currentRestockCost} €";
    }

    // ---------- Ruleta vertical ----------

    private void ClearPreview()
    {
        foreach (var o in previewObjects)
        {
            if (o != null) Destroy(o);
        }

        previewObjects.Clear();
        previewSpots.Clear();
    }

    private void RebuildPreview()
    {
        ClearPreview();
        selectedSpot = -1;

        for (int i = 0; i < wheel.slots.Length; i++)
        {
            WheelSlot slot = wheel.slots[i];

            AddPlaced(i, false, slot.tile, slot.halfSide);
            AddPlaced(i, true, slot.extraTile, WheelController.Opposite(slot.halfSide));

            AddFreeSpots(i);
        }

        UpdateLift();
    }

    private void AddPlaced(int slot, bool extra, WheelTile tile, HalfSide side)
    {
        if (tile == null || tile.tileVisualPrefab == null) return;

        GameObject obj = Instantiate(tile.tileVisualPrefab, previewRoot);
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.Euler(0f, wheel.TileCenterAngle(slot, tile, side), 0f);

        int id = previewSpots.Count;
        previewObjects.Add(obj);
        previewSpots.Add(new Spot { slot = slot, extra = extra, side = side, empty = false });

        MakePickable(obj, $"Quitar {tile.tileName}", () => PickSpot(id));
    }

    /// Detecta el espacio libre de un hueco (entero = 1, o mitad = 0.5)
    /// y le pone el gajo "vacío" del tamaño que toca para poder seleccionarlo.
    private void AddFreeSpots(int i)
    {
        WheelSlot slot = wheel.slots[i];
        float per = 360f / wheel.slots.Length;

        if (slot.tile == null)
        {
            if (emptyFullTile != null &&
                wheel.CanPlaceArc(wheel.TileCenterAngle(i, emptyFullTile, HalfSide.First), per * emptyFullTile.slotSize))
            {
                AddEmpty(i, HalfSide.First, emptyFullTile, true);
                return;
            }

            AddHalfIfFree(i, HalfSide.First);
            AddHalfIfFree(i, HalfSide.Second);
        }
        else if (WheelController.IsHalf(slot.tile) && slot.extraTile == null)
        {
            AddHalfIfFree(i, WheelController.Opposite(slot.halfSide));
        }
    }

    private void AddHalfIfFree(int i, HalfSide side)
    {
        if (emptyHalfTile == null)
        {
            if (!warnedMissingEmpty)
            {
                warnedMissingEmpty = true;
                Debug.LogWarning("DeckEditor: falta asignar Empty Half Tile; esas mitades libres no se podrán seleccionar");
            }

            return;
        }

        float per = 360f / wheel.slots.Length;
        float center = wheel.TileCenterAngle(i, emptyHalfTile, side);

        // Si un gajo grande de al lado ocupa ese espacio, no hay hueco libre
        if (!wheel.CanPlaceArc(center, per * emptyHalfTile.slotSize)) return;

        AddEmpty(i, side, emptyHalfTile, false);
    }

    private void AddEmpty(int slot, HalfSide side, WheelTile emptyTile, bool full)
    {
        if (emptyTile.tileVisualPrefab == null) return;

        GameObject obj = Instantiate(emptyTile.tileVisualPrefab, previewRoot);
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.Euler(0f, wheel.TileCenterAngle(slot, emptyTile, side), 0f);

        int id = previewSpots.Count;
        previewObjects.Add(obj);
        previewSpots.Add(new Spot { slot = slot, extra = false, side = side, empty = true, fullSlot = full });

        MakePickable(obj, "Colocar en hueco libre", () => PickSpot(id));
    }

    // ---------- Colocación ----------

    private bool Check(Spot sp, WheelTile add, HalfSide side)
    {
        // Un hueco libre no sustituye nada; un gajo colocado se ignora porque se va a quitar
        int ignoreSlot = sp.empty ? -1 : sp.slot;
        return wheel.CanPlace(add, sp.slot, side, ignoreSlot, sp.extra);
    }

    private bool TryFindPlacement(Spot sp, WheelTile add, out HalfSide side)
    {
        side = sp.side;
        if (Check(sp, add, sp.side)) return true;

        bool isFull = Mathf.Approximately(add.slotSize, 1f);

        if (!isFull && (!sp.empty || sp.fullSlot))
        {
            HalfSide other = WheelController.Opposite(sp.side);

            if (Check(sp, add, other))
            {
                side = other;
                return true;
            }
        }

        return false;
    }

    // ---------- Ofertas ----------

    private void RollOffers()
    {
        foreach (var o in offerObjects) if (o != null) Destroy(o);

        offers = new WheelTile[offerCount];
        offerObjects = new GameObject[offerCount];
        selectedOffer = -1;

        var bag = new List<WheelTile>();

        for (int i = 0; i < offerCount; i++)
        {
            if (bag.Count == 0)
            {
                foreach (var t in tilePool)
                    if (t != null && t.tileVisualPrefab != null) bag.Add(t);
            }

            if (bag.Count == 0) { SetLabel(i, ""); continue; }

            int r = Random.Range(0, bag.Count);
            WheelTile tile = bag[r];
            bag.RemoveAt(r);
            offers[i] = tile;

            GameObject obj = Instantiate(tile.tileVisualPrefab, GetAnchor(i));
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
            offerObjects[i] = obj;

            int index = i;
            MakePickable(obj, $"Seleccionar {tile.tileName} ({tile.shopPrice} €)", () => PickOffer(index));
            SetLabel(i, $"{tile.tileName}\n{tile.shopPrice} €");
        }

        UpdateLift();
    }

    private Transform GetAnchor(int i)
    {
        while (anchors.Count <= i)
        {
            var go = new GameObject("Oferta" + anchors.Count);
            go.transform.SetParent(offersRoot, false);
            anchors.Add(go.transform);
        }

        Transform a = anchors[i];
        a.localPosition = new Vector3((i - (offerCount - 1) * 0.5f) * offerSpacing, 0f, 0f);
        a.localRotation = Quaternion.identity;
        a.localScale = Vector3.one * offerScale;
        return a;
    }

    private void SetLabel(int i, string text)
    {
        if (offerLabels != null && i < offerLabels.Length && offerLabels[i] != null)
            offerLabels[i].text = text;
    }

    // ---------- Selección ----------

    private void PickSpot(int id)
    {
        if (id < 0 || id >= previewSpots.Count) return;

        selectedSpot = selectedSpot == id ? -1 : id;

        if (selectedSpot == id)
        {
            Spot sp = previewSpots[id];

            if (sp.empty)
            {
                WheelTile emptyTile = sp.fullSlot ? emptyFullTile : emptyHalfTile;

                if (emptyTile != null) ShowInfo(emptyTile, "Hueco libre");
                else HideInfo();
            }
            else
            {
                ShowInfo(wheel.GetTile(sp.slot, sp.extra), "En tu ruleta");
            }
        }
        else
        {
            HideInfo();
        }

        UpdateLift();
        TrySwap();
    }

    private void PickOffer(int i)
    {
        selectedOffer = selectedOffer == i ? -1 : i;

        if (selectedOffer == i) ShowInfo(offers[i], $"Precio: {offers[i].shopPrice} €");
        else HideInfo();

        UpdateLift();
        TrySwap();
    }

    private void TrySwap()
    {
        if (selectedSpot < 0 || selectedOffer < 0) return;

        Spot sp = previewSpots[selectedSpot];
        WheelTile add = offers[selectedOffer];
        if (add == null) return;

        WheelTile old = sp.empty ? null : wheel.GetTile(sp.slot, sp.extra);
        if (!sp.empty && old == null) return;

        HalfSide side;
        if (!TryFindPlacement(sp, add, out side))
        {
            Say(sp.empty ? "No cabe en ese hueco" : "No cabe: hay gajos al lado");
            selectedOffer = -1;
            UpdateLift();
            return;
        }

        if (!inventory.TrySpend(add.shopPrice))
        {
            Say("No tienes dinero");
            selectedOffer = -1;
            UpdateLift();
            return;
        }

        int offer = selectedOffer;

        if (sp.empty)
        {
            wheel.SetTile(sp.slot, add, side);
            Say($"{add.tileName} añadido");
        }
        else
        {
            wheel.ReplaceTileAt(sp.slot, sp.extra, add, side);
            Say($"{old.tileName} → {add.tileName}");
        }

        if (offerObjects[offer] != null) Destroy(offerObjects[offer]);
        offerObjects[offer] = null;
        offers[offer] = null;
        SetLabel(offer, "");

        selectedSpot = selectedOffer = -1;
        RebuildPreview();

        if (HUDController.instance != null) HUDController.instance.DisableInteractionText();
    }

    private void UpdateLift()
    {
        for (int i = 0; i < previewObjects.Count; i++)
            if (previewObjects[i] != null)
                previewObjects[i].transform.localPosition = i == selectedSpot ? Vector3.up * selectedLift : Vector3.zero;

        for (int i = 0; i < offerObjects.Length; i++)
            if (offerObjects[i] != null)
                offerObjects[i].transform.localPosition = i == selectedOffer ? Vector3.up * selectedLift : Vector3.zero;
    }

    private static void MakePickable(GameObject obj, string message, UnityAction action)
    {
        Collider col = obj.GetComponentInChildren<Collider>();

        if (col == null)
        {
            MeshFilter mf = obj.GetComponentInChildren<MeshFilter>();
            if (mf == null) return;

            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            col = mc;
        }

        Interactable interactable = col.GetComponent<Interactable>();
        if (interactable == null) interactable = col.gameObject.AddComponent<Interactable>();

        interactable.message = message;
        interactable.AddListener(action);
    }

    // ---------- Mensajes ----------

    private void Say(string text)
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
        }

        if (messageText != null)
        {
            messageText.text = text;
        }

        bool hasMessage = !string.IsNullOrEmpty(text);

        if (messagePanel != null)
        {
            messagePanel.SetActive(hasMessage);
        }

        if (hasMessage)
        {
            messageRoutine = StartCoroutine(ClearMessage());
        }
    }

    private IEnumerator ClearMessage()
    {
        yield return new WaitForSeconds(3f);

        HideMessage();
    }

    private void HideMessage()
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
            messageRoutine = null;
        }

        if (messageText != null)
        {
            messageText.text = "";
        }

        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }
    }

    private void ShowInfo(WheelTile tile, string extra = "")
    {
        if (HUDController.instance == null || tile == null) return;

        string text = tile.Describe(tile.points * tile.multiplier);
        if (extra != "") text += "\n" + extra;
        HUDController.instance.ShowShopDescription(text);
    }

    private void HideInfo()
    {
        if (HUDController.instance != null) HUDController.instance.HideShopDescription();
    }
}