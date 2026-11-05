using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HorrorHud : MonoBehaviour
{
    public Texture2D bloodTexture;
    private GhostChase chase;
    private Image darkness;
    private LetterBloodGraphic letters;
    private float elapsed;

    private void Start()
    {
        chase = GetComponent<GhostChase>();
        if (chase == null || chase.deathText == null || chase.deathText.canvas == null) return;
        Transform canvas = chase.deathText.canvas.transform;
        darkness = Layer("Death_Blackout", canvas, Vector2.zero, Vector2.one);
        darkness.color = Color.clear;
        chase.deathText.transform.SetAsLastSibling();
        ConfigureText(chase.deathText, new Vector2(0.1f, 0.43f), new Vector2(0.9f, 0.62f), 74f);
        if (chase.runWarningText != null)
            ConfigureText(chase.runWarningText, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.86f), 64f);
        darkness.gameObject.SetActive(false);

    }

    private static Image Layer(string name, Transform parent, Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image image = go.GetComponent<Image>(); image.raycastTarget = false;
        return image;
    }

    private static void ConfigureText(TMP_Text text, Vector2 min, Vector2 max, float maxSize)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 22f; text.fontSizeMax = maxSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    private void Update()
    {
        if (chase == null || !chase.HasCaughtPlayer || darkness == null) return;
        elapsed += Time.deltaTime;
        darkness.gameObject.SetActive(true);
        darkness.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed * 2.5f));
        if (letters == null)
        {
            GameObject go = new GameObject("Blood_From_Letters", typeof(RectTransform), typeof(CanvasRenderer), typeof(LetterBloodGraphic));
            go.transform.SetParent(chase.deathText.transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.pivot = chase.deathText.rectTransform.pivot;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            letters = go.GetComponent<LetterBloodGraphic>();
            letters.text = chase.deathText;
        }
    }

}
