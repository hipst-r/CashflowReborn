using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CashflowReborn3D
{
    public partial class MainWindow
    {
        private void UpdateUi()
        {
            if (model == null || lblStats == null) return;
            lblStats.Text = GameModel.N(model.Money) + "$  •  x" + GameModel.FmtMult(model.Mult) +
                            "  •  " + Loc.T("Ур.", "Lv.") + model.Level.ToString(Inv) +
                            "  •  " + model.PlacedCount() + "/" + model.MaxGens() +
                            (model.PrestigeCount > 0 ? "  •  P" + model.PrestigeCount : "");
        }

        // Save status is still shown inside the Settings/HTML panel, not in the HUD.
        private void UpdateSaveStatus()
        {
        }

        // The old chat-like log panel has been removed. Messages still arrive
        // through this callback, but only toasts are shown now.
        private void AddLog(string text, int kind)
        {
        }

        private void ShowToast(string text, Color color)
        {
            toastText.Text = text;
            toastText.Foreground = new SolidColorBrush(color);
            toastBorder.Opacity = 1;
            toastUntil = DateTime.Now.AddSeconds(1.6);
        }

        private void DoPrestige()
        {
            if (!model.CanPrestige())
            {
                AudioFx.Play("error");
                ShowToast(Loc.T("Нужно ", "Need ") + GameModel.N(GameModel.PrestigePrice) +
                          Loc.T(" долларов и уровень ", " dollars and level ") + GameModel.PrestigeLevel,
                          Color.FromRgb(255, 180, 120));
                model.DoPrestige();
                RefreshAll();
                return;
            }
            string msg = Loc.T("Затратить ", "Spend ") + GameModel.N(GameModel.PrestigePrice) +
                         Loc.T(" долларов и сбросить прогресс?\n\nМножитель x1.5 за каждое очко престижа.",
                               " dollars and reset progress?\n\nMultiplier x1.5 per prestige point.");
            if (MessageBox.Show(this, msg, Loc.T("Престиж", "Prestige"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            AudioFx.Play("prestige");
            model.DoPrestige();
            SaveGame(false);
            RefreshAll();
        }

        private void SaveGame(bool show)
        {
            try
            {
                if (model == null) return;
                model.PlayerX = playerX;
                model.PlayerZ = playerZ;
                model.Sound = soundEnabled;
                if (scene != null)
                {
                    model.CameraTheta = scene.CameraTheta;
                    model.CameraPhi = scene.CameraPhi;
                    model.CameraRadius = scene.CameraRadius;
                }
                GamePaths.Ensure();
                string text = model.Serialize();
                AtomicWrite(GamePaths.SavePath, text);
                lastSave = DateTime.Now;
                saveStatusText = "";
                UpdateSaveStatus();
                if (show)
                {
                    AudioFx.Play("save");
                    AddLog(Loc.T("Игра сохранена.", "Game saved."), 1);
                }
            }
            catch (Exception ex)
            {
                saveStatusText = Loc.T("ОШИБКА СОХРАНЕНИЯ", "SAVE ERROR");
                UpdateSaveStatus();
                GamePaths.WriteLog("Save failed: " + ex);
                AddLog(Loc.T("Не удалось сохранить: ", "Failed to save: ") + ex.Message, 2);
            }
        }

        private static void AtomicWrite(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(GamePaths.TempPath, text, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(GamePaths.TempPath, path, GamePaths.BackupPath, true);
                    return;
                }
                catch { }
                try { File.Copy(path, GamePaths.BackupPath, true); } catch { }
                File.Copy(GamePaths.TempPath, path, true);
                File.Delete(GamePaths.TempPath);
            }
            else
            {
                File.Move(GamePaths.TempPath, path);
            }
        }

        private void LoadGame()
        {
            GamePaths.Ensure();
            model = new GameModel();
            model.Log = AddLog;
            model.Toast = ShowToast;
            try
            {
                GameModel loaded = null;
                if (File.Exists(GamePaths.SavePath))
                {
                    try { loaded = GameModel.Deserialize(File.ReadAllText(GamePaths.SavePath)); }
                    catch (Exception ex)
                    {
                        GamePaths.WriteLog("Main save failed: " + ex);
                        try { File.Copy(GamePaths.SavePath, Path.Combine(GamePaths.DataDir, "save.corrupt.txt"), true); }
                        catch { }
                    }
                }
                if (loaded == null && File.Exists(GamePaths.BackupPath))
                {
                    try { loaded = GameModel.Deserialize(File.ReadAllText(GamePaths.BackupPath)); }
                    catch (Exception ex) { GamePaths.WriteLog("Backup save failed: " + ex); }
                }
                if (loaded != null)
                {
                    model = loaded;
                    model.Log = AddLog;
                    model.Toast = ShowToast;
                    Loc.English = model.Language == "en";
                    ApplyLanguage();
                    AddLog(Loc.T("Сохранение загружено.", "Save loaded."), 3);
                    model.ApplyOffline(DateTime.Now);
                }
                else
                {
                    AddLog(Loc.T("Добро пожаловать! WASD — идти, Space — прыжок, наступи на нотку — собрать.",
                                 "Welcome! WASD to walk, Space to jump, step on a note to collect."), 3);
                    ShowToast(Loc.T("КУПИ ГЕНЕРАТОР → ИНВЕНТАРЬ → УСТАНОВИТЬ", "BUY → INVENTORY → INSTALL"), Color.FromRgb(140, 255, 185));
                }
            }
            catch (Exception ex)
            {
                GamePaths.WriteLog("Load failed: " + ex);
                AddLog(Loc.T("Сохранение повреждено — новая игра. ", "Save corrupted — new game. ") + ex.Message, 2);
            }
        }

        private void NewGame()
        {
            if (MessageBox.Show(this, Loc.T("Удалить сохранение и начать заново?", "Delete the save and start over?"),
                                Loc.T("Новая игра", "New game"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                if (File.Exists(GamePaths.SavePath)) File.Delete(GamePaths.SavePath);
                if (File.Exists(GamePaths.BackupPath)) File.Delete(GamePaths.BackupPath);
                if (File.Exists(GamePaths.TempPath)) File.Delete(GamePaths.TempPath);
            }
            catch { }
            model = new GameModel();
            model.Log = AddLog;
            model.Toast = ShowToast;
            model.Sound = soundEnabled;
            playerX = GameModel.Center;
            playerZ = GameModel.Center;
            playerAngle = 0;
            playerY = 0;
            playerVY = 0;
            grounded = true;
            placing = false;
            if (scene != null)
            {
                scene.SetPlayer(playerX, playerZ, playerY, playerAngle);
                scene.HidePlacement();
            }
            AddLog(Loc.T("Новая карта! Купи генератор, открой инвентарь и нажми «Установить».",
                         "New map! Buy a generator, open inventory and press Install."), 3);
            AudioFx.Play("click");
            RefreshAll();
        }

        private void OpenFolder()
        {
            try
            {
                GamePaths.Ensure();
                System.Diagnostics.Process.Start("explorer.exe", GamePaths.DataDir);
            }
            catch { AddLog(Loc.T("Не удалось открыть папку.", "Failed to open the folder."), 2); }
        }

        private void LanguageChanged()
        {
            if (langLoading || model == null) return;
            Loc.English = !Loc.English;
            model.Language = Loc.English ? "en" : "ru";
            ApplyLanguage();
            SaveGame(false);
            AudioFx.Play("toggle");
            viewport.Focus();
        }

        private void ApplyLanguage()
        {
            langLoading = true;
            if (btnLang != null) btnLang.Content = Loc.T("RU", "EN");
            langLoading = false;
            Title = "Cashflow Reborn 3D — " + Loc.T("оффлайн", "offline");
            btnInventoryTab.Content = Loc.T("Инвентарь [I]", "Inventory [I]");
            btnShopTab.Content = Loc.T("Магазин [B]", "Shop [B]");
            btnPrestige.Content = Loc.T("Престиж [P]", "Prestige [P]");
            btnUpgradeTab.Content = Loc.T("Прокачка [U]", "Upgrades [U]");
            btnSettingsTab.Content = Loc.T("Настройки", "Settings");
            btnAdminTab.Content = Loc.T("Админ [6]", "Admin [6]");
            if (IsPanelOpen()) RenderMenu();
            UpdateUi();
            UpdateSaveStatus();
        }
    }
}
