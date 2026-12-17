namespace Sachssoft.Engine.Controls;
/// <summary>
/// An editable multiline document with cached built-in or application-defined syntax highlighting.
/// </summary>
public partial class ScriptTextBox : TextBox
{
    /// <summary>Identifies changes to CommentColor.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CommentColorArgs = new(nameof(CommentColor));

    /// <summary>Identifies changes to Highlighter.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HighlighterArgs = new(nameof(Highlighter));

    /// <summary>Identifies changes to KeywordColor.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs KeywordColorArgs = new(nameof(KeywordColor));

    /// <summary>Identifies changes to Language.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LanguageArgs = new(nameof(Language));

    /// <summary>Identifies changes to NumberColor.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NumberColorArgs = new(nameof(NumberColor));

    /// <summary>Identifies changes to StringColor.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs StringColorArgs = new(nameof(StringColor));

    /// <summary>Stores spans.</summary>
    private readonly List<SyntaxSpan> _spans = new();

    /// <summary>Stores lines.</summary>
    private readonly List<(int Start, int Count)> _lines = new();

    /// <summary>Stores display tokens.</summary>
    private readonly List<string> _displayTokens = new();

    /// <summary>Stores cached font.</summary>
    private IFont? _cachedFont;

    /// <summary>Stores view.</summary>
    private IReadOnlyList<ScriptToken> _view = Array.Empty<ScriptToken>();

    /// <summary>Stores the highlighter used for the cached tokens.</summary>
    private ISyntaxHighlighter? _cachedHighlighter;

    /// <summary>Stores the configured syntax highlighter.</summary>
    private ISyntaxHighlighter? _highlighter;

    /// <summary>Stores tokens.</summary>
    private List<ScriptToken> _tokens = new();

    /// <summary>Stores comment color.</summary>
    private StyleProperty<Color> _CommentColor = new(new Color(115, 162, 104));

    /// <summary>Stores keyword color.</summary>
    private StyleProperty<Color> _KeywordColor = new(new Color(107, 177, 255));

    /// <summary>Stores number color.</summary>
    private StyleProperty<Color> _NumberColor = new(new Color(181, 206, 168));

    /// <summary>Stores string color.</summary>
    private StyleProperty<Color> _StringColor = new(new Color(215, 164, 112));

    /// <summary>Stores language.</summary>
    private StyleProperty<ScriptLanguage> _Language = new(ScriptLanguage.Lua);

    /// <summary>Stores highlighting dirty.</summary>
    private bool _highlightingDirty = true;

    /// <summary>Stores cached text.</summary>
    private string? _cachedText;

