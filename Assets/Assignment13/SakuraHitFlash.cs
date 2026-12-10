using UnityEngine;

// The Shader Graph keeps sprite alpha and replaces only RGB with warm white.
// Swap two shared materials; no renderer.material or per-hit material allocation.
public sealed class SakuraHitFlash : MonoBehaviour
{
    SpriteRenderer sprite;
    Material original;
    Material flashMaterial;
    float until;
    bool flashing;
    void Awake() { sprite = GetComponent<SpriteRenderer>(); flashMaterial = Resources.Load<Material>("SakuraHitFlash"); }
    public void Play()
    {
        var material = flashMaterial;
        if (!sprite || !material) return;
        if (!flashing) original = sprite.sharedMaterial;
        flashing = true; sprite.sharedMaterial = material; until = Time.unscaledTime + .09f;
    }
    void Update() { if (flashing && Time.unscaledTime >= until) Restore(); }
    public void Restore() { if (flashing && sprite) sprite.sharedMaterial = original; flashing = false; }
    void OnDisable() { Restore(); }
}
