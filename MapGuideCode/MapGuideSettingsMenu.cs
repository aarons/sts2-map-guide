using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace MapGuide.MapGuideCode;

internal static class MapGuideSettingsMenu
{
    private static readonly HashSet<ulong> TrackedScreens = [];
    private static readonly Vector2I MenuSize = new(720, 860);

    public static void Track(NMapScreen screen)
    {
        var id = screen.GetInstanceId();
        if (!TrackedScreens.Add(id))
            return;

        void OnReady()
        {
            screen.Ready -= OnReady;
            Attach(screen);
        }

        void CleanUp()
        {
            screen.Ready -= OnReady;
            screen.TreeExiting -= CleanUp;
            TrackedScreens.Remove(id);
        }

        screen.TreeExiting += CleanUp;
        if (screen.IsNodeReady())
            OnReady();
        else
            screen.Ready += OnReady;
    }

    private static void Attach(NMapScreen screen)
    {
        var legend = screen.GetNodeOrNull<Control>("MapLegend");
        if (legend is null)
        {
            GD.PushWarning($"[{MainFile.ModId}] Map legend not found; settings button unavailable.");
            return;
        }

        var gear = new Button
        {
            Name = "MapGuideSettingsButton",
            Icon = GD.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/top_bar/top_bar_settings.tres"),
            ExpandIcon = true,
            MouseFilter = Control.MouseFilterEnum.Stop,
            FocusMode = Control.FocusModeEnum.All,
        };
        StyleGearButton(gear);
        gear.AddThemeConstantOverride("icon_max_width", 34);
        legend.AddChild(gear);
        gear.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        gear.OffsetLeft = -100;
        gear.OffsetTop = -102;
        gear.OffsetRight = -52;
        gear.OffsetBottom = -54;

        var popup = new PopupPanel
        {
            Name = "MapGuideSettings",
            Exclusive = true,
            Transient = true,
            Unresizable = true,
            ContentScaleSize = MenuSize,
            ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems,
        };
        screen.AddChild(popup);

        var panel = new Panel
        {
            Size = MenuSize,
            Theme = new Theme
            {
                DefaultFontSize = 22,
            },
        };
        panel.AddThemeStyleboxOverride("panel", Box("202B35", "BFA16C", 2));
        // The gear's tooltip lives outside the popup but needs the same localized font.
        gear.Theme = panel.Theme;
        popup.AddChild(panel);
        var title = Text("", 32, 26, 36);
        panel.AddChild(title);

        // New options can be appended to this list without changing the popup's layout.
        var scroll = new ScrollContainer
        {
            Position = new Vector2(32, 120),
            Size = new Vector2(656, 630),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel.AddChild(scroll);
        var options = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        options.AddThemeConstantOverride("separation", 12);
        scroll.AddChild(options);
        var maximumScope = Text("", 0, 0, 26);
        options.AddChild(maximumScope);
        var scopeChoices = new HBoxContainer();
        scopeChoices.AddThemeConstantOverride("separation", 16);
        options.AddChild(scopeChoices);
        var scopeGroup = new ButtonGroup();
        var accessiblePaths = ScopeChoice(true, scopeGroup, out var accessibleHeading);
        var allPaths = ScopeChoice(false, scopeGroup, out var allHeading);
        scopeChoices.AddChild(accessiblePaths);
        scopeChoices.AddChild(allPaths);
        var zeroCounts = Text("", 0, 0, 26);
        options.AddChild(zeroCounts);
        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", 16);
        options.AddChild(choices);

        var group = new ButtonGroup();
        var hide = Choice(false, group, out var hideHeading);
        var show = Choice(true, group, out var showHeading);
        choices.AddChild(hide);
        choices.AddChild(show);
        var done = new Button
        {
            Position = new Vector2(552, 798),
            Size = new Vector2(136, 42),
        };
        StyleButton(done);
        panel.AddChild(done);

        var locManager = LocManager.Instance;
        void RefreshLocalization()
        {
            var language = locManager.Language;
            string Localize(string key) => MapGuideLocalization.Get(key, language);

            title.Text = Localize("settings.title");
            gear.TooltipText = title.Text;
            popup.Title = title.Text;
            maximumScope.Text = Localize("settings.maximum_scope");
            allHeading.Text = Localize("settings.all_paths");
            accessibleHeading.Text = Localize("settings.accessible_paths");
            allPaths.TooltipText = Localize("settings.all_paths_tooltip");
            accessiblePaths.TooltipText = Localize("settings.accessible_paths_tooltip");
            zeroCounts.Text = Localize("settings.zero_counts");
            hideHeading.Text = Localize("settings.hide_zeroes");
            showHeading.Text = Localize("settings.show_zeroes");
            hide.TooltipText = Localize("settings.hide_zeroes_tooltip");
            show.TooltipText = Localize("settings.show_zeroes_tooltip");
            done.Text = Localize("settings.done");
            panel.Theme.DefaultFont = FontManager.GetSubstituteFont(language, FontType.Bold)
                ?? GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres");
        }

        RefreshLocalization();
        locManager.SubscribeToLocaleChange(RefreshLocalization);
        screen.TreeExiting += () => locManager.UnsubscribeToLocaleChange(RefreshLocalization);

        void Refresh()
        {
            allPaths.SetPressedNoSignal(!MapGuideSettings.AccessiblePathsOnly);
            accessiblePaths.SetPressedNoSignal(MapGuideSettings.AccessiblePathsOnly);
            hide.SetPressedNoSignal(!MapGuideSettings.ShowZeroes);
            show.SetPressedNoSignal(MapGuideSettings.ShowZeroes);
        }

        void Select(bool showZeroes)
        {
            MapGuideSettings.SetShowZeroes(showZeroes);
            Refresh();
        }

        void SelectScope(bool accessibleOnly)
        {
            MapGuideSettings.SetAccessiblePathsOnly(accessibleOnly);
            Refresh();
        }
        allPaths.Pressed += () => SelectScope(false);
        accessiblePaths.Pressed += () => SelectScope(true);
        hide.Pressed += () => Select(false);
        show.Pressed += () => Select(true);
        done.Pressed += popup.Hide;
        popup.CloseRequested += popup.Hide;
        popup.WindowInput += input =>
        {
            if (input.IsActionPressed("ui_cancel") || input is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                popup.SetInputAsHandled();
                popup.Hide();
            }
        };
        var restoreGearFocus = false;
        gear.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                restoreGearFocus = false;
            else if (input.IsActionPressed("ui_accept"))
                restoreGearFocus = true;
        };
        popup.PopupHide += () =>
        {
            if (!gear.IsInsideTree() || !gear.IsVisibleInTree())
                return;

            // Mouse users need the normal state back so hovering remains visible.
            // Restore navigation focus only when it was used to open the menu.
            if (restoreGearFocus)
                gear.GrabFocus();
            else
                gear.ReleaseFocus();
        };
        gear.Pressed += () =>
        {
            Refresh();
            var scale = screen.GetGlobalTransformWithCanvas().Scale.X;
            var available = screen.GetViewportRect().Size - new Vector2(32, 32);
            scale = Mathf.Min(scale, Mathf.Min(available.X / MenuSize.X, available.Y / MenuSize.Y));
            popup.PopupCentered(new Vector2I((int)(MenuSize.X * scale), (int)(MenuSize.Y * scale)));
            (MapGuideSettings.AccessiblePathsOnly ? accessiblePaths : allPaths).GrabFocus();
        };

        void OnVisibilityChanged()
        {
            if (!screen.IsVisibleInTree())
                popup.Hide();
        }
        screen.VisibilityChanged += OnVisibilityChanged;
        screen.TreeExiting += () => screen.VisibilityChanged -= OnVisibilityChanged;
    }

