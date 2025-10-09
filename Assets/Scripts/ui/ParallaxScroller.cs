using UnityEngine;
using UnityEngine.UI;

public class ParallaxScroller : MonoBehaviour
{
    [System.Serializable]
    public class Layer
    {
        public RawImage image;      // ссылка на RawImage
        public Vector2 speed = new Vector2(0f, -0.02f);  // скорость смещения (x=по горизонтали, y=по вертикали)
        [Range(0.1f, 2f)] public float density = 1f;     // масштаб узора (меньше = крупнее тайл)
    }

    public Layer[] layers;
    public bool respectTimeScale = true;

    void Awake()
    {
        // применим плотность (меняем uvRect.size)
        foreach (var l in layers)
            if (l.image) l.image.uvRect = new Rect(0f, 0f, l.density, l.density);
    }

    void Update()
    {
        float dt = respectTimeScale ? Time.deltaTime : Time.unscaledDeltaTime;

        foreach (var l in layers)
        {
            if (!l.image) continue;

            var uv = l.image.uvRect;
            uv.x += l.speed.x * dt;
            uv.y += l.speed.y * dt;
            l.image.uvRect = uv;
        }
    }
}
