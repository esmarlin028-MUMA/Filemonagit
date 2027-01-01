using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)] // Tras el menú y antes de las interacciones de la mochila.
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
[DisallowMultipleComponent]
public sealed class PlayerController2D : MonoBehaviour
{
    private const int CellSize = 320;
    private const int FramesPerDirection = 4;
    private const float SpritePixelsPerUnit = 150f;
    private const float VaultDuration = .36f, VaultCooldown = .35f, VaultHeight = .9f;

    private enum Direction { Down, Up, Left, Right }

    [SerializeField, Min(0f)] private float moveSpeed = 5f;
    [SerializeField, Min(1f)] private float walkFramesPerSecond = 8f;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private InputAction moveAction, jumpAction;
    private Sprite[,] walkFrames;
    private Direction facing = Direction.Down;
    private float walkFrame;

    private CountrysideMap map;
    private GameManager game;
    private BoxCollider2D feet;
    private Collider2D rail;
    private SpriteRenderer airborne;
    private readonly RaycastHit2D[] pathHits = new RaycastHit2D[2];
    private readonly Collider2D[] overlaps = new Collider2D[2];
    private Vector2 takeoff, landing;
    private float vaultTime, nextVault;

    internal bool IsVaulting { get; private set; }
    internal Vector2Int FacingStep => facing switch
    {
        Direction.Up => Vector2Int.up,
        Direction.Left => Vector2Int.left,
        Direction.Right => Vector2Int.right,
        _ => Vector2Int.down
    };

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        body.gravityScale = 0f;
        body.freezeRotation = true;

