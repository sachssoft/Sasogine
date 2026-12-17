namespace Sachssoft.Engine.Controls;

public abstract partial class ContainerControl
{
    /// <summary>
    /// Gets the committed child controls in insertion order.
    /// </summary>
    /// <remarks>
    /// Logical ownership reservations take effect immediately, even when changes
    /// to the committed collection are deferred.
    /// </remarks>
    public ControlCollection Children => _view;

    /// <summary>
    /// Gets the committed child controls in drawing order.
    /// </summary>
    /// <remarks>
    /// The cached array is rebuilt when its ordering is invalidated.
    /// Children that compare equal retain their committed insertion order.
    /// </remarks>
    internal Control[] OrderedChildren
    {
        get
        {
            if (!_orderDirty)
                return _ordered;

            if (_ordered.Length != _children.Count)
                _ordered = new Control[_children.Count];

            _children.CopyTo(_ordered);

            for (int i = 1; i < _ordered.Length; i++)
            {
                var item = _ordered[i];
                int j = i - 1;

                while (j >= 0 && CompareChildOrder(_ordered[j], item) > 0)
                {
                    _ordered[j + 1] = _ordered[j];
                    j--;
                }

                _ordered[j + 1] = item;
            }

            _orderDirty = false;
            return _ordered;
        }
    }
}
