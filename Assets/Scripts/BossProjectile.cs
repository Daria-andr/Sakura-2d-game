using UnityEngine;
// Pooled boss projectile (Assignment 14-15, part B): returned to SakuraPool instead of Destroy().
public class BossProjectile : MonoBehaviour
{
    public float speed; public float lifetime;
    public int damage;
    public Sprite[] flightFrames;
    public float animationFps=12f;
    Vector2 direction=Vector2.left;
    bool used;
    SpriteRenderer visual;
    float age;
    readonly RaycastHit2D[] hits=new RaycastHit2D[8];
    void Awake() {
        LevelBalance.Apply(this);visual=GetComponent<SpriteRenderer>();}
    void OnEnable() {used=false;age=0f;direction=Vector2.left;CancelInvoke();Invoke(nameof(Expire),lifetime);}
    void OnDisable() {CancelInvoke();}
    void Expire() {SakuraPool.Release(gameObject);}
    public void SetDirection(int value) {SetVelocityDirection(value<0?Vector2.left:Vector2.right);}
    public void AimAt(Vector2 point) {SetVelocityDirection(point-(Vector2)transform.position);}
    void SetVelocityDirection(Vector2 value)
    {
        direction=value.sqrMagnitude>0.0001f?value.normalized:Vector2.right;
        transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
        if(visual!=null) visual.flipX=false;
    }
    void FixedUpdate()
    {
        if(used) return;
        float distance=Mathf.Max(0,speed)*Time.fixedDeltaTime;
        int count=Physics2D.CircleCast(transform.position,0.1f,direction,new ContactFilter2D().NoFilter(),hits,distance);
        for(int i=0;i<count;i++) { Hit(hits[i].collider); if(used) return; }
        transform.position+=(Vector3)(direction*distance);
    }
    void Update()
    {
        age+=Time.deltaTime;
        if(visual!=null && flightFrames!=null && flightFrames.Length>0)
            visual.sprite=flightFrames[(int)(age*Mathf.Max(1,animationFps))%flightFrames.Length];
    }
    void OnTriggerEnter2D(Collider2D other) {Hit(other);}
    void OnCollisionEnter2D(Collision2D other) {Hit(other.collider);}
    void Hit(Collider2D other)
    {
        if(used || other==null || other.transform.IsChildOf(transform) || other.GetComponentInParent<BossController>()!=null) return;
        var player=other.GetComponentInParent<PlayerHealth>();
        if(player!=null) {used=true;player.TakeDamage(damage);SakuraPool.Release(gameObject);}
        else if(!other.isTrigger && other.CompareTag("Ground")) {used=true;SakuraPool.Release(gameObject);}
    }
}
