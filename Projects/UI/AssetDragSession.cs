using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// Transfers an asset entry from a selectable view to a compatible reference field.
/// </summary>
public sealed class AssetDragSession
{
    private AssetView? _owner;
    private ControlPointer _pointer;
    private int _index;
    private Vector2 _position;
    /// <summary>
    /// Gets the active asset payload, or null when no gesture is active.
    /// </summary>
    public AssetItem? Payload { get; private set; }

    internal void Begin(AssetView owner, int index, AssetItem asset, ControlPointer pointer, Vector2 position)
    {
        Cancel();
        if (owner.Workspace is not Workspace workspace || !owner.IsCurrentAsset(index, asset) ||
            workspace.GetCapturedControl(pointer) is not Control capture ||
            (!ReferenceEquals(capture, owner) && owner.ItemsPresenter?.IndexFromContainer(capture) != index))
            return;
        workspace.ReleasePointer(capture, pointer);
        owner.CancelInteraction();
        if (!owner.IsCurrentAsset(index, asset) || !owner.IsAvailable(true) || !workspace.IsInActiveScope(owner))
            return;
        _owner = owner;
        _index = index;
        Payload = asset;
        _pointer = pointer;
        _position = position;
    }

    /// <summary>
    /// Cancels the gesture without dispatching a drop.
    /// </summary>
    public void Cancel()
    {
        _owner = null;
        Payload = null;
    }

    internal void Update(Workspace workspace)
    {
        if (Payload is AssetItem asset && !IsCurrent(workspace, asset))
            Cancel();
    }

    /// <summary>Checks the owner, active input scope and original source entry.</summary>
    /// <param name="workspace">The workspace hosting the gesture.</param>
    /// <param name="asset">The original asset payload.</param>
    /// <returns>Whether the gesture is still valid.</returns>
    private bool IsCurrent(Workspace workspace, AssetItem asset) => _owner is AssetView owner &&
        owner.Workspace == workspace && owner.IsAvailable(true) && workspace.IsInActiveScope(owner) && owner.IsCurrentAsset(_index, asset);

    internal bool Handle(Workspace workspace, ControlInputEvent input)
    {
        if (Payload is not AssetItem asset)
            return false;
        if (!IsCurrent(workspace, asset))
        {
            Cancel();
            return true;
        }

        if (input.Type == ControlInputEventType.PointerDown && input.Button == MouseButton.Right)
        {
            Cancel();
            return true;
        }

        if (input.Type == ControlInputEventType.Deactivate)
        {
            Cancel();
            return false;
        }

        if (input.Type == ControlInputEventType.KeyDown && input.Key == Keys.Escape)
        {
            Cancel();
            return true;
        }

        if (input.Type is ControlInputEventType.PointerMove or ControlInputEventType.PointerUp or ControlInputEventType.PointerCancel)
        {
            if (input.Pointer != _pointer)
                return true;
            _position = input.Position;
            if (input.Type == ControlInputEventType.PointerCancel)
                Cancel();
            else if (input.Type == ControlInputEventType.PointerUp)
            {
                Cancel();
                if (input.Button == MouseButton.Left)
                    workspace.DropAsset(asset, input.Position);
            }
        }

        return true;
    }

    internal void Draw(ControlDrawContext context, Size2 size)
    {
        if (Payload is not AssetItem asset)
            return;
        var bounds = new Bounds2(0, 0, size.Width, size.Height);
        context.SetControl(bounds, bounds, 1);
        var at = _position + new Vector2(16, 16);
        context.FillRectangle(new Bounds2(at.X, at.Y, 220, 32), new Color(20, 28, 40));
        context.DrawText(_owner?.GetFont(context) ?? context.DefaultFont, asset.Name, at + new Vector2(6, 4), Color.White);
    }
}