    private static Button Choice(bool showZeroes, ButtonGroup group, out Label heading)
    {
        var button = new Button
        {
            CustomMinimumSize = new Vector2(310, 280),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ToggleMode = true,
            ButtonGroup = group,
        };
        StyleButton(button);
        heading = Text("", 0, 14, 24);
        heading.Size = new Vector2(310, 34);
        heading.HorizontalAlignment = HorizontalAlignment.Center;
        button.AddChild(heading);
        var illustration = MapPointEncounterPreview.CreateIllustration(showZeroes);
        illustration.Position = new Vector2(101, 60);
        illustration.Scale = Vector2.One * 0.85f;
        button.AddChild(illustration);
        return button;
    }

    private static Button ScopeChoice(bool accessibleOnly, ButtonGroup group, out Label heading)
    {
        var button = new Button
        {
            CustomMinimumSize = new Vector2(310, 210),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ToggleMode = true,
            ButtonGroup = group,
        };
        StyleButton(button);
        heading = Text("", 10, 12, 24);
        heading.Size = new Vector2(290, 54);
        heading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        heading.HorizontalAlignment = HorizontalAlignment.Center;
        button.AddChild(heading);

        // Same fork in both cards: the player chose the left branch. The right
        // branch has a larger count but is no longer connected to their position.
        var ink = new Color("BFA16C");
        var excluded = new Color("647079");
        void Edge(Vector2 from, Vector2 to, Color color)
        {
            button.AddChild(new Line2D { Points = [from, to], Width = 3, DefaultColor = color });
        }
        Edge(new Vector2(155, 192), new Vector2(80, 151), ink);
        Edge(new Vector2(155, 192), new Vector2(230, 151), excluded);
        Edge(new Vector2(80, 151), new Vector2(80, 106), ink);
        Edge(new Vector2(230, 151), new Vector2(230, 106), excluded);
        button.AddChild(Text("▲", 67, 133, 28, "FFF1C8"));
        button.AddChild(Text("×", 218, 134, 28, "647079"));
        void Count(float x, string count, bool gold, bool faded)
        {
            var tile = new Control
            {
                Position = new Vector2(x - 44, 70),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Modulate = new Color(1f, 1f, 1f, faded ? 0.35f : 1f),
            };
            button.AddChild(tile);
            tile.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/map/map_legend.tres"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Size = new Vector2(96, 48),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            tile.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/map/icons/map_elite.tres"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Position = new Vector2(12, 8), Size = new Vector2(32, 32),
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            var label = Text(count, 48, 3, 30, gold ? "FFD36A" : "294667");
            if (gold)
            {
                label.AddThemeColorOverride("font_outline_color", new Color("594019"));
                label.AddThemeConstantOverride("outline_size", 4);
            }
            tile.AddChild(label);
        }
        Count(80, "2", accessibleOnly, false);
        Count(230, "3", !accessibleOnly, accessibleOnly);
        return button;
    }

