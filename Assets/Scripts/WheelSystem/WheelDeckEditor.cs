using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;


public class WheelDeckEditor : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private WheelController wheel;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private Shop shop;

    [Header("Ruleta vertical")]
    [SerializeField] private Transform previewRoot;
    [SerializeField] private float selectedLift = 0.15f;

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

    private GameObject[] slotObjects = new GameObject[0];
    private GameObject[] offerObjects = new GameObject[0];
    private WheelTile[] offers = new WheelTile[0];
    private WheelTile[] starterTiles;
    private HalfSide[] starterSides;
    private int selectedSlot = -1;
    private int selectedOffer = -1;
    private Coroutine messageRoutine;
    private readonly List<Transform> anchors = new List<Transform>();

    private int currentRestockCost;
    private void Start()
    {
        int n = wheel.slots.Length;
        starterTiles = new WheelTile[n];
        starterSides = new HalfSide[n];

        currentRestockCost = restockBaseCost;
        UpdateRestockCostText();
        HideMessage();

        for (int i = 0; i < n; i++)
        {
            starterTiles[i] = wheel.slots[i].tile;
            starterSides[i] = wheel.slots[i].halfSide;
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

        slotObjects = new GameObject[wheel.slots.Length];
        for (int i = 0; i < slotObjects.Length; i++) BuildSlot(i);

        int created = 0;
        foreach (var o in slotObjects) if (o != null) created++;
        Debug.Log($"DeckEditor: {created} gajos creados en {previewRoot.name}");

        RollOffers();
    }

    private void HandleClosed()
    {
        foreach (var o in slotObjects)
        {
            if (o != null)
            {
                Destroy(o);
            }
        }

        foreach (var o in offerObjects)
        {
            if (o != null)
            {
                Destroy(o);
            }
        }

        slotObjects = new GameObject[0];
        offerObjects = new GameObject[0];
        selectedSlot = selectedOffer = -1;

        HideMessage();
    }

    private void ResetWheel()
    {
        if (starterTiles == null) return;

        for (int i = 0; i < starterTiles.Length; i++)
        {
            if (wheel.slots[i].tile != starterTiles[i] || wheel.slots[i].halfSide != starterSides[i])
                wheel.SetTile(i, starterTiles[i], starterSides[i]);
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



    private void BuildSlot(int i)
    {
        if (slotObjects[i] != null) Destroy(slotObjects[i]);
        slotObjects[i] = null;

        WheelTile tile = wheel.slots[i].tile;
        if (tile == null || tile.tileVisualPrefab == null) return;

        GameObject obj = Instantiate(tile.tileVisualPrefab, previewRoot);
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.Euler(0f, SlotAngle(i), 0f);
        slotObjects[i] = obj;

        int index = i;
        MakePickable(obj, $"Quitar {tile.tileName}", () => PickSlot(index));
        UpdateLift();
    }

    private float SlotAngle(int i)
    {
        float per = 360f / wheel.slots.Length;
        float angle = i * per;
        WheelSlot slot = wheel.slots[i];

        if (slot.tile != null && !Mathf.Approximately(slot.tile.slotSize, 1f))
        {
            float offset = (per - per * slot.tile.slotSize) * 0.5f;
            angle += (slot.halfSide == HalfSide.First ? -1f : 1f) * offset;
        }

        return angle;
    }

    private float CenterAngle(int i, WheelTile tile, HalfSide side)
    {
        float per = 360f / wheel.slots.Length;
        float angle = i * per;

        if (!Mathf.Approximately(tile.slotSize, 1f))
        {
            float offset = (per - per * tile.slotSize) * 0.5f;
            angle += (side == HalfSide.First ? -1f : 1f) * offset;
        }

        return angle;
    }

    private bool Fits(int slot, WheelTile add, HalfSide side)
    {
        float per = 360f / wheel.slots.Length;
        float centerA = CenterAngle(slot, add, side);
        float widthA = per * add.slotSize;

        for (int j = 0; j < wheel.slots.Length; j++)
        {
            if (j == slot) continue; 

            WheelTile other = wheel.slots[j].tile;
            if (other == null) continue;

            float centerB = CenterAngle(j, other, wheel.slots[j].halfSide);
            float widthB = per * other.slotSize;
            float distance = Mathf.Abs(Mathf.DeltaAngle(centerA, centerB));

            if (distance < (widthA + widthB) * 0.5f - 0.01f) return false;
        }

        return true;
    }

    private bool TryFindPlacement(int slot, WheelTile add, out HalfSide side)
    {
        HalfSide current = wheel.slots[slot].halfSide;
        HalfSide other = current == HalfSide.First ? HalfSide.Second : HalfSide.First;

        side = current;
        if (Fits(slot, add, current)) return true;

        if (!Mathf.Approximately(add.slotSize, 1f) && Fits(slot, add, other))
        {
            side = other;
            return true;
        }

        return false;
    }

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


    private void PickSlot(int i)
    {
        selectedSlot = selectedSlot == i ? -1 : i;

        if (selectedSlot == i) ShowInfo(wheel.slots[i].tile, "En tu ruleta");
        else HideInfo();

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
        if (selectedSlot < 0 || selectedOffer < 0) return;

        WheelTile old = wheel.slots[selectedSlot].tile;
        WheelTile add = offers[selectedOffer];
        if (old == null || add == null) return;

        HalfSide side;
        if (!TryFindPlacement(selectedSlot, add, out side))
        {
            Say("No cabe: hay gajos al lado");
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

        int slot = selectedSlot;
        int offer = selectedOffer;

        wheel.SetTile(slot, add, side); 
        Say($"{old.tileName} → {add.tileName}");

        if (offerObjects[offer] != null) Destroy(offerObjects[offer]);
        offerObjects[offer] = null;
        offers[offer] = null;
        SetLabel(offer, "");

        selectedSlot = selectedOffer = -1;
        BuildSlot(slot);

        if (HUDController.instance != null) HUDController.instance.DisableInteractionText();
    }

    private void UpdateLift()
    {
        for (int i = 0; i < slotObjects.Length; i++)
            if (slotObjects[i] != null)
                slotObjects[i].transform.localPosition = i == selectedSlot ? Vector3.up * selectedLift : Vector3.zero;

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