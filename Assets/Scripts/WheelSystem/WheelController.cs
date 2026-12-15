using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class WheelController : MonoBehaviour
{
    [SerializeField] private Transform wheelTransform;
    [SerializeField] private GameObject pinPrefab;
    public WheelFlapper flapper;

    [Header("Ruleta")]
    [SerializeField] private int slotCount = 24;
    [SerializeField] private float tileHeight = 0.05f;

    [Header("Clavijas")]
    [SerializeField] private float pinRadius = 1f;
    [SerializeField] private float pinHeight = 0.1f;
    [SerializeField] private Vector3 pinScale = Vector3.one;
    [SerializeField] private Vector3 pinPositionOffset = Vector3.zero;
    [SerializeField] private Vector3 pinRotationOffset = Vector3.zero;

    [Header("Giro")]
    [SerializeField] private AnimationCurve spinCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float spinDuration = 4f;
    [SerializeField] private int minFullRotations = 5;
    [SerializeField] private float maxPullAngle = 60f;

    [Header("Huecos")]
    public WheelSlot[] slots;

    [Header("Eventos")]
    public UnityEvent<WheelTile> OnSpinFinished;
    public UnityEvent OnPinPassed;

    public bool IsSpinning => isSpinning;
    public int LastWinningSlot { get; private set; } = -1;

    private float anglePerSlot;
    private float currentAngle;
    private bool isSpinning;
    private GameObject[] tileObjects;

    private WheelTile[] savedTiles;
    private HalfSide[] savedSides;
    private float aimStartAngle;

    private void OnValidate()
    {
        slotCount = Mathf.Max(1, slotCount);
        if (slots == null || slots.Length != slotCount)
        {
            var old = slots;
            slots = new WheelSlot[slotCount];
            for (int i = 0; i < slotCount; i++)
                slots[i] = (old != null && i < old.Length && old[i] != null) ? old[i] : new WheelSlot();
        }
    }

    private void Awake()
    {
        anglePerSlot = 360f / slotCount;
        tileObjects = new GameObject[slotCount];
    }

    private void Start()
    {
        if (flapper != null)
        {
            flapper.ConfigurePins(slotCount);
        }

        SpawnPins();

        for (int i = 0; i < slotCount; i++)
        {
            RefreshSlot(i);
        }

        SaveLayout();
    }

    private void SpawnPins()
    {
        if (pinPrefab == null)
        {
            return;
        }

        for (int i = 0; i < slotCount; i++)
        {
            float angle = (i * anglePerSlot + anglePerSlot / 2f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Sin(angle) * pinRadius, pinHeight, Mathf.Cos(angle) * pinRadius)
                          + pinPositionOffset;

            GameObject pin = Instantiate(pinPrefab, wheelTransform);
            pin.transform.localPosition = pos;
            pin.transform.localRotation = Quaternion.Euler(pinRotationOffset);
            pin.transform.localScale = pinScale;
        }
    }

    private float SlotCenterAngle(int i)
    {
        float angle = i * anglePerSlot;
        WheelTile tile = slots[i].tile;

        if (tile != null && !Mathf.Approximately(tile.slotSize, 1f))
        {
            float offset = (anglePerSlot - anglePerSlot * tile.slotSize) * 0.5f;
            angle += (slots[i].halfSide == HalfSide.First ? -1f : 1f) * offset;
        }

        return angle;
    }

    public void RefreshSlot(int index)
    {
        if (index < 0 || index >= slotCount)
        {
            return;
        }

        if (tileObjects[index] != null)
        {
            Destroy(tileObjects[index]);
        }

        WheelSlot slot = slots[index];

        if (slot == null ||
            slot.tile == null ||
            slot.tile.tileVisualPrefab == null)
        {
            return;
        }

        float angle = SlotCenterAngle(index);
        GameObject obj = Instantiate(slot.tile.tileVisualPrefab, wheelTransform);

        obj.transform.localPosition = new Vector3(0f, tileHeight, 0f);
        obj.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        tileObjects[index] = obj;
        Outline outline = obj.GetComponentInChildren<Outline>();
        if (outline != null) outline.enabled = false;
    }

    public void SetTile(int index, WheelTile tile, HalfSide side = HalfSide.First)
    {
        if (index < 0 || index >= slotCount)
        {
            return;
        }

        slots[index].tile = tile;
        slots[index].halfSide = side;

        if (savedTiles != null)
        {
            savedTiles[index] = tile;
            savedSides[index] = side;
        }

        RefreshSlot(index);
    }

    public void SaveLayout()
    {
        savedTiles = new WheelTile[slotCount];
        savedSides = new HalfSide[slotCount];

        for (int i = 0; i < slotCount; i++)
        {
            savedTiles[i] = slots[i].tile;
            savedSides[i] = slots[i].halfSide;
        }
    }

    public void RestoreLayout()
    {
        if (savedTiles == null)
        {
            return;
        }

        for (int i = 0; i < slotCount; i++)
        {
            if (slots[i].tile == savedTiles[i] &&
                slots[i].halfSide == savedSides[i])
            {
                continue;
            }

            slots[i].tile = savedTiles[i];
            slots[i].halfSide = savedSides[i];
            RefreshSlot(i);
        }
    }

    public bool ReplaceRandomTile(WheelTile replacement)
    {


        if (replacement == null)
        {
            return false;
        }

        var candidates = new List<int>();

        for (int i = 0; i < slotCount; i++)
        {
            WheelTile tile = slots[i].tile;

            if (tile != null && tile.type != replacement.type)
            {
                candidates.Add(i);
            }
        }

        if (candidates.Count == 0)
        {
            return false;
        }

        int index = candidates[Random.Range(0, candidates.Count)];
        slots[index].tile = replacement;
        slots[index].halfSide = HalfSide.First;
        RefreshSlot(index);

        return true;
    }

    public bool HasTileOfType(TileType type)
    {
        foreach (WheelSlot slot in slots)
        {
            if (slot.tile != null && slot.tile.type == type)
            {
                return true;
            }
        }

        return false;
    }

    public int SumTopValues(int count)
    {
        var values = new List<int>();

        foreach (WheelSlot slot in slots)
        {
            if (slot.tile != null && slot.tile.type == TileType.Value)
            {
                values.Add(slot.tile.points * slot.tile.multiplier);
            }
        }

        values.Sort((a, b) => b.CompareTo(a));

        int sum = 0;

        for (int i = 0; i < Mathf.Min(count, values.Count); i++)
        {
            sum += values[i];
        }

        return sum;
    }

    public WheelTile GetNextTileNot(int fromIndex, TileType excluded)
    {
        for (int k = 1; k <= slotCount; k++)
        {
            WheelTile tile = slots[(fromIndex + k) % slotCount].tile;

            if (tile != null && tile.type != excluded)
            {
                return tile;
            }
        }

        return null;
    }

    public void BeginAim()
    {
        aimStartAngle = currentAngle;
    }

    public void SetPull(float pull01)
    {
        currentAngle = aimStartAngle - Mathf.Clamp01(pull01) * maxPullAngle;
        wheelTransform.localEulerAngles = new Vector3(0f, currentAngle, 0f);
    }

    public void SpinWheel()
    {
        SpinWheelWithPower(1f);
    }

    public void SpinWheelWithPower(float power)
    {
        if (isSpinning)
        {
            return;
        }

        StartCoroutine(SpinRoutine(Mathf.Clamp01(power)));
    }

    private IEnumerator SpinRoutine(float power)
    {
        isSpinning = true;

        float duration = spinDuration * Mathf.Lerp(0.4f, 1f, power);
        float rotations = Mathf.Max(0.5f, minFullRotations * power);
        float startAngle = currentAngle;
        float targetAngle = startAngle + 360f * rotations + Random.Range(0f, 360f);
        int lastPin = PinIndex(startAngle);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float weak = 1f - (1f - t) * (1f - t);
            float curveValue = Mathf.Lerp(weak, spinCurve.Evaluate(t), power);

            currentAngle = Mathf.Lerp(startAngle, targetAngle, curveValue);
            wheelTransform.localEulerAngles = new Vector3(0f, currentAngle, 0f);

            if (flapper != null)
            {
                flapper.SimulateStep(currentAngle, t);
            }

            int pin = PinIndex(currentAngle);

            if (pin != lastPin)
            {
                lastPin = pin;
                OnPinPassed?.Invoke();
            }

            yield return null;
        }

        currentAngle = targetAngle % 360f;
        wheelTransform.localEulerAngles = new Vector3(0f, currentAngle, 0f);
        isSpinning = false;

        WheelTile result = GetWinningTile();
        Debug.Log(result != null ? $"Resultado: {result.tileName}" : "Resultado: hueco vacío");
        OnSpinFinished?.Invoke(result);
    }

    private int PinIndex(float angle)
    {
        return Mathf.FloorToInt((angle + anglePerSlot / 2f) / anglePerSlot);
    }

    private WheelTile GetWinningTile()
    {
        float local = (360f - currentAngle % 360f) % 360f;
        LastWinningSlot = -1;

        for (int i = 0; i < slotCount; i++)
        {
            WheelTile tile = slots[i].tile;

            if (tile == null)
            {
                continue;
            }

            float halfWidth = anglePerSlot * tile.slotSize * 0.5f + 0.01f;

            if (Mathf.Abs(Mathf.DeltaAngle(local, SlotCenterAngle(i))) <= halfWidth)
            {
                LastWinningSlot = i;
                return tile;
            }
        }

        return null;
    }
}