    private static Label Text(string text, float x, float y, int size, string color = "F4E5C7")
    {
        var label = new Label
        {
            Text = text,
            Position = new Vector2(x, y),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    private static void StyleGearButton(Button button)
    {
        // Match the map's icon-only hover treatment without adding a frame.
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty
            {
                ContentMarginLeft = 8, ContentMarginRight = 8,
                ContentMarginTop = 8, ContentMarginBottom = 8,
            });

        button.AddThemeColorOverride("icon_normal_color", new Color("283642"));
        button.AddThemeColorOverride("icon_hover_color", new Color("506B7D"));
        button.AddThemeColorOverride("icon_focus_color", new Color("506B7D"));
        button.AddThemeColorOverride("icon_pressed_color", new Color("364956"));
        button.AddThemeColorOverride("icon_hover_pressed_color", new Color("364956"));
        button.AddThemeColorOverride("icon_disabled_color", new Color("647079"));

        Tween? hoverTween = null;
        var hovered = false;
        void RefreshScale()
        {
            hoverTween?.Kill();
            button.PivotOffset = button.Size / 2;
            hoverTween = button.CreateTween();
            hoverTween.TweenProperty(button, "scale",
                    Vector2.One * (hovered || button.HasFocus() ? 1.1f : 1f), 0.1)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        }

        button.Resized += () => button.PivotOffset = button.Size / 2;
        button.MouseEntered += () => { hovered = true; RefreshScale(); };
        button.MouseExited += () => { hovered = false; RefreshScale(); };
        button.FocusEntered += RefreshScale;
        button.FocusExited += RefreshScale;
        button.TreeExiting += () => hoverTween?.Kill();
    }

    private static void StyleButton(Button button)
    {
        button.AddThemeStyleboxOverride("normal", Box("283642", "647079", 1));
        button.AddThemeStyleboxOverride("hover", Box("364956", "DCC18A", 2));
        button.AddThemeStyleboxOverride("pressed", Box("3B493F", "FFD36A", 3));
        button.AddThemeStyleboxOverride("hover_pressed", Box("455449", "FFD36A", 3));
        button.AddThemeStyleboxOverride("focus", new StyleBoxFlat
        {
            BgColor = Colors.Transparent,
            BorderColor = new Color("FFF1C8"),
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
            ExpandMarginLeft = 3, ExpandMarginRight = 3, ExpandMarginTop = 3, ExpandMarginBottom = 3,
        });
        button.AddThemeColorOverride("font_color", new Color("F4E5C7"));
    }

    private static StyleBoxFlat Box(string background, string border, int width) => new()
    {
        BgColor = new Color(background),
        BorderColor = new Color(border),
        BorderWidthLeft = width, BorderWidthRight = width, BorderWidthTop = width, BorderWidthBottom = width,
        CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10,
        CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
        ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 8, ContentMarginBottom = 8,
    };
}
