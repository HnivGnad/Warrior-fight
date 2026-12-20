using UnityEngine;

public class Chest : MonoBehaviour, IDamagable
{
    public UnityEngine.Events.UnityEvent onOpened;
    private bool opened;
    private Animator anim => GetComponentInChildren<Animator>();
    private Rigidbody2D rb => GetComponent<Rigidbody2D>();
    private Entity_VFX fx => GetComponent<Entity_VFX>();

    [Header("OpenDetails")]
    [SerializeField] private Vector2 knockback = new Vector2(0, 2);

    public bool TakeDamage(float damage, Transform damageDealer)
    {
        if (opened)
            return false;

        opened = true;
        GameAudio.Play("Chest");
        onOpened?.Invoke();
        anim.SetBool("chestOpen", true);
        rb.linearVelocity = knockback;
        fx.PlayOnDamageVFX();

        return true;
    }

}
