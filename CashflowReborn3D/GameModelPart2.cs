using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows.Media;

namespace CashflowReborn3D
{
    public partial class GameModel
    {
        public int DoPrestige()
        {
            if (Level < PrestigeLevel)
            {
                Say(Loc.T("Для престижа нужен уровень ", "Prestige requires level ") + PrestigeLevel + ".", 2);
                Notice(Loc.T("ПРЕСТИЖ С УРОВНЯ ", "PRESTIGE AT LEVEL ") + PrestigeLevel, Color.FromRgb(255, 180, 120));
                return 0;
            }
            if (Money < PrestigePrice)
            {
                Say(Loc.T("Для престижа нужно ", "Prestige costs ") + N(PrestigePrice) + Loc.T(" долларов.", " dollars."), 2);
                Notice(Loc.T("НУЖНО ", "NEED ") + N(PrestigePrice), Color.FromRgb(255, 180, 120));
                return 0;
            }

            int pts = Math.Max(1, Level / 10 + PrestigeCount / 5);
            Money -= PrestigePrice;
            PrestigeCount += pts;
            Prestige += pts;
            Money = 25;
            Level = 1;
            Xp = 0;
            Gens.Clear();
            Inventory.Clear();
            Bought.Clear();
            LastSeen = DateTime.Now;
            lastTick = DateTime.Now;
            Revision++;
            Say(Loc.T("ПРЕСТИЖ ", "PRESTIGE ") + PrestigeCount + "! x" + Fmt(PrestigeMult()) + ".", 4);
            Notice(Loc.T("ПРЕСТИЖ x", "PRESTIGE x") + Fmt(PrestigeMult()), Color.FromRgb(255, 210, 120));
            return pts;
        }

        public double TickNotes(DateTime now)
        {
            double dt = now.Subtract(lastTick).TotalSeconds;
            if (dt <= 0) return 0;
            if (dt > 5) dt = 5;
            lastTick = now;
            double total = 0;
            double rate = CurrentNoteRate() * dt;
            foreach (Gen3D g in Gens.Values)
            {
                // Same note count per second for every tier.
                g.Notes += rate;
                total += rate * NoteValue(g);
            }
            // Boosts are rolled only when notes are collected, never here.
            return total;
        }

        public void ApplyOffline(DateTime now)
        {
            double minutes = now.Subtract(LastSeen).TotalMinutes;
            if (minutes < 1) return;
            if (minutes > 480) minutes = 480;
            double rate = TotalIncome();
            if (rate <= 0)
            {
                LastSeen = now;
                return;
            }
            double notesEach = CurrentNoteRate() * minutes * 0.6;
            double earned = 0;
            foreach (Gen3D g in Gens.Values)
            {
                g.Notes += notesEach;
                earned += notesEach * NoteValueInt(g);
            }
            Say(Loc.T("Пока тебя не было (", "While away (") + FmtTime(TimeSpan.FromMinutes(minutes)) +
                Loc.T(") генераторы накопили ", ") generators accumulated ") + N(earned) + ".", 3);
            LastSeen = now;
            lastTick = now;
        }
    }
}
