using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HorrorHud : MonoBehaviour
{
    public Texture2D bloodTexture;
    private GhostChase chase;
    private Image darkness, blood;
    private Sprite bloodSprite;
    private float elapsed;

    private void Start()
    {
        chase = GetComponent<GhostChase>();
        if (chase == null || chase.deathText == null || chase.deathText.canvas == null) return;
        Transform canvas = chase.deathText.canvas.transform;
        darkness = Layer("Death_Blackout", canvas, Vector2.zero, Vector2.one);
        darkness.color = Color.clear;
        blood = Layer("Death_BloodDrips", canvas, new Vector2(0.19f, 0.18f), new Vector2(0.81f, 0.47f));
        blood.color = Color.clear;
        if (bloodTexture != null)
        {
            bloodSprite = Sprite.Create(bloodTexture, new Rect(0, 0, bloodTexture.width, bloodTexture.height), new Vector2(0.5f, 1f));
            blood.sprite = bloodSprite;
        }
        chase.deathText.transform.SetAsLastSibling();
        ConfigureText(chase.deathText, new Vector2(0.1f, 0.43f), new Vector2(0.9f, 0.62f), 74f);
        if (chase.runWarningText != null)
            ConfigureText(chase.runWarningText, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.86f), 64f);
        darkness.gameObject.SetActive(false);
        blood.gameObject.SetActive(false);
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
        if (chase == null || !chase.DeathScreenReady || darkness == null) return;
        elapsed += Time.deltaTime;
        darkness.gameObject.SetActive(true);
        darkness.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed * 2.5f));
        if (bloodSprite == null) return;
        blood.gameObject.SetActive(true);
        blood.color = new Color(1f, 1f, 1f, Mathf.Clamp01(elapsed * 1.5f));
        blood.rectTransform.pivot = new Vector2(0.5f, 1f);
        blood.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(0.05f, 1f, Mathf.Clamp01(elapsed / 2.8f)), 1f);
    }

    private void OnDestroy()
    {
        if (bloodSprite != null) Destroy(bloodSprite);
    }
}
