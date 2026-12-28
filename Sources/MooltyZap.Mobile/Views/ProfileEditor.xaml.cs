using System.ComponentModel;
using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Themes;

namespace MooltyZap.Mobile.Views;

public partial class ProfileEditor : ContentView
{
    private readonly Dictionary<string, Border> _rings = new(StringComparer.Ordinal);
    private ProfileEditorViewModel? _editor;

    public ProfileEditor()
    {
        InitializeComponent();
        Unloaded += (_, _) => Follow(null);
        Loaded += (_, _) => Follow(BindingContext as ProfileEditorViewModel);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        Follow(BindingContext as ProfileEditorViewModel);
    }

    private void Follow(ProfileEditorViewModel? editor)
    {
        if (ReferenceEquals(editor, _editor))
        {
            return;
        }

        if (_editor is not null)
        {
            _editor.PropertyChanged -= OnEditorChanged;
        }

        _editor = editor;
        if (editor is null)
        {
            return;
        }

        editor.PropertyChanged += OnEditorChanged;
        ShowColors(editor);
    }

    private void ShowColors(ProfileEditorViewModel editor)
    {
        if (_rings.Count == 0)
        {
            foreach (var color in editor.Colors)
            {
                var ring = CreateDot(color);
                _rings[color] = ring;
                ColorDots.Add(ring);
            }
        }

        MarkColor();
    }

    private Border CreateDot(string color)
    {
        var ring = new Border
        {
            WidthRequest = 36,
            HeightRequest = 36,
            StrokeThickness = 2.5,
            StrokeShape = Palette.Rounded(18),
            Content = new Border
            {
                Margin = new Thickness(4),
                StrokeThickness = 0,
                StrokeShape = Palette.Rounded(14),
                Background = ProfileShades.Find(color),
                InputTransparent = true,
            },
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => _editor?.PickColorCommand.Execute(color);
        ring.GestureRecognizers.Add(tap);
        return ring;
    }

    private void MarkColor()
    {
        foreach (var (color, ring) in _rings)
        {
            ring.Stroke = color == _editor?.Color ? Brush.White : Brush.Transparent;
        }
    }

    private void OnEditorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProfileEditorViewModel.Color))
        {
            MarkColor();
        }
    }
}
