using UnityEngine;

public class Chest : MonoBehaviour, IDamagable
{
    public UnityEngine.Events.UnityEvent onOpened;
    private bool opened;
    private Animator anim => GetComponentInChildren<Animator>();

    private Entity_VFX fx => GetComponent<Entity_VFX>();

    private void Awake()
    {
        // The lid animates, but the chest is scenery, never a physics obstacle.
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        var bounds = GetComponent<Collider2D>().bounds;
        var floor = Physics2D.Raycast(bounds.center, Vector2.down, bounds.extents.y + 1f, LayerMask.GetMask("Ground"));
        if (floor && floor.normal.y > .5f)
            transform.position += Vector3.up * (floor.point.y - bounds.min.y);
    }

    public bool TakeDamage(float damage, Transform damageDealer)
    {
        if (opened)
            return false;

        opened = true;
        GameAudio.Play("Chest");
        onOpened?.Invoke();
        anim.SetBool("chestOpen", true);
        fx.PlayOnDamageVFX();

        return true;
    }

}
