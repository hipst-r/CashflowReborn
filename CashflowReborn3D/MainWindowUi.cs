using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace CashflowReborn3D
{
    public partial class MainWindow : Window
    {
        private static readonly FontFamily GameFont = LoadGameFont();

        private static FontFamily LoadGameFont()
        {
            try
            {
                string dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fonts");
                if (System.IO.Directory.Exists(dir))
                {
                    Uri baseUri = new Uri(dir + System.IO.Path.DirectorySeparatorChar);
                    return new FontFamily(baseUri, "./#Roboto");
                }
            }
            catch { }
            return new FontFamily("Roboto");
        }

        private GameModel model;
        private Scene3D scene;
        private Viewport3D viewport;
        private DispatcherTimer timer;

        private TextBlock lblStats;
        private Button btnLang;
        private bool langLoading;
        private Border toastBorder;
        private TextBlock toastText;
        private DateTime toastUntil = DateTime.MinValue;
        private int selectedType = 0;

        private HashSet<Key> keys = new HashSet<Key>();
        private DateTime lastMove;
        private DateTime lastLogic;
        private DateTime lastSave;
        private double playerX;
        private double playerZ;
        private double playerY;
        private double playerVY;
        private bool grounded = true;
        private double playerAngle;
        private double moveVX;
        private double moveVZ;
        private bool placing;
        private int placingType;

        private Point dragStart;
        private Point dragLast;
        private Point lastMouse;
        private bool hasMouse;
        private bool dragging;
        private MouseButton dragButton;

        private bool soundEnabled = true;
        private string saveStatusText = "";
        private int menuScroll;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public MainWindow()
        {
            Title = "Cashflow Reborn 3D";
            Width = 1440;
            Height = 860;
            MinWidth = 1000;
            MinHeight = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(11, 14, 22));
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            lastSave = DateTime.Now;
            lastMove = DateTime.Now;
            lastLogic = DateTime.Now;

            BuildUiNew();
            LoadGame();
            soundEnabled = model.Sound;
            AudioFx.Enabled = soundEnabled;
            playerX = model.PlayerX;
            playerZ = model.PlayerZ;
            playerY = model.HasGen((int)Math.Floor(playerX), (int)Math.Floor(playerZ)) ? GenTop : 0;
            playerVY = 0;
            grounded = true;
            lastMove = DateTime.Now;
            lastLogic = lastMove;
            lastSave = lastMove;

            scene = new Scene3D(viewport);
            scene.SetCamera(model.CameraTheta, model.CameraPhi, model.CameraRadius);
            scene.SetPlayer(playerX, playerZ, playerY, playerAngle);
            AttachInput();

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(16);
            timer.Tick += TimerTick;
            timer.Start();

            Closed += delegate(object s, EventArgs e)
            {
                if (timer != null) timer.Stop();
                SaveGame(false);
            };
            UpdateUi();
            UpdateSaveStatus();
        }

        private static TextBlock MakeText(string text, int size, Color color, bool bold)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontSize = size;
            tb.Foreground = new SolidColorBrush(color);
            tb.FontWeight = bold ? FontWeights.Bold : FontWeights.Normal;
            tb.FontFamily = GameFont;
            tb.TextTrimming = TextTrimming.CharacterEllipsis;
            return tb;
        }

        private static Button MakeButton(string text, int size)
        {
            Button b = new Button();
            b.Content = text;
            b.FontSize = size;
            b.FontFamily = GameFont;
            b.FontWeight = FontWeights.SemiBold;
            b.Foreground = new SolidColorBrush(Color.FromRgb(244, 250, 226));
            b.Background = new LinearGradientBrush(Color.FromRgb(70, 92, 58), Color.FromRgb(46, 62, 40), 90);
            b.BorderBrush = new SolidColorBrush(Color.FromRgb(154, 186, 102));
            b.BorderThickness = new Thickness(1);
            b.Padding = new Thickness(8, 4, 8, 4);
            b.Margin = new Thickness(3);
            b.Cursor = Cursors.Hand;

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "FlatButtonBorder";
            border.SetBinding(Border.BackgroundProperty,
                new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.SetBinding(Border.BorderBrushProperty,
                new System.Windows.Data.Binding("BorderBrush") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.SetBinding(Border.BorderThicknessProperty,
                new System.Windows.Data.Binding("BorderThickness") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hover = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty,
                new LinearGradientBrush(Color.FromRgb(100, 132, 78), Color.FromRgb(68, 92, 54), 90), "FlatButtonBorder"));
            template.Triggers.Add(hover);
            Trigger pressed = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressed.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(Color.FromRgb(126, 162, 94)), "FlatButtonBorder"));
            template.Triggers.Add(pressed);

            b.Template = template;
            return b;
        }
    }
}
