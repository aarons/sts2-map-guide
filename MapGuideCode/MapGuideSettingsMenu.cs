using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace MapGuide.MapGuideCode;

internal static class MapGuideSettingsMenu
{
    private static readonly HashSet<ulong> TrackedScreens = [];
    private static readonly Vector2I MenuSize = new(1000, 760);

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
        gear.OffsetTop = -86;
        gear.OffsetRight = -52;
        gear.OffsetBottom = -38;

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
        var title = Text("", 32, 22, 32);
        panel.AddChild(title);
        panel.AddChild(new ColorRect
        {
            Position = new Vector2(32, 76),
            Size = new Vector2(MenuSize.X - 64, 1),
            Color = new Color("647079") { A = 0.5f },
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        // One feature at a time, with a fixed footer and no scrolling.
        var contentPanel = new Panel
        {
            Position = new Vector2(306, 100),
            Size = new Vector2(678, MenuSize.Y - 184),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        contentPanel.AddThemeStyleboxOverride("panel", Box("283642", "647079", 1));
        panel.AddChild(contentPanel);
        // Tabs overlap the panel border, opening the selected tab into its page.
        var navigation = new VBoxContainer
        {
            Position = new Vector2(32, 116),
            Size = new Vector2(276, 480),
        };
        navigation.AddThemeConstantOverride("separation", 4);
        panel.AddChild(navigation);
        var tabs = new List<Button>();
        var pages = new List<VBoxContainer>();
        var tabGroup = new ButtonGroup();
        var activeTab = 0;
        VBoxContainer Page(out Button tab)
        {
            var index = pages.Count;
            tab = new Button
            {
                CustomMinimumSize = new Vector2(276, 64),
                ToggleMode = true, ButtonGroup = tabGroup,
                Alignment = HorizontalAlignment.Left,
            };
            StyleTab(tab);
            navigation.AddChild(tab);
            tabs.Add(tab);
            var page = new VBoxContainer
            {
                Position = new Vector2(332, 124), Size = new Vector2(636, MenuSize.Y - 232),
                Visible = index == 0,
            };
            page.AddThemeConstantOverride("separation", 16);
            panel.AddChild(page);
            pages.Add(page);
            tab.Pressed += () =>
            {
                activeTab = index;
                for (var i = 0; i < pages.Count; i++)
                    pages[i].Visible = i == index;
            };
            return page;
        }
        Label Description(VBoxContainer page)
        {
            var label = Text("", 0, 0, 22, "C4CCD1");
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(636, 0);
            page.AddChild(label);
            return label;
        }
        var highlightPage = Page(out var highlightTab);
        var zeroPage = Page(out var zeroTab);
        var encounterPage = Page(out var encounterTab);
        var scopePage = Page(out var scopeTab);
        var encounterTitle = Text("", 0, 0, 28);
        encounterPage.AddChild(encounterTitle);
        var encounterDescription = Description(encounterPage);
        var encounterChoices = new GridContainer { Columns = 2 };
        encounterChoices.AddThemeConstantOverride("h_separation", 16);
        encounterChoices.AddThemeConstantOverride("v_separation", 8);
        encounterPage.AddChild(encounterChoices);
        (MapPointType Type, string Icon)[] encounters =
        [
            (MapPointType.Unknown, "unknown"), (MapPointType.Shop, "shop"),
            (MapPointType.Treasure, "chest"), (MapPointType.RestSite, "rest"),
            (MapPointType.Monster, "monster"), (MapPointType.Elite, "elite"),
        ];
        var encounterButtons = new List<CheckBox>();
        foreach (var (_, icon) in encounters)
        {
            var checkbox = new CheckBox
            {
                CustomMinimumSize = new Vector2(310, 48),
                Icon = GD.Load<Texture2D>($"res://images/atlases/ui_atlas.sprites/map/icons/map_{icon}.tres"),
                ExpandIcon = true,
            };
            checkbox.AddThemeConstantOverride("icon_max_width", 30);
            StyleButton(checkbox);
            encounterChoices.AddChild(checkbox);
            encounterButtons.Add(checkbox);
        }
        var allEncounters = new Button { CustomMinimumSize = new Vector2(0, 42) };
        StyleButton(allEncounters);
        encounterPage.AddChild(allEncounters);
        var filterExample = new Control { CustomMinimumSize = new Vector2(636, 168) };
        encounterPage.AddChild(filterExample);
        var filterIllustration = MapPointEncounterPreview.CreateFilterIllustration(out var refreshFilter);
        filterIllustration.Scale = Vector2.One * 0.7f;
        filterIllustration.Position = new Vector2((636 - filterIllustration.Size.X * 0.7f) / 2, 0);
        filterExample.AddChild(filterIllustration);
        var filterCaption = Text("", 48, 12, 22, "C4CCD1");
        filterCaption.Size = new Vector2(540, 150);
        filterCaption.HorizontalAlignment = HorizontalAlignment.Center;
        filterCaption.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        filterExample.AddChild(filterCaption);

        var highlightColor = Text("", 0, 0, 26);
        highlightPage.AddChild(highlightColor);
        var highlightDescription = Description(highlightPage);
        var highlightToggle = new CheckButton
        {
            CustomMinimumSize = new Vector2(0, 48),
            FocusMode = Control.FocusModeEnum.All,
        };
        StyleHighlightToggle(highlightToggle);
        highlightToggle.AddThemeIconOverride("checked", HighlightToggleIcon(true));
        highlightToggle.AddThemeIconOverride("unchecked", HighlightToggleIcon(false));
        highlightPage.AddChild(highlightToggle);
        var colorControls = new HBoxContainer();
        colorControls.AddThemeConstantOverride("separation", 12);
        highlightPage.AddChild(colorControls);
        var resetColor = new Button { Text = "↺", CustomMinimumSize = new Vector2(42, 42) };
        StyleButton(resetColor);
        resetColor.AddThemeFontSizeOverride("font_size", 26);
        colorControls.AddChild(resetColor);
        var colorSlider = new HSlider
        {
            MinValue = 0,
            MaxValue = MapGuideSettings.MaximumHighlightPosition,
            Step = 1,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(240, 48),
            FocusMode = Control.FocusModeEnum.All,
            // Wheel input should not accidentally change the color.
            Scrollable = false,
        };
        StyleColorSlider(colorSlider);
        colorControls.AddChild(colorSlider);
        var colorSwatch = new ColorRect
        {
            CustomMinimumSize = new Vector2(24, 24),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        colorControls.AddChild(colorSwatch);

        var highlightExample = new Control { CustomMinimumSize = new Vector2(636, 240) };
        highlightPage.AddChild(highlightExample);
        var highlightIllustration = MapPointEncounterPreview.CreateIllustration(false, out var refreshHighlight);
        highlightIllustration.Position = new Vector2((636 - highlightIllustration.Size.X) / 2, 24);
        highlightExample.AddChild(highlightIllustration);

        var maximumScope = Text("", 0, 0, 26);
        scopePage.AddChild(maximumScope);
        var scopeDescription = Description(scopePage);
        var scopeChoices = new HBoxContainer();
        scopeChoices.AddThemeConstantOverride("separation", 16);
        scopePage.AddChild(scopeChoices);
        var scopeGroup = new ButtonGroup();
        var accessiblePaths = ScopeChoice(true, scopeGroup, out var accessibleHeading, out var refreshAccessible);
        var allPaths = ScopeChoice(false, scopeGroup, out var allHeading, out var refreshAll);
        scopeChoices.AddChild(accessiblePaths);
        scopeChoices.AddChild(allPaths);
        var zeroCounts = Text("", 0, 0, 26);
        zeroPage.AddChild(zeroCounts);
        var zeroDescription = Description(zeroPage);
        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", 16);
        zeroPage.AddChild(choices);

        var group = new ButtonGroup();
        var show = Choice(true, group, out var showHeading, out var refreshShow);
        var hide = Choice(false, group, out var hideHeading, out var refreshHide);
        choices.AddChild(show);
        choices.AddChild(hide);

        var colorSaveTimer = new Godot.Timer { OneShot = true, WaitTime = 0.35 };
        popup.AddChild(colorSaveTimer);
        var colorDirty = false;
        var draggingColor = false;

        void SaveColor()
        {
            colorSaveTimer.Stop();
            if (colorDirty)
                colorDirty = MapGuideSettings.SaveHighlight() != Error.Ok;
        }
        colorSaveTimer.Timeout += SaveColor;
        screen.TreeExiting += SaveColor;

        var done = new Button
        {
            Position = new Vector2(MenuSize.X - 168, MenuSize.Y - 66),
            Size = new Vector2(136, 42),
        };
        StyleButton(done);
        panel.AddChild(done);
        // Left returns from the first option to its tab. Right and Tab use
        // Godot's normal focus search, which excludes hidden pages.
        Control[] firstOptions = [highlightToggle, show, encounterButtons[0], accessiblePaths];
        for (var i = 0; i < tabs.Count; i++)
        {
            tabs[i].FocusNeighborTop = tabs[i].GetPathTo(tabs[(i + tabs.Count - 1) % tabs.Count]);
            tabs[i].FocusNeighborBottom = tabs[i].GetPathTo(tabs[(i + 1) % tabs.Count]);
            firstOptions[i].FocusNeighborLeft = firstOptions[i].GetPathTo(tabs[i]);
        }
        Button[] accentButtons = [..encounterButtons, allEncounters, resetColor, accessiblePaths, allPaths, hide, show, done];

        var locManager = LocManager.Instance;
        void RefreshLocalization()
        {
            var language = locManager.Language;
            string Localize(string key) => MapGuideLocalization.Get(key, language);

            title.Text = Localize("settings.title");
            encounterTab.Text = encounterTitle.Text = Localize("settings.encounters");
            highlightTab.Text = Localize("settings.highlight_color");
            scopeTab.Text = Localize("settings.maximum_scope");
            zeroTab.Text = Localize("settings.zero_counts");
            encounterDescription.Text = Localize("settings.encounters_description");
            filterCaption.Text = Localize("settings.encounters_empty");
            string[] encounterNames = [Localize("settings.encounter_unknown"), Localize("settings.encounter_shop"),
                Localize("settings.encounter_treasure"), Localize("settings.encounter_rest"),
                Localize("settings.encounter_monster"), Localize("settings.encounter_elite")];
            for (var i = 0; i < encounterButtons.Count; i++)
                encounterButtons[i].Text = encounterNames[i];
            allEncounters.Text = Localize("settings.all_encounters");
            highlightDescription.Text = Localize("settings.highlight_description");
            scopeDescription.Text = Localize("settings.scope_description");
            zeroDescription.Text = Localize("settings.zero_description");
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
            highlightColor.Text = Localize("settings.highlight_color");
            colorSlider.TooltipText = Localize("settings.highlight_color_tooltip");
            highlightToggle.Text = Localize("settings.highlight_enabled");
            highlightToggle.TooltipText = Localize("settings.toggle_highlight_tooltip");
            resetColor.TooltipText = Localize("settings.reset_highlight_color_tooltip");
            done.Text = Localize("settings.done");
            panel.Theme.DefaultFont = FontManager.GetSubstituteFont(language, FontType.Bold)
                ?? GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres");
        }

        RefreshLocalization();
        locManager.SubscribeToLocaleChange(RefreshLocalization);
        screen.TreeExiting += () => locManager.UnsubscribeToLocaleChange(RefreshLocalization);

        void Refresh()
        {
            tabs[activeTab].SetPressedNoSignal(true);
            for (var i = 0; i < encounters.Length; i++)
                encounterButtons[i].SetPressedNoSignal(MapEncounterFilter.Includes(MapGuideSettings.EncounterMask, encounters[i].Type));
            allEncounters.Disabled = MapGuideSettings.EncounterMask == MapEncounterFilter.All;
            filterCaption.Visible = MapGuideSettings.EncounterMask == 0;
            var accent = MapGuideSettings.HighlightColor;
            foreach (var tab in tabs)
            {
                tab.AddThemeColorOverride("font_pressed_color", accent);
                tab.AddThemeColorOverride("font_hover_pressed_color", accent);
                tab.QueueRedraw();
            }
            foreach (var button in accentButtons)
                RefreshButtonAccent(button, accent);
            allPaths.SetPressedNoSignal(!MapGuideSettings.AccessiblePathsOnly);
            accessiblePaths.SetPressedNoSignal(MapGuideSettings.AccessiblePathsOnly);
            hide.SetPressedNoSignal(!MapGuideSettings.ShowZeroes);
            show.SetPressedNoSignal(MapGuideSettings.ShowZeroes);
            colorSlider.SetValueNoSignal(MapGuideSettings.HighlightPosition);
            colorSlider.Editable = MapGuideSettings.HighlightEnabled;
            colorSlider.Modulate = new Color(1f, 1f, 1f, MapGuideSettings.HighlightEnabled ? 1f : 0.35f);
            colorSwatch.Color = MapGuideSettings.HighlightColor;
            colorSwatch.Modulate = colorSlider.Modulate;
            highlightToggle.SetPressedNoSignal(MapGuideSettings.HighlightEnabled);
            refreshFilter();
            refreshHighlight();
            refreshAccessible();
            refreshAll();
            refreshHide();
            refreshShow();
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
        for (var i = 0; i < encounters.Length; i++)
        {
            var type = encounters[i].Type;
            encounterButtons[i].Toggled += included =>
            {
                MapGuideSettings.SetEncounterIncluded(type, included);
                Refresh();
            };
        }
        allEncounters.Pressed += () =>
        {
            MapGuideSettings.SetEncounterMask(MapEncounterFilter.All);
            Refresh();
        };
        allPaths.Pressed += () => SelectScope(false);
        accessiblePaths.Pressed += () => SelectScope(true);
        hide.Pressed += () => Select(false);
        show.Pressed += () => Select(true);
        highlightToggle.Toggled += enabled =>
        {
            MapGuideSettings.PreviewHighlightEnabled(enabled);
            colorDirty = true;
            Refresh();
            SaveColor();
        };
        colorSlider.ValueChanged += value =>
        {
            MapGuideSettings.PreviewHighlight((int)value);
            colorDirty = true;
            Refresh();
            if (!draggingColor)
                colorSaveTimer.Start();
        };
        colorSlider.DragStarted += () =>
        {
            draggingColor = true;
            colorSaveTimer.Stop();
        };
        colorSlider.DragEnded += _ =>
        {
            draggingColor = false;
            SaveColor();
        };
        resetColor.Pressed += () =>
        {
            MapGuideSettings.PreviewHighlight(MapGuideSettings.DefaultHighlightPosition);
            colorDirty = true;
            Refresh();
            SaveColor();
        };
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
            draggingColor = false;
            SaveColor();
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
            tabs[activeTab].GrabFocus();
        };

        void OnVisibilityChanged()
        {
            if (!screen.IsVisibleInTree())
                popup.Hide();
        }
        screen.VisibilityChanged += OnVisibilityChanged;
        screen.TreeExiting += () => screen.VisibilityChanged -= OnVisibilityChanged;
    }

    private static Button Choice(bool showZeroes, ButtonGroup group, out Label heading, out Action refresh)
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
        var illustration = MapPointEncounterPreview.CreateIllustration(showZeroes, out refresh);
        illustration.Position = new Vector2(101, 60);
        illustration.Scale = Vector2.One * 0.85f;
        button.AddChild(illustration);
        return button;
    }

    private static Button ScopeChoice(bool accessibleOnly, ButtonGroup group, out Label heading, out Action refresh)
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
        var counts = new List<(Label Label, bool IsMaximum)>();
        void Count(float x, string count, bool isMaximum, bool faded)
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
            var label = Text(count, 48, 3, 30);
            counts.Add((label, isMaximum));
            tile.AddChild(label);
        }
        Count(80, "2", accessibleOnly, false);
        Count(230, "3", !accessibleOnly, accessibleOnly);
        refresh = () =>
        {
            foreach (var (label, isMaximum) in counts)
                MapPointEncounterPreview.StyleCount(label, isMaximum);
        };
        refresh();
        return button;
    }

