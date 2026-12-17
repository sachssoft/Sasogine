using Sachssoft.Engine;
using Sachssoft.Engine.Collections;
using Sachssoft.Engine.Input;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls.Inspection;

public sealed partial class InspectorCollection<T> where T : class
{
    /// <summary>
    /// Gets the selectable item list.
    /// </summary>
    public ListBox List => _list;

    /// <summary>
    /// Gets the selected item or null.
    /// </summary>
    public T? SelectedItem => _selected;

    /// <summary>
    /// Gets the selected item's current collection index.
    /// </summary>
    public int SelectedIndex => _selected is null ? -1 : _source.IndexOf(_selected);
}
