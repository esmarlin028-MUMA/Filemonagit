using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
[DisallowMultipleComponent]
public sealed class PlayerController2D : MonoBehaviour
{
    private const int CellSize = 320;
    private const int FramesPerDirection = 4;
    private const float SpritePixelsPerUnit = 150f;

    private enum Direction { Down, Up, Left, Right }

    [SerializeField, Min(0f)] private float moveSpeed = 5f;
    [SerializeField, Min(1f)] private float walkFramesPerSecond = 8f;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private InputAction moveAction;
    private Sprite[,] walkFrames;
    private Direction facing = Direction.Down;
    private float walkFrame;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        body.gravityScale = 0f;
        body.freezeRotation = true;

        // Unity enables project-wide actions and manages their lifetime.
        moveAction = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
        LoadWalkFrames();
    }

    private void Start()
    {
        if (!TryGetComponent<CharacterMenu>(out _))
            gameObject.AddComponent<CharacterMenu>();
    }

    private void Update()
    {
        if (walkFrames == null || CharacterMenu.BlocksGameplay)
            return;

        Vector2 input = moveAction.ReadValue<Vector2>();
        if (input.sqrMagnitude < 0.0001f)
        {
            walkFrame = 0f;
            spriteRenderer.sprite = walkFrames[(int)facing, 0];
            return;
        }

        Direction nextFacing = Mathf.Abs(input.x) > Mathf.Abs(input.y)
            ? (input.x < 0f ? Direction.Left : Direction.Right)
            : (input.y < 0f ? Direction.Down : Direction.Up);

        if (nextFacing != facing)
        {
            facing = nextFacing;
            walkFrame = 0f;
        }

        walkFrame = (walkFrame + Time.deltaTime * walkFramesPerSecond *
            Mathf.Clamp01(input.magnitude)) % FramesPerDirection;
        spriteRenderer.sprite = walkFrames[(int)facing, Mathf.FloorToInt(walkFrame)];
    }

    private void FixedUpdate()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        body.linearVelocity = CharacterMenu.BlocksGameplay ? Vector2.zero :
            Vector2.ClampMagnitude(input, 1f) * moveSpeed;
    }

    private void OnDisable()
    {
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
