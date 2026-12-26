using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Editable Unicode text with selection, clipboard, undo/redo and optional multiple lines.
/// </summary>
public partial class TextBox : Control
{
    /// <summary>Identifies changes to AcceptsReturn.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs AcceptsReturnChangedArgs = new(nameof(AcceptsReturn));

    /// <summary>Identifies changes to AcceptsTab.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs AcceptsTabChangedArgs = new(nameof(AcceptsTab));

    /// <summary>Identifies changes to HasError.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HasErrorChangedArgs = new(nameof(HasError));

    /// <summary>Identifies changes to IsPassword.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsPasswordChangedArgs = new(nameof(IsPassword));

    /// <summary>Identifies changes to IsReadOnly.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsReadOnlyChangedArgs = new(nameof(IsReadOnly));

    /// <summary>Identifies changes to MaxLength.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaxLengthChangedArgs = new(nameof(MaxLength));

    /// <summary>Identifies changes to Placeholder.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs PlaceholderChangedArgs = new(nameof(Placeholder));

    /// <summary>Identifies changes to Text.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextChangedArgs = new(nameof(Text));

    /// <summary>Caches the TextHorizontalAlignment notification.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextHorizontalAlignmentChangedArgs = new(nameof(TextHorizontalAlignment));

    /// <summary>Caches the TextVerticalAlignment notification.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TextVerticalAlignmentChangedArgs = new(nameof(TextVerticalAlignment));

    /// <summary>Stores later text, caret and selection states for redo.</summary>
    private readonly Stack<(string Text, int Caret, int Anchor)> _redo = new();

    /// <summary>Stores earlier text, caret and selection states for undo.</summary>
    private readonly Stack<(string Text, int Caret, int Anchor)> _undo = new();

    /// <summary>Stores the font resolved for measuring text.</summary>
    private IFont? _font;

    /// <summary>Stores the local and styled TextHorizontalAlignment values.</summary>
    private StyleProperty<LayoutAlignment> _styleTextHorizontalAlignment = new(LayoutAlignment.Start);

    /// <summary>Stores the local and styled TextVerticalAlignment values.</summary>
    private StyleProperty<LayoutAlignment?> _styleTextVerticalAlignment = new(null);

    /// <summary>Stores the styled or locally assigned accepts return.</summary>
    private StyleProperty<bool> _styleAcceptsReturn = new(false);

    /// <summary>Stores the styled or locally assigned accepts tab.</summary>
    private StyleProperty<bool> _styleAcceptsTab = new(false);

    /// <summary>Stores the styled or locally assigned has error.</summary>
    private StyleProperty<bool> _styleHasError = new(false);

    /// <summary>Stores the styled or locally assigned is password.</summary>
    private StyleProperty<bool> _styleIsPassword = new(false);

    /// <summary>Stores the styled or locally assigned is read only.</summary>
    private StyleProperty<bool> _styleIsReadOnly = new(false);

    /// <summary>Stores the styled or locally assigned max length.</summary>
    private StyleProperty<int> _styleMaxLength = new(32767);

    /// <summary>Stores the styled or locally assigned placeholder.</summary>
    private StyleProperty<string> _stylePlaceholder = new(string.Empty);

    /// <summary>Stores the styled or locally assigned text.</summary>
    private StyleProperty<string> _styleText = new(string.Empty);

    /// <summary>Indicates whether the pointer is extending the current selection.</summary>
    private bool _dragging;

    /// <summary>Stores a high surrogate awaiting its matching low surrogate.</summary>
    private char? _pendingSurrogate;

    /// <summary>Stores the elapsed phase of the caret blink animation.</summary>
    private double _blink;

    /// <summary>Stores the measured height of each text line.</summary>
    private float _lineHeight = 16;

    /// <summary>Stores the horizontal text scroll offset.</summary>
    private float _scrollX;

    /// <summary>Stores the vertical text scroll offset.</summary>
    private float _scrollY;

    /// <summary>Stores the selection anchor index in the text.</summary>
    private int _anchor;

    /// <summary>Stores the current caret index in the text.</summary>
    private int _caret;

    /// <summary>Stores the text from which the cached display lines were derived.</summary>
    private string _lineText = "";

    /// <summary>Stores the most recent text observed by the editor.</summary>
    private string _observed = string.Empty;

    /// <summary>Stores the lines of text used for layout and drawing.</summary>
    private string[] _displayLines =
    {
        ""
    };

    /// <summary>
    /// Occurs after the editor text changes.
    /// </summary>
    public event EventHandler? TextChanged;

    /// <summary>
    /// Occurs when the user submits the current input.
    /// </summary>
    public event EventHandler? Submitted;

    /// <summary>
    /// Initializes a new text box instance.
    /// </summary>
    public TextBox() : base()
    {
    }