    /// <summary>
    /// Creates an editor with multiline and tab entry enabled.
    /// </summary>
    public ScriptTextBox()
    {
        AcceptsReturn = true;
        AcceptsTab = true;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ScriptTextBox";

    /// <summary>
    /// Gets or sets the language. Tokenization is refreshed at the next layout boundary.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public ScriptLanguage Language
    {
        get => _Language.Value;
        set
        {
            if (_Language.SetLocal(value))
                NotifyPropertyChanged(LanguageArgs);
        }
    }

    /// <summary>
    /// Gets or sets a custom highlighter; null uses the built-in Language selection.
    /// </summary>
    /// <remarks>Assign an instance directly. No language registration or reflection is required.</remarks>
    public ISyntaxHighlighter? Highlighter
    {
        get => _highlighter;
        set
        {
            if (ReferenceEquals(_highlighter, value))
                return;
            _highlighter = value;
            NotifyPropertyChanged(HighlighterArgs);
        }
    }

    /// <summary>
    /// Gets the read-only token snapshot prepared by the latest update/layout.
    /// </summary>
    public IReadOnlyList<ScriptToken> Tokens => _view;

    /// <summary>
    /// Gets the effective KeywordColor value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Color KeywordColor
    {
        get => _KeywordColor.Value;
        set
        {
            if (_KeywordColor.SetLocal(value))
                NotifyPropertyChanged(KeywordColorArgs);
        }
    }

    /// <summary>
    /// Gets the effective StringColor value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Color StringColor
    {
        get => _StringColor.Value;
        set
        {
            if (_StringColor.SetLocal(value))
                NotifyPropertyChanged(StringColorArgs);
        }
    }

    /// <summary>
    /// Gets the effective CommentColor value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Color CommentColor
    {
        get => _CommentColor.Value;
        set
        {
            if (_CommentColor.SetLocal(value))
                NotifyPropertyChanged(CommentColorArgs);
        }
    }

    /// <summary>
    /// Gets the effective NumberColor value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Color NumberColor
    {
        get => _NumberColor.Value;
        set
        {
            if (_NumberColor.SetLocal(value))
                NotifyPropertyChanged(NumberColorArgs);
        }
    }

    /// <summary>
    /// Rebuilds highlighting at the next layout boundary after custom rules change.
    /// </summary>
    /// <remarks>Call this for each editor using a mutable shared highlighter. Drawing never invokes the highlighter.</remarks>
    public void InvalidateHighlighting()
    {
        _highlightingDirty = true;
        InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        var size = base.MeasureOverride(context, available);
        Cache(GetFont(context));
        return size;
    }

    /// <inheritdoc/>
    protected override void OnFontChanged()
    {
        _cachedFont = null;
        base.OnFontChanged();
    }

    private void Cache(IFont font)
    {
        ISyntaxHighlighter highlighter = Highlighter ?? ScriptSyntaxHighlighter.ForLanguage(Language);
        bool classify = _highlightingDirty || _cachedText != Text || !ReferenceEquals(_cachedHighlighter, highlighter);
        if (!classify && ReferenceEquals(_cachedFont, font))
            return;
        List<ScriptToken> tokens;
        if (classify)
        {
            _spans.Clear();
            highlighter.Highlight(Text, _spans);
            ValidateSpans();
            tokens = CreateTokens();
        }
        else
            tokens = new List<ScriptToken>(_tokens);
        // Commit only after classification and range validation succeed.
        _tokens = tokens;
        _view = _tokens.AsReadOnly();
        _lines.Clear();
        _displayTokens.Clear();
        int current = -1, start = 0;
        float offset = 0;
        for (int i = 0; i < _tokens.Count; i++)
        {
            var token = _tokens[i];
            if (token.Line != current)
            {
                while (_lines.Count < token.Line)
                    _lines.Add((0, 0));
                current = token.Line;
                start = i;
                offset = 0;
                _lines.Add((start, 0));
            }

            _tokens[i] = token with
            {
                Offset = offset
            };
            string visible = token.Text.Replace("\t", "    ", StringComparison.Ordinal);
            _displayTokens.Add(visible);
            offset += font.Measure(visible).Width;
            _lines[current] = (start, i - start + 1);
        }

        _cachedText = Text;
        _cachedHighlighter = highlighter;
        _highlightingDirty = false;
        _cachedFont = font;
    }

    private void ValidateSpans()
    {
        int end = 0;
        for (int i = 0; i < _spans.Count; i++)
        {
            SyntaxSpan span = _spans[i];
            if (span.Start < end || span.Start < 0 || span.Length < 0 || span.Start > Text.Length - span.Length || span.Kind is not (ScriptTokenKind.Text or ScriptTokenKind.Keyword or ScriptTokenKind.Number or ScriptTokenKind.String or ScriptTokenKind.Comment))
                throw new InvalidOperationException("Syntax ranges must be ordered, non-overlapping and inside the source with a known token kind.");
            end = span.Start + span.Length;
        }
    }

    private List<ScriptToken> CreateTokens()
    {
        var tokens = new List<ScriptToken>();
        int position = 0, line = 0;
        for (int i = 0; i < _spans.Count; i++)
        {
            SyntaxSpan span = _spans[i];
            AppendTokens(tokens, ref position, ref line, span.Start, ScriptTokenKind.Text, null);
            AppendTokens(tokens, ref position, ref line, span.Start + span.Length, span.Kind, span.Color);
        }

        AppendTokens(tokens, ref position, ref line, Text.Length, ScriptTokenKind.Text, null);
        return tokens;
    }

    private void AppendTokens(List<ScriptToken> tokens, ref int position, ref int line, int end, ScriptTokenKind kind, Color? color)
    {
        while (position < end)
        {
            if (Text[position] == '\n')
            {
                position++;
                line++;
                continue;
            }

            int start = position;
            while (position < end && Text[position] != '\n')
                position++;
            tokens.Add(new ScriptToken(line, start, Text[start..position], kind, 0) { Color = color });
        }
    }

    /// <inheritdoc/>
    protected override void DrawTextLine(ControlDrawContext context, IFont font, string line, int lineIndex, Vector2 position, Color color)
    {
        if (IsPassword)
        {
            base.DrawTextLine(context, font, line, lineIndex, position, color);
            return;
        }

        if (lineIndex >= _lines.Count)
            return;
        var range = _lines[lineIndex];
        for (int i = range.Start; i < range.Start + range.Count; i++)
        {
            var token = _tokens[i];
            Color tint = !IsAvailable() ? color : token.Color ?? (token.Kind switch
            {
                ScriptTokenKind.Keyword => KeywordColor,
                ScriptTokenKind.String => StringColor,
                ScriptTokenKind.Comment => CommentColor,
                ScriptTokenKind.Number => NumberColor,
                _ => color
            });
            context.DrawText(font, _displayTokens[i], new(position.X + token.Offset, position.Y), tint);
        }
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(Language):
                    if (_Language.Apply(Converters.Convert<ScriptLanguage>("ScriptLanguage", entry.Value)))
                        NotifyPropertyChanged(LanguageArgs);
                    break;
                case nameof(KeywordColor):
                    if (_KeywordColor.Apply(Converters.Convert<Color>("Color", entry.Value)))
                        NotifyPropertyChanged(KeywordColorArgs);
                    break;
                case nameof(StringColor):
                    if (_StringColor.Apply(Converters.Convert<Color>("Color", entry.Value)))
                        NotifyPropertyChanged(StringColorArgs);
                    break;
                case nameof(CommentColor):
                    if (_CommentColor.Apply(Converters.Convert<Color>("Color", entry.Value)))
                        NotifyPropertyChanged(CommentColorArgs);
                    break;
                case nameof(NumberColor):
                    if (_NumberColor.Apply(Converters.Convert<Color>("Color", entry.Value)))
                        NotifyPropertyChanged(NumberColorArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(Language) => _Language.HasLocalValue,
        nameof(KeywordColor) => _KeywordColor.HasLocalValue,
        nameof(StringColor) => _StringColor.HasLocalValue,
        nameof(CommentColor) => _CommentColor.HasLocalValue,
        nameof(NumberColor) => _NumberColor.HasLocalValue,
        _ => base.IsStyleLocal(property)};

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(Language):
                if (_Language.ClearLocal())
                    NotifyPropertyChanged(LanguageArgs);
                break;
            case nameof(KeywordColor):
                if (_KeywordColor.ClearLocal())
                    NotifyPropertyChanged(KeywordColorArgs);
                break;
            case nameof(StringColor):
                if (_StringColor.ClearLocal())
                    NotifyPropertyChanged(StringColorArgs);
                break;
            case nameof(CommentColor):
                if (_CommentColor.ClearLocal())
                    NotifyPropertyChanged(CommentColorArgs);
                break;
            case nameof(NumberColor):
                if (_NumberColor.ClearLocal())
                    NotifyPropertyChanged(NumberColorArgs);
                break;
            default:
                base.ResetStyleProperty(property);
                break;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _Language.BeginStyle(ScriptLanguage.Lua);
        _KeywordColor.BeginStyle(new Color(107, 177, 255));
        _StringColor.BeginStyle(new Color(215, 164, 112));
        _CommentColor.BeginStyle(new Color(115, 162, 104));
        _NumberColor.BeginStyle(new Color(181, 206, 168));
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_Language.CommitStyle())
            NotifyPropertyChanged(LanguageArgs);
        if (_KeywordColor.CommitStyle())
            NotifyPropertyChanged(KeywordColorArgs);
        if (_StringColor.CommitStyle())
            NotifyPropertyChanged(StringColorArgs);
        if (_CommentColor.CommitStyle())
            NotifyPropertyChanged(CommentColorArgs);
        if (_NumberColor.CommitStyle())
            NotifyPropertyChanged(NumberColorArgs);
    }
}
