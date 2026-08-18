using UnityEngine;
using UnityEngine.UI;

public class ButtonPulseAnimation : MonoBehaviour
{
    [Header("设置")]
    public float maxSize = 1.1f;      // 最大大小
    public float minSize = 0.9f;       // 最小大小
    public float speed = 2f;           // 变化速度

    private RectTransform rect;
    private Vector3 originalScale;

    void Start()
    {
        rect = GetComponent<RectTransform>();
        originalScale = rect.localScale;
    }

    void Update()
    {
        // 使用正弦波让大小来回变化
        float scale = Mathf.Lerp(minSize, maxSize, (Mathf.Sin(Time.time * speed) + 1f) / 2f);
        rect.localScale = originalScale * scale;
    }
}