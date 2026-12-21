using System;
using System.Collections;
using UnityEngine;

public class Entity : MonoBehaviour
{
    public event Action OnFlipped;

    public Animator anim { get; private set; }
    public Rigidbody2D rb { get; private set; }
    protected StateMachine stateMachine;


    private bool facingRight = true;
    public int facingDir { get; private set; } = 1;

    [Header("Collision detection")]
    [SerializeField] private float groundCheckDistance;
    [SerializeField] private float wallCheckDistance;
    [SerializeField] private Transform groundCheck;
    public bool groundDetect { get; private set; }
    public LayerMask whatIsGround;
    public bool wallDetect;
    public Vector2 wallJumpForce;
    public Transform primaryWallCheck;
    public Transform secondaryWallCheck;


    [Range(0, 1)]
    public float inAirMoveMutiplier = 0.7f;

    //Condition variable
    private bool isKnocked;
    protected bool IsKnocked => isKnocked;
    private Coroutine knockbackCo;

    protected virtual void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody2D>();

        stateMachine = new StateMachine();

    }
    protected virtual void Start() {
        
    }
    protected virtual void Update()
    {
        HandleCollisionDetect();
        stateMachine.UpdateActiveState();
    }
    public void CancelKnockback()
    {
        if (knockbackCo != null) StopCoroutine(knockbackCo);
        knockbackCo = null;
        isKnocked = false;
    }

    public virtual void ReciveKnockback(Vector2 knockback, float duration) {
        CancelKnockback();

        knockbackCo = StartCoroutine(KnockBackCo(knockback, duration));
    }

    private IEnumerator KnockBackCo(Vector2 knockback, float duration) {
        isKnocked = true;
        rb.linearVelocity = knockback;

        if (this is Enemy) yield return new WorldClock.Delay(duration);
        else yield return new WaitForSeconds(duration);

        rb.linearVelocity = Vector2.zero;
        isKnocked = false; 
    }
    public void SetVelocity(float xVelocity, float yVelocity, bool faceMovement = true)
    {
        if (isKnocked)
            return;

        rb.linearVelocity = new Vector2(xVelocity, yVelocity);
        if (faceMovement)
            HandleFlip(xVelocity);
    }
    public void HandleFlip(float xVelocity)
    {
        if (xVelocity > 0 && facingRight == false)
            Flip();
        else if (xVelocity < 0 && facingRight)
            Flip();
    }
    public void Flip()
    {
        transform.Rotate(0, 180, 0);
        facingRight = !facingRight;
        facingDir = facingDir * -1;

        OnFlipped?.Invoke();
    }
    public void CurrentStateAnimationTrigger()
    {
        stateMachine.currentState.AnimationTrigger();
    }
    public virtual void EntityDeath() {

    }

    private readonly RaycastHit2D[] probeHits = new RaycastHit2D[6];

    // Raycasts also see the underside of a one-way collider. Only its top supports the player.
    private bool Probe(Vector2 origin, Vector2 direction, float distance)
    {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(whatIsGround);
        filter.useTriggers = false;
        int count = Physics2D.Raycast(origin, direction, filter, probeHits, distance);
        for (int i = 0; i < count; i++)
        {
            var hit = probeHits[i];
            if (!hit.collider.usedByEffector)
                return true;
            if (direction.y < 0 && hit.fraction > 0 && hit.normal.y > .5f && rb.linearVelocity.y <= .05f)
                return true;
        }
        return false;
    }

    protected virtual bool HasGroundSupport()
    {
        return Probe(groundCheck.position, Vector2.down, groundCheckDistance);
    }

    private void HandleCollisionDetect()
    {
        groundDetect = HasGroundSupport();
        var forward = Vector2.right * facingDir;
        wallDetect = Probe(primaryWallCheck.position, forward, wallCheckDistance)
            && (secondaryWallCheck == null || Probe(secondaryWallCheck.position, forward, wallCheckDistance));
    }
    protected virtual void OnDrawGizmos()
    {
        Gizmos.DrawLine(groundCheck.position, groundCheck.position + new Vector3(0, -groundCheckDistance));
        if (secondaryWallCheck != null)
        {
            Gizmos.DrawLine(primaryWallCheck.position, primaryWallCheck.position + new Vector3(wallCheckDistance * facingDir, 0));
            Gizmos.DrawLine(secondaryWallCheck.position, secondaryWallCheck.position + new Vector3(wallCheckDistance * facingDir, 0));
        }
        else
        {
            Gizmos.DrawLine(primaryWallCheck.position, primaryWallCheck.position + new Vector3(wallCheckDistance * facingDir, 0));
        }
    }
}
