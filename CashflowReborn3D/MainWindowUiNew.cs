using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CashflowReborn3D
{
    public partial class MainWindow
    {
        internal enum MenuKind
        {
            None,
            Inventory,
            Shop,
            Prestige,
            Upgrades,
            Settings,
            Admin
        }

        private Button btnInventoryTab, btnShopTab, btnPrestige, btnUpgradeTab, btnSettingsTab, btnAdminTab;

        private WindowsFormsHost menuHost;
        private System.Windows.Forms.WebBrowser menuBrowser;
        private MenuBridge menuBridge;
        private MenuKind currentPanel = MenuKind.None;

        private void BuildUiNew()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Content = root;

            Grid main = new Grid();
            root.Children.Add(main);

            // Menu buttons float over the world on the right edge instead of
            // sitting inside a dark header strip.
            StackPanel tabs = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 12, 12, 0)
            };
            btnInventoryTab = MakeTabButton(Loc.T("Инвентарь [I]", "Inventory [I]"));
            btnShopTab = MakeTabButton(Loc.T("Магазин [B]", "Shop [B]"));
            btnPrestige = MakeTabButton(Loc.T("Престиж [P]", "Prestige [P]"));
            btnUpgradeTab = MakeTabButton(Loc.T("Прокачка [U]", "Upgrades [U]"));
            btnSettingsTab = MakeTabButton(Loc.T("Настройки", "Settings"));
            btnAdminTab = MakeTabButton(Loc.T("Админ [6]", "Admin [6]"));
            tabs.Children.Add(btnInventoryTab);
            tabs.Children.Add(btnShopTab);
            tabs.Children.Add(btnPrestige);
            tabs.Children.Add(btnUpgradeTab);
            tabs.Children.Add(btnSettingsTab);
            tabs.Children.Add(btnAdminTab);
            Panel.SetZIndex(tabs, 5);
            main.Children.Add(tabs);

            Border center = new Border();
            center.Background = new SolidColorBrush(Color.FromRgb(135, 206, 235));
            Grid sceneGrid = new Grid();
            sceneGrid.ClipToBounds = true;
            viewport = new Viewport3D();
            viewport.ClipToBounds = true;
            viewport.Focusable = true;
            sceneGrid.Children.Add(viewport);
            center.Child = sceneGrid;
            main.Children.Add(center);

            // All overlay panels are rendered by one offline WebBrowser control.
            // It stays collapsed while the player walks around, so it never
            // steals camera input.
            menuBridge = new MenuBridge(this);
            menuBrowser = new System.Windows.Forms.WebBrowser();
            menuBrowser.Dock = System.Windows.Forms.DockStyle.Fill;
            menuBrowser.IsWebBrowserContextMenuEnabled = false;
            menuBrowser.ScriptErrorsSuppressed = true;
            menuBrowser.AllowWebBrowserDrop = false;
            menuBrowser.WebBrowserShortcutsEnabled = false;
            menuBrowser.ObjectForScripting = menuBridge;
            menuBrowser.Navigating += delegate(object s, System.Windows.Forms.WebBrowserNavigatingEventArgs e)
            {
                if (e.Url != null && !e.Url.IsFile && e.Url.Scheme != "about") e.Cancel = true;
            };
            menuHost = new WindowsFormsHost();
            menuHost.Child = menuBrowser;
            // The panel occupies only the left strip of the world, so the rest
            // of the 3D view stays visible while a menu is open.
            menuHost.HorizontalAlignment = HorizontalAlignment.Left;
            menuHost.VerticalAlignment = VerticalAlignment.Stretch;
            menuHost.Width = 420;
            menuHost.SizeChanged += delegate(object s, SizeChangedEventArgs e)
            {
                if (menuHost.Visibility == Visibility.Visible) ResizeMenuBrowser();
            };
            menuHost.Visibility = Visibility.Collapsed;
            Panel.SetZIndex(menuHost, 10);
            main.Children.Add(menuHost);

            btnInventoryTab.Click += delegate(object s, RoutedEventArgs e) { OpenPanel(MenuKind.Inventory); };
            btnShopTab.Click += delegate(object s, RoutedEventArgs e) { OpenPanel(MenuKind.Shop); };
            btnPrestige.Click += delegate(object s, RoutedEventArgs e) { OpenPanel(MenuKind.Prestige); };
            btnUpgradeTab.Click += delegate(object s, RoutedEventArgs e) { OpenPanel(MenuKind.Upgrades); };
            btnSettingsTab.Click += delegate(object s, RoutedEventArgs e) { OpenPanel(MenuKind.Settings); };
            btnAdminTab.Click += delegate(object s, RoutedEventArgs e) { OpenPanel(MenuKind.Admin); };

            toastBorder = new Border();
            toastBorder.Background = new SolidColorBrush(Color.FromArgb(235, 28, 44, 26));
            toastBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(150, 205, 105));
            toastBorder.BorderThickness = new Thickness(1);
            toastBorder.CornerRadius = new CornerRadius(2);
            toastBorder.Padding = new Thickness(14, 8, 14, 8);
            toastBorder.HorizontalAlignment = HorizontalAlignment.Center;
            toastBorder.VerticalAlignment = VerticalAlignment.Top;
            toastBorder.Margin = new Thickness(0, 18, 0, 0);
            toastBorder.Opacity = 0;
            toastBorder.IsHitTestVisible = false;
            toastText = MakeText("", 15, Color.FromRgb(230, 255, 240), true);
            toastBorder.Child = toastText;
            Panel.SetZIndex(toastBorder, 20);
            main.Children.Add(toastBorder);

            // Compact read-only stat chip instead of a full-width bottom bar.
            Button statsButton = new Button();
            statsButton.IsEnabled = false;
            statsButton.Focusable = false;
            statsButton.HorizontalAlignment = HorizontalAlignment.Left;
            statsButton.VerticalAlignment = VerticalAlignment.Bottom;
            statsButton.Margin = new Thickness(12, 0, 0, 12);
            lblStats = MakeText("", 11, Color.FromRgb(232, 246, 216), true);
            lblStats.TextAlignment = TextAlignment.Center;
            statsButton.Content = lblStats;
            ControlTemplate chipTemplate = new ControlTemplate(typeof(Button));
            FrameworkElementFactory chipBorder = new FrameworkElementFactory(typeof(Border));
            chipBorder.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(200, 22, 30, 21)));
            chipBorder.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromArgb(210, 104, 126, 74)));
            chipBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            chipBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            chipBorder.SetValue(Border.PaddingProperty, new Thickness(10, 6, 10, 6));
            FrameworkElementFactory chipText = new FrameworkElementFactory(typeof(ContentPresenter));
            chipText.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            chipText.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            chipBorder.AppendChild(chipText);
            chipTemplate.VisualTree = chipBorder;
            statsButton.Template = chipTemplate;
            Panel.SetZIndex(statsButton, 6);
            main.Children.Add(statsButton);

            btnLang = MakeButton(Loc.T("RU", "EN"), 10);
            btnLang.Width = 42;
            btnLang.Height = 24;
            btnLang.HorizontalAlignment = HorizontalAlignment.Right;
            btnLang.VerticalAlignment = VerticalAlignment.Bottom;
            btnLang.Margin = new Thickness(0, 0, 12, 12);
            btnLang.Click += delegate(object s, RoutedEventArgs e) { LanguageChanged(); };
            Panel.SetZIndex(btnLang, 6);
            main.Children.Add(btnLang);

            RefreshTabHighlight();
        }

        private static Button MakeTabButton(string text)
        {
            Button b = MakeButton(text, 10);
            b.Width = 118;
            b.Height = 26;
            b.Margin = new Thickness(0, 0, 0, 4);
            b.Padding = new Thickness(6, 2, 6, 2);
            return b;
        }

        internal void OpenPanel(MenuKind kind)
        {
            if (currentPanel == kind)
            {
                ClosePanels();
                return;
            }
            SetPanel(kind);
        }

        internal void SetPanel(MenuKind kind)
        {
            currentPanel = kind;
            menuHost.Visibility = Visibility.Visible;
            menuHost.UpdateLayout();
            ResizeMenuBrowser();
            RenderMenu();
            RefreshTabHighlight();
        }

        private void ResizeMenuBrowser()
        {
            if (menuBrowser == null || menuHost == null) return;
            int w = Math.Max(1, (int)Math.Ceiling(menuHost.ActualWidth));
            int h = Math.Max(1, (int)Math.Ceiling(menuHost.ActualHeight));
            if (w > 1 && h > 1 && (menuBrowser.Width != w || menuBrowser.Height != h))
                menuBrowser.SetBounds(0, 0, w, h);
        }

        internal void ClosePanels()
        {
            currentPanel = MenuKind.None;
            if (menuHost != null)
            {
                menuHost.Visibility = Visibility.Collapsed;
                try { menuBrowser.DocumentText = "<html><body></body></html>"; }
                catch { }
            }
            RefreshTabHighlight();
            if (viewport != null && viewport.IsLoaded) viewport.Focus();
        }

        internal bool IsPanelOpen()
        {
            return currentPanel != MenuKind.None;
        }

        private void RefreshTabHighlight()
        {
            SetTabActive(btnInventoryTab, currentPanel == MenuKind.Inventory);
            SetTabActive(btnShopTab, currentPanel == MenuKind.Shop);
            SetTabActive(btnPrestige, currentPanel == MenuKind.Prestige);
            SetTabActive(btnUpgradeTab, currentPanel == MenuKind.Upgrades);
            SetTabActive(btnSettingsTab, currentPanel == MenuKind.Settings);
            SetTabActive(btnAdminTab, currentPanel == MenuKind.Admin);
        }

        private static void SetTabActive(Button b, bool active)
        {
            if (b == null) return;
            b.Background = active
                ? new LinearGradientBrush(Color.FromArgb(235, 126, 162, 94), Color.FromArgb(235, 88, 118, 66), 90)
                : new LinearGradientBrush(Color.FromArgb(190, 70, 92, 58), Color.FromArgb(190, 46, 62, 40), 90);
        }
    }
}