    private static void StyleColorSlider(HSlider slider)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, MapGuideSettings.ColorAtPosition(0));
        gradient.SetColor(1, MapGuideSettings.ColorAtPosition(MapGuideSettings.MaximumHighlightPosition));
        // Sample each hue so the track matches the actual count color, including gold.
        for (var position = 1; position < MapGuideSettings.MaximumHighlightPosition; position++)
            gradient.AddPoint(position / (float)MapGuideSettings.MaximumHighlightPosition,
                MapGuideSettings.ColorAtPosition(position));
        slider.AddThemeStyleboxOverride("slider", new StyleBoxTexture
        {
            Texture = new GradientTexture2D { Gradient = gradient, Width = 720, Height = 12 },
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
        });
        // Preserve the full spectrum on both sides of the native slider thumb.
        slider.AddThemeStyleboxOverride("grabber_area", new StyleBoxEmpty());
        slider.AddThemeStyleboxOverride("grabber_area_highlight", new StyleBoxEmpty());
        // Same dimensions in every state keep the native drag range stable.
        // The entire 48px-high control accepts clicks, including above/below the track.
        slider.AddThemeIconOverride("grabber", SliderThumb("F4E5C7", false));
        slider.AddThemeIconOverride("grabber_highlight", SliderThumb("FFFFFF", true));
        slider.AddThemeIconOverride("grabber_disabled", SliderThumb("A6ADB2", false));
        slider.AddThemeConstantOverride("center_grabber", 0);
    }

    private static Texture2D HighlightToggleIcon(bool enabled)
    {
        var svg = $$"""
            <svg xmlns="http://www.w3.org/2000/svg" width="64" height="36" viewBox="0 0 64 36">
              <rect x="2" y="4" width="60" height="28" rx="14" fill="#{{(enabled ? "FFD36A" : "647079")}}"/>
              <circle cx="{{(enabled ? 48 : 16)}}" cy="18" r="10" fill="#{{(enabled ? "202B35" : "F4E5C7")}}"/>
            </svg>
            """;
        using var image = new Image();
        image.LoadSvgFromString(svg);
        return ImageTexture.CreateFromImage(image);
    }

    private static Texture2D SliderThumb(string fill, bool highlighted)
    {
        var svg = $$"""
            <svg xmlns="http://www.w3.org/2000/svg" width="36" height="44" viewBox="0 0 36 44">
              <rect x="1" y="1" width="34" height="42" rx="9" fill="#202B35"/>
              <rect x="4" y="4" width="28" height="36" rx="6" fill="#{{fill}}"/>
              <path d="M18 12v20" stroke="#202B35" stroke-width="{{(highlighted ? 4 : 2)}}" stroke-linecap="round"/>
            </svg>
            """;
        using var image = new Image();
        image.LoadSvgFromString(svg);
        return ImageTexture.CreateFromImage(image);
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

    private static void StyleTab(Button tab)
    {
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            var selected = state is "pressed" or "hover_pressed";
            var background = selected ? "283642" : state == "hover" ? "24313C" : "202B3500";
            var style = Box(background, "647079", selected ? 1 : 0);
            style.BorderWidthRight = 0;
            style.CornerRadiusTopRight = 0;
            style.CornerRadiusBottomRight = 0;
            style.ContentMarginLeft = 20;
            style.ContentMarginRight = 20;
            tab.AddThemeStyleboxOverride(state, style);
        }
        tab.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        tab.Draw += () =>
        {
            // Keep the selected tab marked while its page has focus, and retain a keyboard focus cue.
            if (tab.ButtonPressed || tab.HasFocus())
                tab.DrawLine(new Vector2(2, 14), new Vector2(2, tab.Size.Y - 14),
                    MapGuideSettings.HighlightColor, 3, true);
        };
        tab.AddThemeColorOverride("font_color", new Color("C4CCD1"));
        tab.AddThemeColorOverride("font_hover_color", new Color("F4E5C7"));
    }

    private static void StyleHighlightToggle(CheckButton toggle)
    {
        // Keep one quiet border; the switch itself communicates the on/off state.
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
            toggle.AddThemeStyleboxOverride(state, Box("283642", "647079", 1));
        toggle.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        foreach (var state in new[] { "font_color", "font_pressed_color" })
            toggle.AddThemeColorOverride(state, new Color("F4E5C7"));
        // Show hover and keyboard/controller focus through the label, without another box.
        foreach (var state in new[] { "font_hover_color", "font_hover_pressed_color", "font_focus_color" })
            toggle.AddThemeColorOverride(state, Colors.White);
    }

    private static void StyleButton(Button button)
    {
        button.AddThemeStyleboxOverride("normal", Box("283642", "647079", 1));
        button.AddThemeStyleboxOverride("hover", Box("364956", "DCC18A", 2));
        button.AddThemeStyleboxOverride("disabled", Box("202B35", "46535D", 1));
        button.AddThemeStyleboxOverride("pressed", Box("3B493F", "FFD36A", 3));
        button.AddThemeStyleboxOverride("hover_pressed", Box("455449", "FFD36A", 3));
        // A distinct inner border keeps keyboard/controller focus visible on every tab and option.
        var focus = Box("202B3500", "F4E5C7", 2);
        focus.ExpandMarginLeft = -5;
        focus.ExpandMarginRight = -5;
        focus.ExpandMarginTop = -5;
        focus.ExpandMarginBottom = -5;
        button.AddThemeStyleboxOverride("focus", focus);
        button.AddThemeColorOverride("font_color", new Color("F4E5C7"));
    }

    private static void RefreshButtonAccent(Button button, Color accent)
    {
        var normal = (StyleBoxFlat)button.GetThemeStylebox("normal");
        var hover = (StyleBoxFlat)button.GetThemeStylebox("hover");
        var pressed = (StyleBoxFlat)button.GetThemeStylebox("pressed");
        var hoverPressed = (StyleBoxFlat)button.GetThemeStylebox("hover_pressed");
        normal.BorderColor = new Color("647079").Lerp(accent, 0.3f);
        hover.BorderColor = accent.Lerp(Colors.White, 0.2f);
        pressed.BorderColor = accent;
        hoverPressed.BorderColor = accent;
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