        // Unity enables project-wide actions and manages their lifetime.
        moveAction = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
        jumpAction = InputSystem.actions.FindAction("Player/Jump", throwIfNotFound: true);
        LoadWalkFrames();
    }

    private void Start()
    {
        map = FindFirstObjectByType<CountrysideMap>();
        feet = GetComponent<BoxCollider2D>();
        if (!TryGetComponent<CharacterMenu>(out _))
            gameObject.AddComponent<CharacterMenu>();
        game = FindFirstObjectByType<GameManager>();
    }

    private void Update()
    {
        if (walkFrames == null || CharacterMenu.BlocksGameplay || IsVaulting || (game && game.HasEnded))
            return;

        Vector2 input = moveAction.ReadValue<Vector2>();
        bool moving = input.sqrMagnitude >= 0.0001f;
        if (moving)
        {
            Direction nextFacing = Mathf.Abs(input.x) > Mathf.Abs(input.y)
                ? (input.x < 0f ? Direction.Left : Direction.Right)
                : (input.y < 0f ? Direction.Down : Direction.Up);
            if (nextFacing != facing) walkFrame = 0f;
            facing = nextFacing;
        }

        if (jumpAction.WasPressedThisFrame() && TryStartVault()) return;

        walkFrame = moving ? (walkFrame + Time.deltaTime * walkFramesPerSecond *
            Mathf.Clamp01(input.magnitude)) % FramesPerDirection : 0f;
        spriteRenderer.sprite = walkFrames[(int)facing, Mathf.FloorToInt(walkFrame)];
    }

    private void FixedUpdate()
    {
        if (IsVaulting)
        {
            AdvanceVault();
            return;
        }
        Vector2 input = moveAction.ReadValue<Vector2>();
        body.linearVelocity = CharacterMenu.BlocksGameplay || (game && game.HasEnded) ? Vector2.zero :
            Vector2.ClampMagnitude(input, 1f) * moveSpeed;
    }

    private bool TryStartVault()
    {
        if (!map || map.InsideHouse || !feet || !feet.isActiveAndEnabled || Time.time < nextVault)
            return false;

        takeoff = body.position + feet.offset;
        if (!map.TryVault(takeoff, FacingStep, out var fence, out landing) ||
            !ClearRoute(fence) || Physics2D.GetIgnoreCollision(feet, fence)) return false;

        // El arco sólo eleva el dibujo. Los pies siguen la trayectoria sobre el suelo.
        if (!airborne)
        {
            airborne = new GameObject("Salto").AddComponent<SpriteRenderer>();
            airborne.transform.SetParent(transform, false);
            airborne.sharedMaterial = spriteRenderer.sharedMaterial;
            airborne.sortingLayerID = spriteRenderer.sortingLayerID;
        }
        airborne.sortingOrder = CountrysideMap.Depth(Mathf.Min(takeoff.y, landing.y)) + 1;
        airborne.transform.localPosition = Vector3.zero;
        airborne.sprite = walkFrames[(int)facing, 1];
        airborne.enabled = true;
        spriteRenderer.enabled = false;
        body.linearVelocity = Vector2.zero;
        rail = fence;
        Physics2D.IgnoreCollision(feet, rail, true);
        IsVaulting = true;
        vaultTime = walkFrame = 0;
        return true;
    }

    private bool CanStand(Vector2 center)
    {
        Vector2 size = feet.size + Vector2.one * (2 * feet.edgeRadius);
        if (!map.ContainsPlayer(center - feet.offset - size * .5f) ||
            !map.ContainsPlayer(center - feet.offset + size * .5f)) return false;
        int count = Physics2D.OverlapBox(center, size, 0f, default(ContactFilter2D), overlaps);
        return count == 0 || count == 1 && overlaps[0] == feet;
    }

    private bool ClearRoute(Collider2D fence)
    {
        // El destino debe estar libre incluso de la valla que se va a saltar.
        if (!CanStand(landing)) return false;
        Vector2 delta = landing - (body.position + feet.offset);
        if (delta.sqrMagnitude < .000001f) return true;
        int count = feet.Cast(delta.normalized, default(ContactFilter2D), pathHits, delta.magnitude);
        return count == 0 || count == 1 && pathHits[0].collider == fence;
    }

    private void AdvanceVault()
    {
        // Comprobar de nuevo por si Berta se ha cruzado desde el último paso físico.
        if (!map || !rail || !rail.isActiveAndEnabled || !feet || !feet.isActiveAndEnabled ||
            !ClearRoute(rail))
        {
            FinishVault(false);
            return;
        }
        if (vaultTime >= VaultDuration)
        {
            // MovePosition se resuelve al simular el paso anterior.
            FinishVault((body.position + feet.offset - landing).sqrMagnitude < .0001f);
            return;
        }
        vaultTime = Mathf.Min(vaultTime + Time.fixedDeltaTime, VaultDuration);
        float t = vaultTime / VaultDuration;
        body.MovePosition(Vector2.Lerp(takeoff, landing, t) - feet.offset);
        airborne.transform.localPosition = Vector3.up * (4 * VaultHeight * t * (1 - t));
        airborne.sprite = walkFrames[(int)facing, t < .5f ? 1 : 3];
    }

    private void FinishVault(bool landed)
    {
        if (feet && rail && feet.isActiveAndEnabled && rail.isActiveAndEnabled)
            Physics2D.IgnoreCollision(feet, rail, false);
        rail = null;
        IsVaulting = false;
        nextVault = Time.time + VaultCooldown;
        airborne.enabled = false;
        spriteRenderer.enabled = true;
        spriteRenderer.sprite = walkFrames[(int)facing, 0];
        body.linearVelocity = Vector2.zero;
        if (landed || !feet) return;

        body.position = takeoff - feet.offset;
        transform.position = body.position;
        // SnapCamera ya sabe buscar la casilla libre más cercana al cargar una partida.
        if (map && map.isActiveAndEnabled && feet.isActiveAndEnabled && !CanStand(takeoff))
            map.SnapCamera();
    }

    private void OnDisable()
    {
        if (IsVaulting) FinishVault(false);
        if (body != null)
            body.linearVelocity = Vector2.zero;
        if (walkFrames != null)
        {
            walkFrame = 0f;
            spriteRenderer.sprite = walkFrames[(int)facing, 0];
        }
    }

    private void OnDestroy()
    {
        if (airborne) Destroy(airborne.gameObject);
        if (walkFrames == null)
            return;

        for (int row = 0; row < 4; row++)
        {
            Destroy(walkFrames[row, 0]);
            Destroy(walkFrames[row, 1]);
            Destroy(walkFrames[row, 3]);
        }
    }

    private void LoadWalkFrames()
    {
        Texture2D sheet = Resources.Load<Texture2D>("Filomena_Walk");
        if (sheet == null)
        {
            Sprite importedSprite = Resources.Load<Sprite>("Filomena_Walk");
            if (importedSprite != null)
                sheet = importedSprite.texture;
        }

        if (sheet == null || sheet.width != CellSize * 4 || sheet.height != CellSize * 4)
        {
            Debug.LogError("No se pudo cargar la hoja Filomena_Walk de 4 x 4 fotogramas.", this);
            return;
        }

        sheet.filterMode = FilterMode.Point;
        sheet.wrapMode = TextureWrapMode.Clamp;
        walkFrames = new Sprite[4, FramesPerDirection];

        for (int row = 0; row < 4; row++)
        {
            walkFrames[row, 0] = CreateFrame(sheet, row, 0);
            walkFrames[row, 1] = CreateFrame(sheet, row, 1);
            walkFrames[row, 2] = walkFrames[row, 0];
            walkFrames[row, 3] = CreateFrame(sheet, row, 3);
        }

        spriteRenderer.sprite = walkFrames[(int)facing, 0];
    }

    private static Sprite CreateFrame(Texture2D sheet, int row, int column)
    {
        // Texture coordinates start at the bottom, while the sheet's first row is at the top.
        var rect = new Rect(column * CellSize, (3 - row) * CellSize, CellSize, CellSize);
        return Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), SpritePixelsPerUnit,
            0, SpriteMeshType.FullRect, Vector4.zero, false);
    }
}