    /// <summary>
    /// Gets or sets the text alignment. Aligns each text line within the available content width.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The alignment is not Start, Center or End.</exception>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TextHorizontalAlignment
    {
        get => _styleTextHorizontalAlignment.Value;
        set
        {
            VerifyTreeMutation();

            if (value is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTextHorizontalAlignment.SetLocal(value))
                NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the text alignment. Aligns the text block vertically. The default is centered for single-line and top-aligned for multiline editors.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The alignment is not Start, Center or End.</exception>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TextVerticalAlignment
    {
        get => _styleTextVerticalAlignment.Value ?? (AcceptsReturn ? LayoutAlignment.Start : LayoutAlignment.Center);
        set
        {
            VerifyTreeMutation();

            if (value is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTextVerticalAlignment.SetLocal(value))
                NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
        }
    }

    /// <inheritdoc/>
    protected override string FocusVisualState => HasError ? "Focused.Invalid" : "Focused";

    /// <inheritdoc/>
    protected override string DefaultStyleName => "TextBox";

    /// <summary>
    /// Gets or replaces the text, enforcing the configured maximum length. A different assigned text clears editing history.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string Text
    {
        get => ConfigText;
        set => ReplaceAll(value);
    }

    /// <summary>
    /// Gets or sets whether user editing is disabled.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsReadOnly
    {
        get => ConfigIsReadOnly;
        set => ConfigIsReadOnly = value;
    }

    /// <summary>
    /// Gets or sets whether the editor accepts line breaks from user input.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool AcceptsReturn
    {
        get => ConfigAcceptsReturn;
        set => ConfigAcceptsReturn = value;
    }

    /// <summary>
    /// Gets or sets whether user input may include tab characters.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool AcceptsTab
    {
        get => ConfigAcceptsTab;
        set => ConfigAcceptsTab = value;
    }

    /// <summary>
    /// Gets or sets whether text is visually masked; masking does not encrypt the stored string.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool IsPassword
    {
        get => ConfigIsPassword;
        set => ConfigIsPassword = value;
    }

    /// <summary>
    /// Gets or sets whether the editor displays its invalid state.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public bool HasError
    {
        get => ConfigHasError;
        set => ConfigHasError = value;
    }

    /// <summary>
    /// Gets or sets the hint displayed when the text is empty.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string Placeholder
    {
        get => ConfigPlaceholder;
        set => ConfigPlaceholder = value;
    }

    /// <summary>
    /// Gets or sets the maximum UTF-16 text length; defaults to 32767.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0, Step = 1)]
    public int MaxLength
    {
        get => ConfigMaxLength;
        set => ConfigMaxLength = value;
    }

    /// <summary>
    /// Gets the current caret index in the text.
    /// </summary>
    public int CaretIndex => _caret;

    /// <summary>
    /// Gets the first index of the selected text.
    /// </summary>
    public int SelectionStart => Math.Min(_caret, _anchor);

    /// <summary>
    /// Gets the length of the selected text in UTF-16 code units.
    /// </summary>
    public int SelectionLength => Math.Abs(_caret - _anchor);

    /// <summary>
    /// Gets the current selected substring, or an empty string when no text is selected.
    /// </summary>
    public string SelectedText => Text.Substring(SelectionStart, SelectionLength);

    /// <summary>Gets or sets the text stored in the style property.</summary>
    internal string ConfigText
    {
        get => _styleText.Value;
        set
        {
            if (_styleText.SetLocal(value))
                NotifyPropertyChanged(TextChangedArgs);
        }
    }

    /// <summary>Gets or sets the is read only stored in the style property.</summary>
    internal bool ConfigIsReadOnly
    {
        get => _styleIsReadOnly.Value;
        set
        {
            if (_styleIsReadOnly.SetLocal(value))
                NotifyPropertyChanged(IsReadOnlyChangedArgs);
        }
    }

    /// <summary>Gets or sets the accepts return stored in the style property.</summary>
    internal bool ConfigAcceptsReturn
    {
        get => _styleAcceptsReturn.Value;
        set
        {
            if (_styleAcceptsReturn.SetLocal(value))
                NotifyPropertyChanged(AcceptsReturnChangedArgs);
        }
    }

    /// <summary>Gets or sets the accepts tab stored in the style property.</summary>
    internal bool ConfigAcceptsTab
    {
        get => _styleAcceptsTab.Value;
        set
        {
            if (_styleAcceptsTab.SetLocal(value))
                NotifyPropertyChanged(AcceptsTabChangedArgs);
        }
    }

    /// <summary>Gets or sets the is password stored in the style property.</summary>
    internal bool ConfigIsPassword
    {
        get => _styleIsPassword.Value;
        set
        {
            if (_styleIsPassword.SetLocal(value))
                NotifyPropertyChanged(IsPasswordChangedArgs);
        }
    }

    /// <summary>Gets or sets the max length stored in the style property.</summary>
    internal int ConfigMaxLength
    {
        get => _styleMaxLength.Value;
        set
        {
            if (_styleMaxLength.SetLocal(value))
                NotifyPropertyChanged(MaxLengthChangedArgs);
        }
    }

    /// <summary>Gets or sets the placeholder stored in the style property.</summary>
    internal string ConfigPlaceholder
    {
        get => _stylePlaceholder.Value;
        set
        {
            if (_stylePlaceholder.SetLocal(value))
                NotifyPropertyChanged(PlaceholderChangedArgs);
        }
    }

    /// <summary>Gets or sets the has error stored in the style property.</summary>
    internal bool ConfigHasError
    {
        get => _styleHasError.Value;
        set
        {
            if (_styleHasError.SetLocal(value))
                NotifyPropertyChanged(HasErrorChangedArgs);
        }
    }

    /// <summary>
    /// Selects the entire text and scrolls the caret into view.
    /// </summary>
    public void SelectAll()
    {
        _anchor = 0;
        _caret = Text.Length;
        _blink = 0;
        EnsureCaret();
        InvalidateVisual();
    }

    /// <summary>
    /// Selects a specified text range, snapping its endpoints to text-element boundaries.
    /// </summary>
    /// <param name="start">The starting text index.</param>
    /// <param name="length">The length of the selected range.</param>
    public void Select(int start, int length)
    {
        if (start < 0 || length < 0 || (long)start + length > Text.Length)
            throw new ArgumentOutOfRangeException(nameof(start));
        _anchor = Snap(start);
        _caret = Snap(start + length);
        _blink = 0;
        EnsureCaret();
        InvalidateVisual();
    }

    /// <summary>Normalizes carriage return and carriage return/line feed sequences to line feeds.</summary>
    /// <param name="value">The input text.</param>
    /// <returns>The text with normalized line endings.</returns>
    private static string Normalize(string value) => value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    /// <summary>Clamps an index and snaps it to a valid text-element boundary.</summary>
    /// <param name="index">The requested text index.</param>
    /// <returns>The nearest preceding valid boundary, limited to the text length.</returns>
    private int Snap(int index)
    {
        index = Math.Clamp(index, 0, Text.Length);
        int result = 0;
        foreach (int boundary in StringInfo.ParseCombiningCharacters(Text))
        {
            if (boundary > index)
                break;
            result = boundary;
        }

        return index == Text.Length ? index : result;
    }

    /// <summary>Finds the previous Unicode text-element boundary.</summary>
    /// <param name="index">The current text index.</param>
    /// <returns>The preceding text-element boundary, or zero.</returns>
    private int Previous(int index)
    {
        if (index <= 0)
            return 0;
        return Snap(index - 1);
    }

    /// <summary>Finds the next Unicode text-element boundary.</summary>
    /// <param name="index">The current text index.</param>
    /// <returns>The next text-element boundary, or the text length.</returns>
    private int Next(int index)
    {
        foreach (int value in StringInfo.ParseCombiningCharacters(Text))
            if (value > index)
                return value;
        return Text.Length;
    }

    /// <summary>Saves the current editing state and clears redo history.</summary>
    private void SaveUndo()
    {
        if (_undo.Count >= 100)
            _undo.Clear();
        _undo.Push((Text, _caret, _anchor));
        _redo.Clear();
    }

    /// <summary>
    /// Restores the preceding editing state when undo history is available.
    /// </summary>
    public void Undo() => Restore(_undo, _redo);

    /// <summary>
    /// Restores the next editing state when redo history is available.
    /// </summary>
    public void Redo() => Restore(_redo, _undo);

    /// <summary>Restores an editing state, preserving the opposite history for undo or redo.</summary>
    /// <param name="from">The history from which a state is restored.</param>
    /// <param name="to">The opposite history to which the current state is saved.</param>
    private void Restore(Stack<(string Text, int Caret, int Anchor)> from, Stack<(string Text, int Caret, int Anchor)> to)
    {
        if (IsReadOnly || from.Count == 0)
            return;
        while (from.Count > 0 && from.Peek().Text.Length > MaxLength)
            from.Pop();
        if (from.Count == 0)
            return;
        to.Push((Text, _caret, _anchor));
        var saved = from.Pop();
        ConfigText = saved.Text;
        _observed = saved.Text;
        _caret = saved.Caret;
        _anchor = saved.Anchor;
        _blink = 0;
        EnsureCaret();
        TextChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Replaces the complete text, validates its length and updates both selection endpoints.</summary>
    /// <param name="value">The complete replacement text.</param>
    private void ReplaceAll(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        value = Normalize(value);
        if (MaxLength < 0)
            throw new InvalidOperationException("MaxLength must be nonnegative.");
        if (value.Length > MaxLength)
            throw new ArgumentException("Text exceeds MaxLength.", nameof(value));
        if (Text == value)
        {
            ConfigText = value;
            return;
        }
        _undo.Clear();
        _redo.Clear();
        ConfigText = value;
        _observed = value;
        _caret = Math.Min(_caret, value.Length);
        _anchor = Math.Min(_anchor, value.Length);
        _caret = Snap(_caret);
        _anchor = Snap(_anchor);
        _blink = 0;
        EnsureCaret();
        TextChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Inserts normalized text in place of the selection, respecting read-only state and input restrictions.
    /// </summary>
    /// <param name="value">The text to insert.</param>
    public void InsertText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (IsReadOnly)
            return;
        value = Normalize(value);
        if (!AcceptsReturn)
            value = value.Replace("\n", string.Empty, StringComparison.Ordinal);
        if (!AcceptsTab)
            value = value.Replace("\t", " ", StringComparison.Ordinal);
        int available = Math.Max(0, MaxLength - (Text.Length - SelectionLength));
        if (value.Length > available)
        {
            int end = 0;
            foreach (int elementStart in StringInfo.ParseCombiningCharacters(value))
            {
                if (elementStart > available)
                    break;
                end = elementStart;
            }
            if (end == 0)
                return;
            value = value[..end];
        }

        if (value.Length == 0 && SelectionLength == 0)
            return;
        int start = SelectionStart;
        string next = Text[..start] + value + Text[(start + SelectionLength)..];
        SaveUndo();
        ConfigText = next;
        _observed = next;
        int insertionEnd = start + value.Length;
        int boundary = Snap(insertionEnd);
        _caret = _anchor = boundary == insertionEnd ? boundary : Next(boundary);
        _blink = 0;
        EnsureCaret();
        TextChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Moves the caret to a valid boundary and optionally extends the selection.</summary>
    /// <param name="index">The desired caret index.</param>
    /// <param name="extend">Whether to preserve the selection anchor.</param>
    private void Move(int index, bool extend)
    {
        _caret = Snap(index);
        if (!extend)
            _anchor = _caret;
        _blink = 0;
        EnsureCaret();
    }

    /// <summary>Finds the next or previous word-navigation boundary.</summary>
    /// <param name="index">The current text index.</param>
    /// <param name="direction">A negative value moves backward; otherwise moves forward.</param>
    /// <returns>The word-navigation boundary.</returns>
    private int Word(int index, int direction)
    {
        if (direction < 0)
        {
            while (index > 0 && char.IsWhiteSpace(Text[Previous(index)]))
                index = Previous(index);
            while (index > 0 && !char.IsWhiteSpace(Text[Previous(index)]))
                index = Previous(index);
        }
        else
        {
            while (index < Text.Length && !char.IsWhiteSpace(Text[index]))
                index = Next(index);
            while (index < Text.Length && char.IsWhiteSpace(Text[index]))
                index = Next(index);
        }

        return index;
    }

    /// <summary>Locates the line containing a text index.</summary>
    /// <param name="index">The text index to locate.</param>
    /// <returns>The start and end indices and zero-based line number.</returns>
    private (int Start, int End, int Line) LineAt(int index)
    {
        int start = index == 0 ? 0 : Text.LastIndexOf('\n', Math.Min(index - 1, Text.Length - 1)) + 1;
        int end = Text.IndexOf('\n', index);
        if (end < 0)
            end = Text.Length;
        int line = 0;
        for (int i = 0; i < start; i++)
            if (Text[i] == '\n')
                line++;
        return (start, end, line);
    }

    /// <summary>Transforms text into display text using password masking or tab expansion.</summary>
    /// <param name="value">The text segment to present.</param>
    /// <returns>The masked or tab-expanded display string.</returns>
    private string Visible(string value) => IsPassword ? new string ('•', StringInfo.ParseCombiningCharacters(value).Length) : value.Replace("\t", "    ", StringComparison.Ordinal);

    /// <summary>Measures the width of the display representation of a text segment.</summary>
    /// <param name="value">The text segment to measure.</param>
    /// <returns>The measured width in logical UI units, or zero without a font.</returns>
    private float Measure(string value) => _font?.Measure(Visible(value)).Width ?? 0;

    /// <summary>Gets the nonnegative offset for the requested alignment.</summary>
    /// <param name="spare">The free content space.</param>
    /// <param name="alignment">The alignment within the free space.</param>
    /// <returns>The offset from the content's start edge.</returns>
    private static float AlignmentOffset(float spare, LayoutAlignment alignment) => alignment switch
    {
        LayoutAlignment.Center => float.Max(0, spare) * .5f,
        LayoutAlignment.End => float.Max(0, spare),
        _ => 0f
    };

    /// <summary>Gets the offset of a text line, reserving room for the caret.</summary>
    /// <param name="line">The unmasked text of the line.</param>
    /// <returns>The horizontal offset in content coordinates.</returns>
    private float HorizontalTextOffset(string line) => TextHorizontalAlignment == LayoutAlignment.Start
        ? 0f : AlignmentOffset(ContentBounds.Width - 2 - Measure(line), TextHorizontalAlignment);

    /// <summary>Gets the line offset without allocating a substring for start-aligned text.</summary>
    /// <param name="start">The beginning index of the line.</param>
    /// <param name="end">The exclusive end index of the line.</param>
    /// <returns>The horizontal offset in content coordinates.</returns>
    private float HorizontalTextOffset(int start, int end) => TextHorizontalAlignment == LayoutAlignment.Start
        ? 0f : HorizontalTextOffset(Text[start..end]);

    /// <summary>Gets the offset of the entire document within its available content height.</summary>
    /// <returns>The vertical offset in content coordinates.</returns>
    private float VerticalTextOffset() => AlignmentOffset(ContentBounds.Height - _displayLines.Length * _lineHeight, TextVerticalAlignment);

    /// <summary>Maps a pointer position to the nearest Unicode text index.</summary>
    /// <param name="x">The horizontal workspace coordinate.</param>
    /// <param name="y">The vertical workspace coordinate.</param>
    /// <returns>The nearest text index after alignment and scrolling.</returns>
    private int Hit(float x, float y)
    {
        int line = Math.Max(0, (int)((y - ContentBounds.Y - VerticalTextOffset() + _scrollY) / _lineHeight)), start = 0;
        for (int i = 0; i < line; i++)
        {
            int n = Text.IndexOf('\n', start);
            if (n < 0)
            {
                start = Text.Length;
                break;
            }

            start = n + 1;
        }

        int end = Text.IndexOf('\n', start);
        if (end < 0)
            end = Text.Length;
        float target = x - ContentBounds.X - HorizontalTextOffset(start, end) + _scrollX;
        int best = start;
        float previous = 0;
        for (int i = start; i < end;)
        {
            int next = Math.Min(end, Next(i));
            float width = Measure(Text[start..next]);
            if (target < (previous + width) / 2)
                return i;
            best = next;
            previous = width;
            i = next;
        }

        return best;
    }

    /// <summary>Updates the scrolling offsets to keep the caret visible.</summary>
    private void EnsureCaret()
    {
        if (_font is null)
            return;
        var line = LineAt(_caret);
        float x = HorizontalTextOffset(line.Start, line.End) + Measure(Text[line.Start.._caret]), y = VerticalTextOffset() + line.Line * _lineHeight;
        float w = MathF.Max(1, ContentBounds.Width - 2), h = MathF.Max(1, ContentBounds.Height);

        if (_scrollX > 0 && !AcceptsReturn && Measure(Text) <= w)
            _scrollX = 0;
        if (x < _scrollX)
            _scrollX = x;
        if (x > _scrollX + w)
            _scrollX = x - w;
        if (y < _scrollY)
            _scrollY = y;
        if (y + _lineHeight > _scrollY + h)
            _scrollY = y + _lineHeight - h;
        _scrollX = MathF.Max(0, _scrollX);
        _scrollY = AcceptsReturn ? MathF.Max(0, _scrollY) : 0;
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        ArgumentNullException.ThrowIfNull(Text);
        if (MaxLength < 0)
            throw new InvalidOperationException("Invalid MaxLength.");
        if (TextHorizontalAlignment is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End) ||
            TextVerticalAlignment is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End))
            throw new InvalidOperationException("Invalid text alignment.");

        _font = GetFont(context);
        if (_lineText != Text)
        {
            _displayLines = Text.Split('\n');
            _lineText = Text;
        }

        float line = _font.Measure("Mg\nMg").Height - _font.Measure("Mg").Height;
        _lineHeight = MathF.Max(1, line > 0 ? line : _font.Measure("Mg").Height);
        if (_observed != Text)
        {
            _caret = Snap(Math.Min(_caret, Text.Length));
            _anchor = Snap(Math.Min(_anchor, Text.Length));
        }

        return new Size2(140, AcceptsReturn ? _lineHeight * 4 : _lineHeight);
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 contentBounds) => EnsureCaret();

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        bool caretVisible = _blink < .5;
        _blink = (_blink + elapsed.TotalSeconds) % 1;
        if (IsFocused && !IsReadOnly && caretVisible != (_blink < .5))
            InvalidateVisual();
        if (_observed != Text)
        {
            _observed = Text;
            TextChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled()
    {
        _dragging = false;
        _pendingSurrogate = null;
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var e = args.Input;
        if (e.Type == ControlInputEventType.PointerWheel && AcceptsReturn)
        {
            float max = MathF.Max(0, _displayLines.Length * _lineHeight - ContentBounds.Height);
            float previous = _scrollY;
            _scrollY = Math.Clamp(_scrollY - e.WheelDelta / 120f * _lineHeight * 3, 0, max);
            args.Handled = previous != _scrollY;
            return;
        }

        if (e.Type == ControlInputEventType.KeyDown && (e.Alt && e.Key == Keys.Down || Parent is NumericSpinner && e.Key is Keys.Up or Keys.Down))
            return;
        if (e.Type == ControlInputEventType.KeyDown && e.Control && e.Key == Keys.Tab)
            return;
        if (e.Type == ControlInputEventType.PointerDown && e.Button == MouseButton.Left)
        {
            Move(Hit(e.Position.X, e.Position.Y), e.Shift);
            _dragging = true;
            context.CapturePointer(this);
            args.Handled = true;
            return;
        }

        if (e.Type == ControlInputEventType.PointerMove && _dragging)
        {
            Move(Hit(e.Position.X, e.Position.Y), true);
            args.Handled = true;
            return;
        }

        if (e.Type == ControlInputEventType.PointerUp && e.Button == MouseButton.Left && _dragging)
        {
            Move(Hit(e.Position.X, e.Position.Y), true);
            context.ReleasePointer(this);
            args.Handled = true;
            return;
        }

        if (e.Type == ControlInputEventType.TextInput)
        {
            if (e.Control && !e.Alt)
                return;
            char c = e.Character;
            if (char.IsControl(c))
            {
                _pendingSurrogate = null;
                args.Handled = true;
                return;
            }
            if (char.IsHighSurrogate(c))
            {
                _pendingSurrogate = c;
                args.Handled = true;
                return;
            }

            if (_pendingSurrogate is char high)
            {
                _pendingSurrogate = null;
                InsertText(char.IsLowSurrogate(c) ? new string (new[] { high, c }) : "�" + c);
            }
            else
                InsertText(char.IsLowSurrogate(c) ? "�" : c.ToString());
            args.Handled = true;
            return;
        }

        if (e.Type != ControlInputEventType.KeyDown)
            return;
        if (e.Control && !e.Alt)
        {
            var clipboard = Workspace?.Registry.Clipboard;
            switch (e.Key)
            {
                case Keys.A:
                    SelectAll();
                    break;
                case Keys.C:
                    if (!IsPassword && SelectionLength > 0)
                        clipboard?.SetData("text/plain", SelectedText);
                    break;
                case Keys.X:
                    if (clipboard is not null && !IsPassword && !IsReadOnly && SelectionLength > 0)
                    {
                        clipboard.SetData("text/plain", SelectedText);
                        InsertText(string.Empty);
                    }

                    break;
                case Keys.V:
                    if (clipboard?.GetData("text/plain")is string value)
                        InsertText(value);
                    break;
                case Keys.Z:
                    Undo();
                    break;
                case Keys.Y:
                    Redo();
                    break;
                default:
                    goto Navigation;
            }

            args.Handled = true;
            return;
        }

        Navigation:
            switch (e.Key)
            {
                case Keys.Left:
                    Move(!e.Shift && SelectionLength > 0 ? SelectionStart : e.Control ? Word(_caret, -1) : Previous(_caret), e.Shift);
                    break;
                case Keys.Right:
                    Move(!e.Shift && SelectionLength > 0 ? SelectionStart + SelectionLength : e.Control ? Word(_caret, 1) : Next(_caret), e.Shift);
                    break;
                case Keys.Home:
                    Move(e.Control ? 0 : LineAt(_caret).Start, e.Shift);
                    break;
                case Keys.End:
                    Move(e.Control ? Text.Length : LineAt(_caret).End, e.Shift);
                    break;
                case Keys.Up:
                case Keys.Down:
                    if (!AcceptsReturn)
                        return;
                    var line = LineAt(_caret);
                    Move(Hit(ContentBounds.X + HorizontalTextOffset(line.Start, line.End) + Measure(Text[line.Start.._caret]) - _scrollX, ContentBounds.Y + VerticalTextOffset() + (line.Line + (e.Key == Keys.Up ? -1 : 1)) * _lineHeight - _scrollY + .1f), e.Shift);
                    break;
                case Keys.Back:
                case Keys.Delete:
                    if (IsReadOnly)
                        break;
                    if (SelectionLength == 0)
                    {
                        _anchor = e.Key == Keys.Back ? (e.Control ? Word(_caret, -1) : Previous(_caret)) : (e.Control ? Word(_caret, 1) : Next(_caret));
                    }

                    InsertText(string.Empty);
                    break;
                case Keys.Enter:
                    if (AcceptsReturn)
                        InsertText("\n");
                    else
                    {
                        if (Submitted is not null)
                        {
                            Submitted.Invoke(this, EventArgs.Empty);
                            args.Handled = true;
                        }

                        return;
                    }

                    break;
                case Keys.Tab:
                    if (AcceptsTab)
                        InsertText("\t");
                    else
                        return;
                    break;
                default:
                    return;
            }

        args.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs notification)
    {
        base.OnPropertyChanged(notification);

        if (notification.PropertyName == nameof(Text))
        {
            _caret = Snap(_caret);
            _anchor = Snap(_anchor);
            if (!_styleText.HasLocalValue)
            {
                _undo.Clear();
                _redo.Clear();
            }
        }
        else if (notification.PropertyName == nameof(MaxLength))
        {
            _undo.Clear();
            _redo.Clear();
        }
        else if (notification.PropertyName == nameof(IsReadOnly))
            _pendingSurrogate = null;
        if (notification.PropertyName == nameof(AcceptsReturn) && _styleTextVerticalAlignment.Value is null)
            NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        string state = !IsAvailable() ? "Disabled" : HasError ? "Invalid" : IsReadOnly ? "ReadOnly" : IsFocused ? "Focused" : IsPointerOver ? "Hover" : "Normal";
        if (!context.DrawSkinPart(this, "Background", LocalBounds, state))
        {
            context.FillRectangle(LocalBounds, Background);
            if (HasError)
                context.StrokeRectangle(LocalBounds, new Color(220, 80, 90), MathF.Max(1, BorderThickness));
        }

        var clip = new Bounds2(Padding.Left, Padding.Top, ContentBounds.Width, ContentBounds.Height);
        using (context.PushClipScope(clip))
        {
            var font = GetFont(context);
            float verticalOffset = VerticalTextOffset();

            if (Text.Length == 0 && Placeholder.Length > 0)
                context.DrawText(font, Placeholder, new Vector2(Padding.Left + AlignmentOffset(ContentBounds.Width - 2 - font.Measure(Placeholder).Width, TextHorizontalAlignment), Padding.Top + verticalOffset), ConfigDisabledForeground);
            string[] lines = _displayLines;
            int start = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                float y = Padding.Top + verticalOffset + i * _lineHeight - _scrollY;
                float x = Padding.Left + HorizontalTextOffset(line) - _scrollX;
                int from = Math.Max(start, SelectionStart), to = Math.Min(start + line.Length, SelectionStart + SelectionLength);
                if (to > from)
                {
                    var selection = new Bounds2(x + Measure(line[..(from - start)]), y, Measure(line[(from - start)..(to - start)]), _lineHeight);
                    if (!context.DrawSkinPart(this, "Selection", selection))
                        context.FillRectangle(selection, new Color(35, 85, 105));
                }

                if (y + _lineHeight >= Padding.Top && y <= Padding.Top + ContentBounds.Height)
                    DrawTextLine(context, font, Visible(line), i, new Vector2(x, y), IsAvailable() ? Foreground : ConfigDisabledForeground);
                start += line.Length + 1;
            }

            if (IsFocused && !IsReadOnly && _blink < .5)
            {
                var line = LineAt(_caret);
                var caret = new Bounds2(Padding.Left + HorizontalTextOffset(line.Start, line.End) + Measure(Text[line.Start.._caret]) - _scrollX, Padding.Top + verticalOffset + line.Line * _lineHeight - _scrollY, 1, _lineHeight);
                if (!context.DrawSkinPart(this, "Caret", caret))
                    context.FillRectangle(caret, Foreground);
            }
        }
    }

    /// <summary>
    /// Draws a visible text line. Derived editors may use cached syntax runs.
    /// </summary>
    /// <param name="context">The current drawing context.</param>
    /// <param name="font">The font used to draw the line.</param>
    /// <param name="line">The visible text line.</param>
    /// <param name="lineIndex">The zero-based index of the line.</param>
    /// <param name="position">The control-local drawing position.</param>
    /// <param name="color">The resolved text color.</param>
    protected virtual void DrawTextLine(ControlDrawContext context, IFont font, string line, int lineIndex, Vector2 position, Brush color) => context.DrawText(font, line, position, color);

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The explicit style values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(TextHorizontalAlignment):
                    if (_styleTextHorizontalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
                    break;
                case nameof(TextVerticalAlignment):
                    if (_styleTextVerticalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
                    break;
                case nameof(Text):
                    if (_styleText.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(TextChangedArgs);
                    break;
                case nameof(IsReadOnly):
                    if (_styleIsReadOnly.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsReadOnlyChangedArgs);
                    break;
                case nameof(AcceptsReturn):
                    if (_styleAcceptsReturn.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(AcceptsReturnChangedArgs);
                    break;
                case nameof(AcceptsTab):
                    if (_styleAcceptsTab.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(AcceptsTabChangedArgs);
                    break;
                case nameof(IsPassword):
                    if (_styleIsPassword.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsPasswordChangedArgs);
                    break;
                case nameof(MaxLength):
                    if (_styleMaxLength.Apply(Converters.Convert<int>("Int32", entry.Value)))
                        NotifyPropertyChanged(MaxLengthChangedArgs);
                    break;
                case nameof(Placeholder):
                    if (_stylePlaceholder.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(PlaceholderChangedArgs);
                    break;
                case nameof(HasError):
                    if (_styleHasError.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(HasErrorChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(TextHorizontalAlignment):
                return _styleTextHorizontalAlignment.HasLocalValue;
            case nameof(TextVerticalAlignment):
                return _styleTextVerticalAlignment.HasLocalValue;
            case nameof(Text):
                return _styleText.HasLocalValue;
            case nameof(IsReadOnly):
                return _styleIsReadOnly.HasLocalValue;
            case nameof(AcceptsReturn):
                return _styleAcceptsReturn.HasLocalValue;
            case nameof(AcceptsTab):
                return _styleAcceptsTab.HasLocalValue;
            case nameof(IsPassword):
                return _styleIsPassword.HasLocalValue;
            case nameof(MaxLength):
                return _styleMaxLength.HasLocalValue;
            case nameof(Placeholder):
                return _stylePlaceholder.HasLocalValue;
            case nameof(HasError):
                return _styleHasError.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The name of the style property whose local assignment is removed.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(TextHorizontalAlignment):
                if (_styleTextHorizontalAlignment.ClearLocal())
                    NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
                return;
            case nameof(TextVerticalAlignment):
                if (_styleTextVerticalAlignment.ClearLocal())
                    NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
                return;
            case nameof(Text):
                if (_styleText.ClearLocal())
                    NotifyPropertyChanged(TextChangedArgs);
                return;
            case nameof(IsReadOnly):
                if (_styleIsReadOnly.ClearLocal())
                    NotifyPropertyChanged(IsReadOnlyChangedArgs);
                return;
            case nameof(AcceptsReturn):
                if (_styleAcceptsReturn.ClearLocal())
                    NotifyPropertyChanged(AcceptsReturnChangedArgs);
                return;
            case nameof(AcceptsTab):
                if (_styleAcceptsTab.ClearLocal())
                    NotifyPropertyChanged(AcceptsTabChangedArgs);
                return;
            case nameof(IsPassword):
                if (_styleIsPassword.ClearLocal())
                    NotifyPropertyChanged(IsPasswordChangedArgs);
                return;
            case nameof(MaxLength):
                if (_styleMaxLength.ClearLocal())
                    NotifyPropertyChanged(MaxLengthChangedArgs);
                return;
            case nameof(Placeholder):
                if (_stylePlaceholder.ClearLocal())
                    NotifyPropertyChanged(PlaceholderChangedArgs);
                return;
            case nameof(HasError):
                if (_styleHasError.ClearLocal())
                    NotifyPropertyChanged(HasErrorChangedArgs);
                return;
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();

        if (_styleTextHorizontalAlignment.BeginStyle(LayoutAlignment.Start))
            NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);

        if (_styleTextVerticalAlignment.BeginStyle(null))
            NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
        if (_styleText.BeginStyle(string.Empty))
            NotifyPropertyChanged(TextChangedArgs);
        if (_styleIsReadOnly.BeginStyle(false))
            NotifyPropertyChanged(IsReadOnlyChangedArgs);
        if (_styleAcceptsReturn.BeginStyle(false))
            NotifyPropertyChanged(AcceptsReturnChangedArgs);
        if (_styleAcceptsTab.BeginStyle(false))
            NotifyPropertyChanged(AcceptsTabChangedArgs);
        if (_styleIsPassword.BeginStyle(false))
            NotifyPropertyChanged(IsPasswordChangedArgs);
        if (_styleMaxLength.BeginStyle(32767))
            NotifyPropertyChanged(MaxLengthChangedArgs);
        if (_stylePlaceholder.BeginStyle(string.Empty))
            NotifyPropertyChanged(PlaceholderChangedArgs);
        if (_styleHasError.BeginStyle(false))
            NotifyPropertyChanged(HasErrorChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleTextHorizontalAlignment.CommitStyle())
            NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);

        if (_styleTextVerticalAlignment.CommitStyle())
            NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
        if (_styleText.CommitStyle())
            NotifyPropertyChanged(TextChangedArgs);
        if (_styleIsReadOnly.CommitStyle())
            NotifyPropertyChanged(IsReadOnlyChangedArgs);
        if (_styleAcceptsReturn.CommitStyle())
            NotifyPropertyChanged(AcceptsReturnChangedArgs);
        if (_styleAcceptsTab.CommitStyle())
            NotifyPropertyChanged(AcceptsTabChangedArgs);
        if (_styleIsPassword.CommitStyle())
            NotifyPropertyChanged(IsPasswordChangedArgs);
        if (_styleMaxLength.CommitStyle())
            NotifyPropertyChanged(MaxLengthChangedArgs);
        if (_stylePlaceholder.CommitStyle())
            NotifyPropertyChanged(PlaceholderChangedArgs);
        if (_styleHasError.CommitStyle())
            NotifyPropertyChanged(HasErrorChangedArgs);
    }
}
