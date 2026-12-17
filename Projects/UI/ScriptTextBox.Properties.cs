namespace Sachssoft.Engine.Controls;

public partial class ScriptTextBox
{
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
}
