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
    public bool LastWinningIsExtra { get; private set; }
    public WheelTile LastWinningTile { get; private set; }

    private float anglePerSlot => 360f / slotCount;

    private float currentAngle;
    private bool isSpinning;
    private GameObject[] tileObjects;
    private GameObject[] extraObjects;

    private WheelTile[] savedTiles;
    private HalfSide[] savedSides;
    private WheelTile[] savedExtras;
    private float aimStartAngle;

    // ---------- Helpers ----------

    public static bool IsHalf(WheelTile tile)
    {
        return tile != null && tile.slotSize <= 0.5f + 0.001f;
    }

    public static HalfSide Opposite(HalfSide side)
    {
        return side == HalfSide.First ? HalfSide.Second : HalfSide.First;
    }

    private static void NormalizeSlot(WheelSlot slot)
    {
        // El extra solo existe si ambas mitades caben en el hueco
        if (!IsHalf(slot.tile) || !IsHalf(slot.extraTile))
        {
            slot.extraTile = null;
        }
    }

    public float TileCenterAngle(int index, WheelTile tile, HalfSide side)
    {
        float angle = index * anglePerSlot;

        if (tile != null && !Mathf.Approximately(tile.slotSize, 1f))
        {
            float offset = (anglePerSlot - anglePerSlot * tile.slotSize) * 0.5f;
            angle += (side == HalfSide.First ? -1f : 1f) * offset;
        }

        return angle;
    }

    /// Ángulo central de una mitad concreta de un hueco (para dibujar huecos libres)
    public float HalfCenterAngle(int index, HalfSide side)
    {
        return index * anglePerSlot + (side == HalfSide.First ? -1f : 1f) * anglePerSlot * 0.25f;
    }

    public HalfSide GetSide(int index, bool extra)
    {
        HalfSide side = slots[index].halfSide;
        return extra ? Opposite(side) : side;
    }

    public WheelTile GetTile(int index, bool extra)
    {
        if (index < 0 || index >= slotCount)
        {
            return null;
        }

        return extra ? slots[index].extraTile : slots[index].tile;
    }

    private IEnumerable<WheelTile> AllTiles()
    {
        foreach (WheelSlot slot in slots)
        {
            if (slot.tile != null)
            {
                yield return slot.tile;
            }

            if (slot.extraTile != null)
            {
                yield return slot.extraTile;
            }
        }
    }

    // ---------- Colocación ----------

    private bool Overlaps(float center, float width, int j, WheelTile other, HalfSide side)
    {
        if (other == null)
        {
            return false;
        }

        float distance = Mathf.Abs(Mathf.DeltaAngle(center, TileCenterAngle(j, other, side)));

        return distance < (width + anglePerSlot * other.slotSize) * 0.5f - 0.01f;
    }

    /// ¿Cabe un arco (centro + ancho en grados) sin pisar ningún gajo?
    /// ignoreSlot/ignoreExtra permiten ignorar el gajo que se va a sustituir.
    public bool CanPlaceArc(float center, float width, int ignoreSlot = -1, bool ignoreExtra = false)
    {
        for (int j = 0; j < slotCount; j++)
        {
            WheelSlot s = slots[j];
            bool skipMain = j == ignoreSlot && !ignoreExtra;
            bool skipExtra = j == ignoreSlot && ignoreExtra;

            if (!skipMain && Overlaps(center, width, j, s.tile, s.halfSide))
            {
                return false;
            }

            if (!skipExtra && Overlaps(center, width, j, s.extraTile, Opposite(s.halfSide)))
            {
                return false;
            }
        }

        return true;
    }

    public bool CanPlace(WheelTile tile, int index, HalfSide side, int ignoreSlot = -1, bool ignoreExtra = false)
    {
        if (tile == null)
        {
            return false;
        }

        return CanPlaceArc(TileCenterAngle(index, tile, side), anglePerSlot * tile.slotSize, ignoreSlot, ignoreExtra);
    }

    // ---------- Ciclo de vida ----------

    private void OnValidate()
    {
        slotCount = Mathf.Max(1, slotCount);

        if (slots == null || slots.Length != slotCount)
        {
            var old = slots;
            slots = new WheelSlot[slotCount];

            for (int i = 0; i < slotCount; i++)
            {
                slots[i] = (old != null && i < old.Length && old[i] != null) ? old[i] : new WheelSlot();
            }
        }

        foreach (WheelSlot slot in slots)
        {
            NormalizeSlot(slot);
        }
    }

    private void Awake()
    {
        tileObjects = new GameObject[slotCount];
        extraObjects = new GameObject[slotCount];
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

    // ---------- Gajos visuales ----------

    private GameObject SpawnTile(int index, WheelTile tile, HalfSide side)
    {
        if (tile == null || tile.tileVisualPrefab == null)
        {
            return null;
        }

        float angle = TileCenterAngle(index, tile, side);
        GameObject obj = Instantiate(tile.tileVisualPrefab, wheelTransform);

        obj.transform.localPosition = new Vector3(0f, tileHeight, 0f);
        obj.transform.localRotation = Quaternion.Euler(0f, angle, 0f);

        Outline outline = obj.GetComponentInChildren<Outline>();

        if (outline != null)
        {
            outline.enabled = false;
        }

        return obj;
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
            tileObjects[index] = null;
        }

        if (extraObjects[index] != null)
        {
            Destroy(extraObjects[index]);
            extraObjects[index] = null;
        }

        WheelSlot slot = slots[index];

        if (slot == null)
        {
            return;
        }

        NormalizeSlot(slot);

        tileObjects[index] = SpawnTile(index, slot.tile, slot.halfSide);
        extraObjects[index] = SpawnTile(index, slot.extraTile, Opposite(slot.halfSide));
    }

    // ---------- Editar la ruleta ----------

    private void SaveSlot(int index)
    {
        if (savedTiles == null)
        {
            return;
        }

        savedTiles[index] = slots[index].tile;
        savedSides[index] = slots[index].halfSide;
        savedExtras[index] = slots[index].extraTile;
    }

    /// Coloca un gajo en un hueco y lado concretos. Si es de medio tamaño y la otra mitad
    /// ya tiene un gajo de medio tamaño, se queda en esa otra mitad sin quitar el que había.
    public void SetTile(int index, WheelTile tile, HalfSide side = HalfSide.First)
    {
        if (index < 0 || index >= slotCount)
        {
            return;
        }

        WheelSlot slot = slots[index];

        if (IsHalf(tile) && IsHalf(slot.tile) && slot.halfSide != side)
        {
            slot.extraTile = tile;
        }
        else
        {
            bool keepExtra = IsHalf(tile) && IsHalf(slot.tile) && slot.halfSide == side;

            slot.tile = tile;
            slot.halfSide = side;

            if (!keepExtra)
            {
                slot.extraTile = null;
            }
        }

        SaveSlot(index);
        RefreshSlot(index);
    }

    /// Fija el contenido completo de un hueco (principal, lado y extra)
    public void SetSlot(int index, WheelTile tile, HalfSide side, WheelTile extra = null)
    {
        if (index < 0 || index >= slotCount)
        {
            return;
        }

        WheelSlot slot = slots[index];
        slot.tile = tile;
        slot.halfSide = side;
        slot.extraTile = extra;
        NormalizeSlot(slot);

        SaveSlot(index);
        RefreshSlot(index);
    }

    /// Quita el gajo indicado (principal o extra) y coloca 'add' en su lugar.
    public void ReplaceTileAt(int index, bool extra, WheelTile add, HalfSide side)
    {
        if (index < 0 || index >= slotCount)
        {
            return;
        }

        WheelSlot slot = slots[index];

        if (extra)
        {
            slot.extraTile = null;
        }
        else if (slot.extraTile != null)
        {
            // El extra pasa a ser el principal
            slot.halfSide = Opposite(slot.halfSide);
            slot.tile = slot.extraTile;
            slot.extraTile = null;
        }
        else
        {
            slot.tile = null;
        }

        SetTile(index, add, side);
    }

    /// Busca sitio automáticamente: primero una mitad libre (si el gajo es de medio tamaño),
    /// luego un hueco vacío. Devuelve false si no cabe.
    public bool TryAddTile(WheelTile tile)
    {
        if (tile == null)
        {
            return false;
        }

        if (IsHalf(tile))
        {
            for (int i = 0; i < slotCount; i++)
            {
                WheelSlot slot = slots[i];

                if (IsHalf(slot.tile) && slot.extraTile == null)
                {
                    SetTile(i, tile, Opposite(slot.halfSide));
                    return true;
                }
            }
        }

        for (int i = 0; i < slotCount; i++)
        {
            if (slots[i].tile == null && CanPlace(tile, i, HalfSide.First))
            {
                SetTile(i, tile, HalfSide.First);
                return true;
            }
        }

        return false;
    }

    public void SaveLayout()
    {
        savedTiles = new WheelTile[slotCount];
        savedSides = new HalfSide[slotCount];
        savedExtras = new WheelTile[slotCount];

        for (int i = 0; i < slotCount; i++)
        {
            savedTiles[i] = slots[i].tile;
            savedSides[i] = slots[i].halfSide;
            savedExtras[i] = slots[i].extraTile;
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
                slots[i].halfSide == savedSides[i] &&
                slots[i].extraTile == savedExtras[i])
            {
                continue;
            }

            slots[i].tile = savedTiles[i];
            slots[i].halfSide = savedSides[i];
            slots[i].extraTile = savedExtras[i];
            RefreshSlot(i);
        }
    }

    public bool ReplaceRandomTile(WheelTile replacement)
    {
        if (replacement == null)
        {
            return false;
        }

        // x = índice del hueco, y = 0 gajo principal / 1 gajo extra
        var candidates = new List<Vector2Int>();

        for (int i = 0; i < slotCount; i++)
        {
            WheelTile main = slots[i].tile;
            WheelTile extra = slots[i].extraTile;

            if (main != null && main.type != replacement.type)
            {
                candidates.Add(new Vector2Int(i, 0));
            }

            if (extra != null && extra.type != replacement.type)
            {
                candidates.Add(new Vector2Int(i, 1));
            }
        }

        if (candidates.Count == 0)
        {
            return false;
        }

        Vector2Int pick = candidates[Random.Range(0, candidates.Count)];
        WheelSlot slot = slots[pick.x];

        if (pick.y == 1 && IsHalf(replacement))
        {
            slot.extraTile = replacement;
        }
        else if (pick.y == 0 && IsHalf(replacement) && slot.extraTile != null)
        {
            slot.tile = replacement;
        }
        else
        {
            // El reemplazo ocupa el hueco entero (o no hay otra mitad que conservar)
            slot.tile = replacement;
            slot.halfSide = HalfSide.First;
            slot.extraTile = null;
        }

        RefreshSlot(pick.x);

        return true;
    }

    // ---------- Consultas ----------

    public bool HasTileOfType(TileType type)
    {
        foreach (WheelTile tile in AllTiles())
        {
            if (tile.type == type)
            {
                return true;
            }
        }

        return false;
    }

    public int SumTopValues(int count)
    {
        var values = new List<int>();

        foreach (WheelTile tile in AllTiles())
        {
            if (tile.type == TileType.Value)
            {
                values.Add(tile.points * tile.multiplier);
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

    /// Compatible con el código antiguo: si se llama con el hueco ganador,
    /// sabe solo si el que ha salido era el gajo principal o el extra.
    public WheelTile GetNextTileNot(int fromIndex, TileType excluded)
    {
        bool fromExtra = fromIndex == LastWinningSlot && LastWinningIsExtra;
        return GetNextTileNot(fromIndex, fromExtra, excluded);
    }

    /// Siguiente gajo (en orden de posición en la ruleta) que no sea del tipo excluido.
    /// Dentro de un hueco, la mitad First va antes que la Second.
    public WheelTile GetNextTileNot(int fromIndex, bool fromExtra, TileType excluded)
    {
        if (fromIndex < 0 || fromIndex >= slotCount)
        {
            fromIndex = 0;
            fromExtra = false;
        }

        bool startMainFirst = slots[fromIndex].halfSide == HalfSide.First;
        int currentPos = (fromExtra == startMainFirst) ? 1 : 0;

        for (int k = 0; k <= slotCount; k++)
        {
            int s = (fromIndex + k) % slotCount;
            WheelSlot slot = slots[s];
            bool mainFirst = slot.halfSide == HalfSide.First;

            for (int pos = 0; pos < 2; pos++)
            {
                // Primera vuelta: solo lo que va después del gajo actual.
                // Última vuelta: hasta el propio gajo actual.
                if (k == 0 && pos <= currentPos) continue;
                if (k == slotCount && pos > currentPos) continue;

                bool isExtra = mainFirst ? pos == 1 : pos == 0;
                WheelTile tile = isExtra ? slot.extraTile : slot.tile;

                if (tile != null && tile.type != excluded)
                {
                    return tile;
                }
            }
        }

        return null;
    }

    // ---------- Apuntar y girar ----------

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

    private bool Hits(int index, WheelTile tile, HalfSide side, float local)
    {
        if (tile == null)
        {
            return false;
        }

        float halfWidth = anglePerSlot * tile.slotSize * 0.5f + 0.01f;

        return Mathf.Abs(Mathf.DeltaAngle(local, TileCenterAngle(index, tile, side))) <= halfWidth;
    }

    private WheelTile GetWinningTile()
    {
        float local = (360f - currentAngle % 360f) % 360f;

        LastWinningSlot = -1;
        LastWinningIsExtra = false;
        LastWinningTile = null;

        for (int i = 0; i < slotCount; i++)
        {
            WheelSlot slot = slots[i];

            if (Hits(i, slot.tile, slot.halfSide, local))
            {
                LastWinningSlot = i;
                LastWinningTile = slot.tile;
                return slot.tile;
            }

            if (Hits(i, slot.extraTile, Opposite(slot.halfSide), local))
            {
                LastWinningSlot = i;
                LastWinningIsExtra = true;
                LastWinningTile = slot.extraTile;
                return slot.extraTile;
            }
        }

        return null;
    }
}