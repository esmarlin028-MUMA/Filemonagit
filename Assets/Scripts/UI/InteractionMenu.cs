using UnityEngine;
using UnityEngine.InputSystem;

// Las estaciones comparten la pausa y el control de entrada. Un mismo Enter no
// puede abrir un menú y confirmar su primera opción, ni volver a abrirlo al salir.
public abstract class InteractionMenu : MonoBehaviour
{
    private static InteractionMenu active;
    private static int closedAt = -1;
    public static bool BlocksGameplay => active || Time.frameCount == closedAt;
    public bool IsOpen => active == this;

    private protected MenuCanvas ui;
    protected PlayerInventory bag;
    protected HouseKitchen Kitchen => bag.Kitchen;
    protected InputAction interact;
    private InputAction move, menu;
    private Vector2Int held;
    private int openedAt;
    private float previousSpeed;

    protected bool TryOpen()
    {
        if (!isActiveAndEnabled || CharacterMenu.BlocksGameplay) return false;
        if (ui == null)
        {
            bag = GetComponent<PlayerInventory>();
            ui = new MenuCanvas(transform);
            interact = InputSystem.actions["Player/Interact"];
            move = InputSystem.actions["Player/Move"];
            menu = InputSystem.actions["Player/Menu"];
        }
        active = this;
        held = Direction();
        openedAt = Time.frameCount;
        previousSpeed = Time.timeScale;
        Time.timeScale = 0;
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        return true;
    }

    public void Close()
    {
        if (!IsOpen) return;
        active = null;
        closedAt = Time.frameCount;
        Time.timeScale = previousSpeed;
        ui.Begin(false);
        ui.End();
        OnClosed();
    }

    protected virtual void OnClosed() { }
    protected void OnDisable() => Close();
    protected void OnDestroy() => ui?.Dispose();

    private Vector2Int Direction()
    {
        Vector2 value = move.ReadValue<Vector2>();
        return new Vector2Int(Mathf.RoundToInt(value.x), -Mathf.RoundToInt(value.y));
    }

    protected void Update()
    {
        if (!IsOpen || Time.frameCount == openedAt) return;
        var keys = Keyboard.current;
        if (menu.WasPressedThisFrame() || keys?.escapeKey.wasPressedThisFrame == true ||
            keys?.backspaceKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true)
        {
            Close();
            return;
        }
        Vector2Int direction = Direction();
        Vector2Int step = direction == held ? Vector2Int.zero : direction;
        held = direction;
        HandleInput(step, Pointer.current);
    }

    protected abstract void HandleInput(Vector2Int step, Pointer pointer);
}
