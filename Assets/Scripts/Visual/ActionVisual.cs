using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ActionVisual : MonoBehaviour
{
    public enum GameAction { TirarRuleta, ResolverFrase, ElegirConsonante, ComprarVocal, UsarComodin, Plantarse }

    [SerializeField] private GameAction action;

    [SerializeField] private RoundManager roundManager;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private Shop shop;

    [SerializeField, Range(0.5f, 1f)] private float blockedScale = 0.85f;
    [SerializeField] private Color blockedTint = new Color(0.45f, 0.45f, 0.45f, 1f);
    [SerializeField] private Material blockedMaterial;
    [SerializeField] private float scaleSpeed = 2f;

    [SerializeField, Min(0)] private int comodinIndex = 0;
    [SerializeField] private bool comodinBeforeSpin = true;
    [SerializeField] private bool comodinWhileChoosing = false;

    private Vector3 originalScale;
    private Graphic[] graphics;
    private Color[] graphicColors;
    private Material[] graphicMaterials;
    private Renderer[] renderers;
    private Material[][] rendererMaterials;
    private MaterialPropertyBlock block;
    private bool? wasAvailable;

    private void Awake()
    {
        originalScale = transform.localScale;
        block = new MaterialPropertyBlock();

        graphics = GetComponentsInChildren<Graphic>(true);
        graphicColors = new Color[graphics.Length];
        graphicMaterials = new Material[graphics.Length];
        for (int i = 0; i < graphics.Length; i++)
        {
            graphicColors[i] = graphics[i].color;
            if (graphics[i] is Image || graphics[i] is RawImage) graphicMaterials[i] = graphics[i].material;
        }

        renderers = GetComponentsInChildren<Renderer>(true);
        rendererMaterials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
            rendererMaterials[i] = renderers[i].sharedMaterials;
    }

    private void LateUpdate()
    {
        if (roundManager.Context == null || roundManager.Board == null) return;

        bool available = IsAvailable();
        if (available != wasAvailable)
        {
            wasAvailable = available;
            Paint(available);
        }

        Vector3 target = available ? originalScale : originalScale * blockedScale;
        if (transform.localScale != target)
            transform.localScale = Vector3.MoveTowards(transform.localScale, target,
                originalScale.magnitude * scaleSpeed * Time.unscaledDeltaTime);
    }

    private bool IsAvailable()
    {
        if (shop != null && shop.IsOpen) return false;

        RoundManager.State state = roundManager.CurrentState;
        bool waiting = state == RoundManager.State.WaitingAction;
        bool choosing = state == RoundManager.State.ChoosingConsonant;

        switch (action)
        {
            case GameAction.TirarRuleta:
                return roundManager.CanSpin;
            case GameAction.ResolverFrase:
                return waiting && !roundManager.SolveLocked;
            case GameAction.ElegirConsonante:
                return choosing && !roundManager.IsBuyingVowel && roundManager.Board.HasHiddenConsonants;
            case GameAction.ComprarVocal:
                return roundManager.CanBuyVowel || (choosing && roundManager.IsBuyingVowel);
            case GameAction.UsarComodin:
                return inventory != null && inventory.Comodines.Count > comodinIndex
                    && ((waiting && comodinBeforeSpin) || (choosing && comodinWhileChoosing));
            case GameAction.Plantarse:
                return choosing && roundManager.InStreak;
            default:
                return true;
        }
    }

    private void Paint(bool available)
    {
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic g = graphics[i];
            if (g == null) continue;

            g.color = available ? graphicColors[i] : graphicColors[i] * blockedTint;

            if (blockedMaterial != null && (g is Image || g is RawImage))
                g.material = available ? graphicMaterials[i] : blockedMaterial;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r.GetComponent<TMP_Text>() != null) continue;

            if (blockedMaterial != null)
            {
                var materials = (Material[])rendererMaterials[i].Clone();
                if (!available)
                    for (int m = 0; m < materials.Length; m++) materials[m] = blockedMaterial;
                r.sharedMaterials = materials;
                continue;
            }

            Material original = r.sharedMaterial;
            if (available || original == null)
            {
                r.SetPropertyBlock(null);
                continue;
            }

            string property = original.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            if (!original.HasProperty(property)) continue;

            block.SetColor(property, original.GetColor(property) * blockedTint);
            r.SetPropertyBlock(block);
        }
    }
}
