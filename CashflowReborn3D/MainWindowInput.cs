using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace CashflowReborn3D
{
    public partial class MainWindow
    {
        private const double Gravity = 22.0;
        // sqrt(2 * Gravity * 2 blocks): the feet rise exactly two blocks.
        private const double JumpSpeed = 9.38083151964686;
        // Top of the generator cap plus the note slab resting on it.
        private const double GenTop = 1.10;
        // The player footprint is 1.05 x 1.05; it doubles as the foot hitbox.
        private const double FootHalf = 0.525;
        // The cell currently shown by the placement preview. Clicking uses this
        // exact cell so the generator lands where the cursor saw the preview.
        private int previewX = -1;
        private int previewZ = -1;

        private bool Typing()
        {
            object f = Keyboard.FocusedElement;
            return f is TextBox || f is ComboBox;
        }

        private void AttachInput()
        {
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    if (placing)
                    {
                        CancelPlacement();
                        e.Handled = true;
                        return;
                    }
                    if (IsPanelOpen())
                    {
                        ClosePanels();
                        viewport.Focus();
                        e.Handled = true;
                        return;
                    }
                }
                if (Typing()) return;
                if (!e.IsRepeat)
                {
                    if (e.Key == Key.I) { CancelPlacement(); OpenPanel(MenuKind.Inventory); e.Handled = true; return; }
                    if (e.Key == Key.B) { CancelPlacement(); OpenPanel(MenuKind.Shop); e.Handled = true; return; }
                    if (e.Key == Key.P) { CancelPlacement(); OpenPanel(MenuKind.Prestige); e.Handled = true; return; }
                    if (e.Key == Key.U) { CancelPlacement(); OpenPanel(MenuKind.Upgrades); e.Handled = true; return; }
                    if (e.Key == Key.F8)
                    {
                        bool on = !App.ReadSoftware();
                        App.SetSoftware(on);
                        AudioFx.Play("toggle");
                        ShowToast(on
                            ? Loc.T("Мягкий рендер — после перезапуска", "Software render — after restart")
                            : Loc.T("Быстрый рендер — после перезапуска", "Fast render — after restart"),
                            Color.FromRgb(150, 220, 255));
                        e.Handled = true;
                        return;
                    }
                    if (e.Key == Key.Space && !IsPanelOpen() && !placing && grounded)
                    {
                        playerVY = JumpSpeed;
                        grounded = false;
                        e.Handled = true;
                        return;
                    }
                    if (e.Key == Key.R && !IsPanelOpen() && !placing && scene != null)
                    {
                        scene.ResetCamera();
                        ShowToast(Loc.T("Камера сброшена", "Camera reset"), Color.FromRgb(190, 235, 255));
                        e.Handled = true;
                        return;
                    }
                    if (IsPanelOpen() && e.Key >= Key.D1 && e.Key <= Key.D6)
                    {
                        MenuOpenTab((int)e.Key - (int)Key.D0);
                        e.Handled = true;
                        return;
                    }
                }
                if (IsPanelOpen() || placing) { e.Handled = true; return; }
                if (e.Key == Key.T && !e.IsRepeat) TakeNearest();
                if (e.Key == Key.W || e.Key == Key.A || e.Key == Key.S || e.Key == Key.D) keys.Add(e.Key);
                e.Handled = true;
            };
            KeyUp += delegate(object s, KeyEventArgs e)
            {
                keys.Remove(e.Key);
            };
            viewport.PreviewMouseLeftButtonDown += ViewMouseDown;
            viewport.PreviewMouseRightButtonDown += ViewMouseDown;
            viewport.PreviewMouseLeftButtonUp += LeftUp;
            viewport.PreviewMouseRightButtonUp += RightUp;
            viewport.MouseMove += ViewMouseMove;
            viewport.MouseLeave += delegate(object s, MouseEventArgs e)
            {
                hasMouse = false;
                if (scene != null) scene.HidePlacement();
            };
            viewport.MouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                if (scene != null) scene.Zoom(e.Delta);
                e.Handled = true;
            };
            Loaded += delegate(object s, RoutedEventArgs e) { viewport.Focus(); };
        }

        private void ViewMouseDown(object sender, MouseButtonEventArgs e)
        {
            // With no dark backdrop, a click on the visible world closes the
            // side panel instead of starting a camera drag.
            if (IsPanelOpen() && !placing)
            {
                ClosePanels();
                e.Handled = true;
                return;
            }
            dragStart = e.GetPosition(viewport);
            dragLast = dragStart;
            dragging = true;
            dragButton = e.ChangedButton;
            viewport.CaptureMouse();
        }

        private void ViewMouseMove(object sender, MouseEventArgs e)
        {
            if (scene == null) return;
            Point p = e.GetPosition(viewport);
            lastMouse = p;
            hasMouse = true;
            if (placing && !dragging)
            {
                int tx, tz;
                if (scene.TryPickPlacement(p, out tx, out tz) && !model.HasGen(tx, tz))
                {
                    scene.ShowPlacement(tx, tz);
                    previewX = tx;
                    previewZ = tz;
                }
                else
                {
                    scene.HidePlacement();
                    previewX = -1;
                    previewZ = -1;
                }
                return;
            }
            if (!dragging) return;
            double dx = p.X - dragLast.X;
            double dy = p.Y - dragLast.Y;
            dragLast = p;
            if (dragButton == MouseButton.Left && Mouse.LeftButton == MouseButtonState.Pressed) scene.Rotate(dx, dy);
            else if (dragButton == MouseButton.Right && Mouse.RightButton == MouseButtonState.Pressed) scene.Rotate(dx, dy);
        }

        private void LeftUp(object sender, MouseButtonEventArgs e)
        {
            if (scene == null) return;
            Point p = e.GetPosition(viewport);
            bool moved = dragging && Math.Abs(p.X - dragStart.X) + Math.Abs(p.Y - dragStart.Y) > 5;
            if (dragging)
            {
                dragging = false;
                if (viewport.IsMouseCaptured) viewport.ReleaseMouseCapture();
            }
            if (placing)
            {
                if (!moved) PlaceAtMouse(p);
                return;
            }
            if (moved) return;
            bool isGen;
            string cell = scene.HitTest(p, out isGen);
            if (isGen && cell != null)
            {
                AudioFx.Play("click");
                ShowToast(Loc.T("Наступи на нотку, чтобы собрать доллары", "Step on the note to collect dollars"), Color.FromRgb(190, 235, 255));
            }
        }

        private void RightUp(object sender, MouseButtonEventArgs e)
        {
            if (scene == null) return;
            if (placing)
            {
                dragging = false;
                if (viewport.IsMouseCaptured) viewport.ReleaseMouseCapture();
                CancelPlacement();
                e.Handled = true;
                return;
            }
            if (!dragging) return;
            Point p = e.GetPosition(viewport);
            bool moved = Math.Abs(p.X - dragStart.X) + Math.Abs(p.Y - dragStart.Y) > 5;
            dragging = false;
            if (viewport.IsMouseCaptured) viewport.ReleaseMouseCapture();
            if (moved) return;

            bool isGen;
            string cell = scene.HitTest(p, out isGen);
            if (!isGen || cell == null) return;
            int x, z;
            ParseCell(cell, out x, out z);
            Gen3D g = model.GetGen(x, z);
            if (g == null) return;
            AudioFx.Play("click");

            ContextMenu menu = new ContextMenu();
            menu.Background = new SolidColorBrush(Color.FromRgb(28, 34, 50));
            menu.Foreground = new SolidColorBrush(Color.FromRgb(230, 240, 255));
            menu.BorderBrush = new SolidColorBrush(Color.FromRgb(70, 95, 130));
            MenuItem take = new MenuItem();
            take.Header = Loc.T("Забрать в инвентарь", "Take to inventory");
            take.Click += delegate(object s2, RoutedEventArgs e2) { model.TakeToInventory(x, z); RefreshAll(); };
            MenuItem sell = new MenuItem();
            sell.Header = Loc.T("Продать за ", "Sell for ") + GameModel.N(model.Cost(g.Type) * 0.5 + model.PendingDollars(g));
            sell.Click += delegate(object s2, RoutedEventArgs e2) { model.Sell(x, z); RefreshAll(); };
            menu.Items.Add(take);
            menu.Items.Add(sell);
            viewport.ContextMenu = menu;
            menu.PlacementTarget = viewport;
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
            e.Handled = true;
        }

        private static void ParseCell(string cell, out int x, out int z)
        {
            x = z = 0;
            string[] p = cell.Split(',');
            if (p.Length >= 3)
            {
                x = GameModel.ParseInt(p[0]);
                z = GameModel.ParseInt(p[2]);
            }
        }

        private void TimerTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            double dt = now.Subtract(lastMove).TotalSeconds;
            if (dt < 0) dt = 0;
            if (dt > 0.1) dt = 0.1;
            lastMove = now;

            UpdateMovement(dt);
            UpdateVertical(dt);
            CollectUnderFoot();

            double speed = Math.Sqrt(moveVX * moveVX + moveVZ * moveVZ);
            scene.SetPlayer(playerX, playerZ, playerY, playerAngle, speed, now.Ticks / 10000000.0);
            scene.RefreshGens(model);
            scene.UpdateNotes(model);
            scene.UpdateGenEffects(now.Ticks / 10000000.0, dt);
            scene.UpdateBursts(dt);

            if (placing && !dragging && hasMouse)
            {
                int tx, tz;
                if (scene.TryPickPlacement(lastMouse, out tx, out tz) && !model.HasGen(tx, tz))
                {
                    scene.ShowPlacement(tx, tz);
                    previewX = tx;
                    previewZ = tz;
                }
                else
                {
                    scene.HidePlacement();
                    previewX = -1;
                    previewZ = -1;
                }
            }

            double logicDt = now.Subtract(lastLogic).TotalSeconds;
            if (logicDt >= 0.1)
            {
                if (logicDt > 0.5) logicDt = 0.5;
                lastLogic = now;
                model.TickNotes(now);
                model.PlayerX = playerX;
                model.PlayerZ = playerZ;
                UpdateUi();
            }

            if (now.Subtract(lastSave).TotalSeconds >= 20)
            {
                lastSave = now;
                SaveGame(false);
            }

            if (toastUntil != DateTime.MinValue && now > toastUntil)
            {
                toastBorder.Opacity -= 0.07;
                if (toastBorder.Opacity <= 0)
                {
                    toastBorder.Opacity = 0;
                    toastUntil = DateTime.MinValue;
                }
            }
        }

        private void UpdateMovement(double dt)
        {
            if (scene == null || dt <= 0) return;
            if (Typing() || IsPanelOpen() || placing)
            {
                moveVX *= 0.75;
                moveVZ *= 0.75;
                return;
            }

            double fw = keys.Contains(Key.W) ? 1 : 0;
            fw -= keys.Contains(Key.S) ? 1 : 0;
            double st = keys.Contains(Key.D) ? 1 : 0;
            st -= keys.Contains(Key.A) ? 1 : 0;

            double targetVX = 0, targetVZ = 0;
            if (fw != 0 || st != 0)
            {
                Vector3D mv = scene.ForwardHorizontal() * fw + scene.RightHorizontal() * st;
                mv.Normalize();
                const double speed = 5.6;
                targetVX = mv.X * speed;
                targetVZ = mv.Z * speed;
            }

            double smooth = 1.0 - Math.Exp(-13.0 * dt);
            moveVX += (targetVX - moveVX) * smooth;
            moveVZ += (targetVZ - moveVZ) * smooth;

            if (moveVX * moveVX + moveVZ * moveVZ < 0.0004) return;

            double wanted = Math.Atan2(moveVX, moveVZ) * 180.0 / Math.PI;
            playerAngle = LerpAngle(playerAngle, wanted, 1.0 - Math.Exp(-11.0 * dt));
            TryMove(moveVX * dt, moveVZ * dt);
        }

        private static double LerpAngle(double from, double to, double t)
        {
            double d = ((to - from + 540.0) % 360.0) - 180.0;
            return from + d * t;
        }

        private void UpdateVertical(double dt)
        {
            Gen3D under = GenUnderFoot();
            if (grounded)
            {
                // Walking off a generator makes the player fall back to earth.
                if (playerY > 0.01 && under == null)
                {
                    grounded = false;
                    playerVY = 0;
                }
                return;
            }

            double startY = playerY;
            playerVY -= Gravity * dt;
            playerY += playerVY * dt;

            // Land on the note slab when descending onto a generator.
            if (playerVY <= 0 && startY >= GenTop && playerY <= GenTop && under != null)
            {
                playerY = GenTop;
                playerVY = 0;
                grounded = true;
                return;
            }

            if (playerY <= 0)
            {
                playerY = 0;
                playerVY = 0;
                grounded = true;
            }
        }

        private void TryMove(double dx, double dz)
        {
            double nx = Math.Max(0.45, Math.Min(99.55, playerX + dx));
            if (!Blocked(nx, playerZ)) playerX = nx;
            double nz = Math.Max(0.45, Math.Min(99.55, playerZ + dz));
            if (!Blocked(playerX, nz)) playerZ = nz;
        }

        private bool Blocked(double x, double z)
        {
            const double r = 0.36;
            // Once the feet are near the note top, generators are platforms,
            // not walls. Ground-level movement still cannot enter their cells.
            bool above = playerY >= GenTop - 0.15;
            return CellBlocked(x, z, above)
                || CellBlocked(x - r, z - r, above) || CellBlocked(x + r, z - r, above)
                || CellBlocked(x - r, z + r, above) || CellBlocked(x + r, z + r, above);
        }

        private bool CellBlocked(double x, double z, bool above)
        {
            int cx = (int)Math.Floor(x);
            int cz = (int)Math.Floor(z);
            if (cx < 0 || cx >= GameModel.Size || cz < 0 || cz >= GameModel.Size) return true;
            if (above) return false;
            return model.HasGen(cx, cz);
        }

        // The 1.05 x 1.05 player footprint is used as the foot hitbox.
        private Gen3D GenUnderFoot()
        {
            if (model == null) return null;
            Gen3D best = null;
            double bestDist = double.MaxValue;
            foreach (Gen3D g in model.Gens.Values)
            {
                double minX = g.X, maxX = g.X + 1.0;
                double minZ = g.Z, maxZ = g.Z + 1.0;
                if (playerX + FootHalf < minX || playerX - FootHalf > maxX) continue;
                if (playerZ + FootHalf < minZ || playerZ - FootHalf > maxZ) continue;

                double dx = g.X + 0.5 - playerX;
                double dz = g.Z + 0.5 - playerZ;
                double d = dx * dx + dz * dz;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = g;
                }
            }
            return best;
        }

        private void CollectUnderFoot()
        {
            if (!grounded || playerY < GenTop - 0.05 || model == null || scene == null) return;
            Gen3D g = GenUnderFoot();
            if (g == null) return;

            double got = model.Collect(g.X, g.Z);
            if (got <= 0) return;

            AudioFx.Play("collect");
            ShowToast("+" + GameModel.N(got), Color.FromRgb(90, 255, 150));
            RefreshAll();
            scene.SpawnBurst(g.X, g.Z, g.Type);
        }

        private void TakeNearest()
        {
            if (model == null) return;
            Gen3D best = null;
            double bestDist = 2.3;
            foreach (Gen3D g in model.Gens.Values)
            {
                double dx = g.X + 0.5 - playerX;
                double dz = g.Z + 0.5 - playerZ;
                double d = Math.Sqrt(dx * dx + dz * dz);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = g;
                }
            }
            if (best == null)
            {
                ShowToast(Loc.T("Подойди к генератору", "Get closer to a generator"), Color.FromRgb(190, 235, 255));
                return;
            }
            if (model.TakeToInventory(best.X, best.Z))
            {
                AudioFx.Play("take");
                ShowToast(Loc.T("В инвентаре: ", "In inventory: ") + GenTypes.Items[best.Type].DisplayName,
                          GenTypes.Items[best.Type].Color);
                RefreshAll();
                scene.SpawnBurst(best.X, best.Z, best.Type);
            }
        }

        private void BeginPlacement(int type)
        {
            if (model == null || scene == null) return;
            if (model.InvCount(type) <= 0)
            {
                ShowToast(Loc.T("Сначала купи этот генератор", "Buy this generator first"), Color.FromRgb(255, 150, 130));
                return;
            }
            placing = true;
            previewX = -1;
            previewZ = -1;
            placingType = type;
            selectedType = type;
            AudioFx.Play("click");
            ClosePanels();
            viewport.Focus();
            ShowToast(Loc.T("Кликай по карте — поставишь все доступные. ПКМ/ESC — отмена",
                            "Keep clicking the map to place all available. RMB/ESC — cancel"),
                      GenTypes.Items[type].Color);
        }

        private void CancelPlacement()
        {
            if (!placing) return;
            placing = false;
            previewX = -1;
            previewZ = -1;
            if (scene != null) scene.HidePlacement();
            AudioFx.Play("click");
            ShowToast(Loc.T("Установка отменена", "Placement cancelled"), Color.FromRgb(190, 210, 230));
        }

        private void PlaceAtMouse(Point point)
        {
            if (model == null || scene == null) return;
            int tx, tz;
            if (previewX >= 0 && previewZ >= 0 && !model.HasGen(previewX, previewZ))
            {
                tx = previewX;
                tz = previewZ;
            }
            else if (!scene.TryPickPlacement(point, out tx, out tz))
            {
                ShowToast(Loc.T("Кликни по карте", "Click on the map"), Color.FromRgb(190, 210, 230));
                return;
            }
            if (model.HasGen(tx, tz))
            {
                ShowToast(Loc.T("Здесь уже стоит генератор", "A generator already stands here"), Color.FromRgb(255, 150, 130));
                scene.HidePlacement();
                previewX = -1;
                previewZ = -1;
                return;
            }
            if (model.Place(tx, 0, tz, placingType))
            {
                scene.HidePlacement();
                previewX = -1;
                previewZ = -1;
                int left = model.InvCount(placingType);
                bool canContinue = left > 0 && model.PlacedCount() < model.MaxGens();
                placing = canContinue;
                AudioFx.Play("place");
                ShowToast(Loc.T("Установлено ", "Placed ") + "[" + tx + "," + tz + "]" +
                          (canContinue ? Loc.T(" • осталось ", " • left ") + left : ""),
                          Color.FromRgb(120, 255, 170));
                RefreshAll();
                scene.SpawnBurst(tx, tz, placingType);
            }
            else
            {
                AudioFx.Play("error");
                placing = false;
                scene.HidePlacement();
            }
        }

        private void RefreshAll()
        {
            if (scene != null) scene.RefreshGens(model);
            UpdateUi();
            if (IsPanelOpen()) RenderMenu();
        }
    }
}
