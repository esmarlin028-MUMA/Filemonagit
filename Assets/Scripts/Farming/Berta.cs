using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
[DisallowMultipleComponent]
public sealed class Berta : MonoBehaviour
{
    private const float Speed = .68f;
    private const float RoamRadius = 3f;
    private const float Reach = 1.65f;

    private readonly RaycastHit2D[] hit = new RaycastHit2D[1];
    private Rigidbody2D body;
    private BoxCollider2D feet, playerFeet;
    private SpriteRenderer view;
    private VisualCatalog art;
    private Vector2 home, target;
    private float pause = 1.5f;

    internal static Berta Spawn(Transform parent, Vector2 feet, BoxCollider2D playerFeet)
    {
        var cow = new GameObject("Berta");
        cow.transform.SetParent(parent, false);
        cow.transform.position = feet;
        var berta = cow.AddComponent<Berta>();
        berta.playerFeet = playerFeet;
        return berta;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        home = body.position;
        feet = GetComponent<BoxCollider2D>();
        feet.size = new Vector2(1.15f, .4f);
        feet.edgeRadius = .06f;
        view = GetComponent<SpriteRenderer>();
        art = VisualCatalog.LoadDefault();
        view.sprite = art.BertaFrame(0);
    }

    internal bool InReach(Vector2 position)
    {
        if (!isActiveAndEnabled) return false;
        Vector2 delta = position - body.position;
        if (delta.sqrMagnitude > Reach * Reach) return false;
        // Las vallas también separan a Filomena de Berta al interactuar.
        return feet.Raycast(delta.normalized, default(ContactFilter2D), hit, delta.magnitude) == 0 ||
               hit[0].collider == playerFeet;
    }

    internal void ClearRestoredFences(Collider2D[] overlaps)
    {
        // La partida guarda las cercas, pero Berta puede haber paseado hasta
        // una de ellas. El camino junto a casa siempre queda libre de bancales.
        bool Free(Vector2 point)
        {
            int count = Physics2D.OverlapBox(point, feet.size + Vector2.one * (2 * feet.edgeRadius),
                0, default(ContactFilter2D), overlaps);
            return count == 0 || count == 1 && overlaps[0] == feet;
        }
        if (Free(body.position)) return;
        for (int i = 0; i < 3; i++)
        {
            Vector2 candidate = home + Vector2.right * i;
            if (!Free(candidate)) continue;
            body.position = candidate;
            transform.position = candidate;
            pause = 1.5f;
            return;
        }
    }

    private void FixedUpdate()
    {
        if (CharacterMenu.BlocksGameplay) return;
        if (playerFeet && InReach(playerFeet.bounds.center))
        {
            Idle();
            return;
        }

        if (pause > 0f)
        {
            Idle();
            pause -= Time.fixedDeltaTime;
            if (pause <= 0f)
                target = home + Random.insideUnitCircle * RoamRadius;
            return;
        }

        // Barrer la huella completa antes de mover el cuerpo cinemático. Los
        // obstáculos y los cuatro límites de la campiña usan los mismos colliders.
        Vector2 delta = target - body.position;
        float step = Speed * Time.fixedDeltaTime;
        Vector2 direction = delta.normalized;
        if (delta.sqrMagnitude <= step * step ||
            body.Cast(direction, default(ContactFilter2D), hit, step + .04f) > 0)
        {
            pause = Random.Range(1.2f, 2.8f);
            Idle();
            return;
        }

        body.MovePosition(body.position + direction * step);
        if (Mathf.Abs(direction.x) > .1f) view.flipX = direction.x > 0;
        int phase = Mathf.FloorToInt(Time.fixedTime * 5f) % 4;
        view.sprite = art.BertaFrame(phase == 1 ? 2 : phase == 3 ? 3 : 0);
    }

    private void Idle() => view.sprite = art.BertaFrame(Time.fixedTime % 3.6f > 3.44f ? 1 : 0);

    private void LateUpdate() => view.sortingOrder = CountrysideMap.Depth(transform.position.y);
}
