using System.Collections.Generic;
using Sachssoft.Engine.Controls.Brushes;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// An editable multiline document with cached built-in or application-defined syntax highlighting.
/// </summary>
public partial class ScriptTextBox : TextBox
{
    /// <summary>Identifies changes to Comment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CommentArgs = new(nameof(Comment));

    /// <summary>Identifies changes to Highlighter.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HighlighterArgs = new(nameof(Highlighter));

    /// <summary>Identifies changes to Keyword.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs KeywordArgs = new(nameof(Keyword));

    /// <summary>Identifies changes to Language.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs LanguageArgs = new(nameof(Language));

    /// <summary>Identifies changes to Number.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NumberArgs = new(nameof(Number));

    /// <summary>Identifies changes to String.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs StringArgs = new(nameof(String));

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
    private StyleProperty<Brush> _Comment = new(new Color(115, 162, 104).ToBrush());

    /// <summary>Stores keyword color.</summary>
    private StyleProperty<Brush> _Keyword = new(new Color(107, 177, 255).ToBrush());

    /// <summary>Stores number color.</summary>
    private StyleProperty<Brush> _Number = new(new Color(181, 206, 168).ToBrush());

    /// <summary>Stores string color.</summary>
    private StyleProperty<Brush> _String = new(new Color(215, 164, 112).ToBrush());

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
    /// Gets the effective Keyword value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Brush Keyword
    {
        get => _Keyword.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_Keyword.SetLocal(value))
                NotifyBrushChanged(KeywordArgs);
        }
    }

    /// <summary>
    /// Gets the effective String value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Brush String
    {
        get => _String.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_String.SetLocal(value))
                NotifyBrushChanged(StringArgs);
        }
    }

    /// <summary>
    /// Gets the effective Comment value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Brush Comment
    {
        get => _Comment.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_Comment.SetLocal(value))
                NotifyBrushChanged(CommentArgs);
        }
    }

    /// <summary>
    /// Gets the effective Number value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Brush Number
    {
        get => _Number.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_Number.SetLocal(value))
                NotifyBrushChanged(NumberArgs);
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

    /// <summary>Collects the effective brushes used by this control's visual presentation.</summary>
    /// <param name="brushes">The reference-identity set receiving non-null brushes.</param>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        brushes.Add(Keyword);
        brushes.Add(String);
        brushes.Add(Comment);
        brushes.Add(Number);
        foreach (ScriptToken token in _tokens)
            if (token.Foreground is { } foreground)
                brushes.Add(foreground);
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
        if (classify)
            RefreshVisualBrushes();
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
            tokens.Add(new ScriptToken(line, start, Text[start..position], kind, 0) { Foreground = color?.ToBrush() });
        }
    }

    /// <inheritdoc/>
    protected override void DrawTextLine(ControlDrawContext context, IFont font, string line, int lineIndex, Vector2 position, Brush brush)
    {
        if (IsPassword)
        {
            base.DrawTextLine(context, font, line, lineIndex, position, brush);
            return;
        }

        if (lineIndex >= _lines.Count)
            return;
        var range = _lines[lineIndex];
        for (int i = range.Start; i < range.Start + range.Count; i++)
        {
            var token = _tokens[i];
            Brush foreground = !IsAvailable() ? brush : token.Foreground ?? (token.Kind switch
            {
                ScriptTokenKind.Keyword => Keyword,
                ScriptTokenKind.String => String,
                ScriptTokenKind.Comment => Comment,
                ScriptTokenKind.Number => Number,
                _ => brush
            });
            context.DrawText(font, _displayTokens[i], new(position.X + token.Offset, position.Y), foreground);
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
                case nameof(Keyword):
                    if (_Keyword.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(KeywordArgs);
                    break;
                case nameof(String):
                    if (_String.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(StringArgs);
                    break;
                case nameof(Comment):
                    if (_Comment.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(CommentArgs);
                    break;
                case nameof(Number):
                    if (_Number.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(NumberArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(Language) => _Language.HasLocalValue,
        nameof(Keyword) => _Keyword.HasLocalValue,
        nameof(String) => _String.HasLocalValue,
        nameof(Comment) => _Comment.HasLocalValue,
        nameof(Number) => _Number.HasLocalValue,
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
            case nameof(Keyword):
                if (_Keyword.ClearLocal())
                    NotifyBrushChanged(KeywordArgs);
                break;
            case nameof(String):
                if (_String.ClearLocal())
                    NotifyBrushChanged(StringArgs);
                break;
            case nameof(Comment):
                if (_Comment.ClearLocal())
                    NotifyBrushChanged(CommentArgs);
                break;
            case nameof(Number):
                if (_Number.ClearLocal())
                    NotifyBrushChanged(NumberArgs);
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
        _Keyword.BeginStyle(new Color(107, 177, 255).ToBrush());
        _String.BeginStyle(new Color(215, 164, 112).ToBrush());
        _Comment.BeginStyle(new Color(115, 162, 104).ToBrush());
        _Number.BeginStyle(new Color(181, 206, 168).ToBrush());
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_Language.CommitStyle())
            NotifyPropertyChanged(LanguageArgs);
        if (_Keyword.CommitStyle())
            NotifyBrushChanged(KeywordArgs);
        if (_String.CommitStyle())
            NotifyBrushChanged(StringArgs);
        if (_Comment.CommitStyle())
            NotifyBrushChanged(CommentArgs);
        if (_Number.CommitStyle())
            NotifyBrushChanged(NumberArgs);
    }
}
