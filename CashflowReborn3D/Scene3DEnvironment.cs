using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace CashflowReborn3D
{
    public partial class Scene3D
    {
        private void BuildGrassWorld()
        {
            groundLayer = new ModelVisual3D();
            world.Children.Add(groundLayer);

            StaticBatch batch = new StaticBatch();
            // One continuous green plane beyond the playable field so the
            // forest never floats over empty space at the map border.
            batch.AddBox(new Point3D(50, -0.92, 50), new Vector3D(360, 1.8, 360), Color.FromRgb(96, 158, 84), 0);
            batch.AddBox(new Point3D(50, -0.6, 50), new Vector3D(100, 1.2, 100), Color.FromRgb(72, 118, 64), 0);
            batch.AddBox(new Point3D(50, -1.25, 50), new Vector3D(100.4, 0.2, 100.4), Color.FromRgb(76, 50, 32), 0);

            Color[] shades = new Color[]
            {
                Color.FromRgb(112, 178, 88),
                Color.FromRgb(126, 196, 100),
                Color.FromRgb(100, 164, 80),
                Color.FromRgb(138, 210, 112)
            };
            for (int s = 0; s < shades.Length; s++) AddGrassBatch(groundLayer, s, shades[s]);

            // Small flowers and stones break up the repetitive 100x100 grid.
            // They are merged into the same static batches, so the draw-call
            // count stays low even in software rendering mode.
            Random decor = new Random(2026);
            for (int i = 0; i < 150; i++)
            {
                double x = 1.5 + decor.NextDouble() * 97.0;
                double z = 1.5 + decor.NextDouble() * 97.0;
                if (Math.Abs(x - 50) < 8 && Math.Abs(z - 50) < 8) continue;
                AddFlower(batch, x, z, decor);
            }
            for (int i = 0; i < 65; i++)
            {
                double x = 1.5 + decor.NextDouble() * 97.0;
                double z = 1.5 + decor.NextDouble() * 97.0;
                if (Math.Abs(x - 50) < 6 && Math.Abs(z - 50) < 6) continue;
                AddRock(batch, x, z, decor);
            }

            Color postColor = Color.FromRgb(96, 66, 40);
            for (int i = 0; i <= 100; i += 20)
            {
                batch.AddBox(new Point3D(i, 0.7, 0.6), new Vector3D(0.35, 1.4, 0.35), postColor, 10);
                batch.AddBox(new Point3D(i, 0.7, 99.4), new Vector3D(0.35, 1.4, 0.35), postColor, 10);
                batch.AddBox(new Point3D(0.6, 0.7, i), new Vector3D(0.35, 1.4, 0.35), postColor, 10);
                batch.AddBox(new Point3D(99.4, 0.7, i), new Vector3D(0.35, 1.4, 0.35), postColor, 10);
            }
            batch.Flush(groundLayer);
        }

        private static void AddGrassBatch(ModelVisual3D parent, int shadeIndex, Color color)
        {
            MeshGeometry3D mesh = new MeshGeometry3D();
            for (int x = 0; x < GameModel.Size; x++)
            {
                for (int z = 0; z < GameModel.Size; z++)
                {
                    int hash = (x * 7 + z * 13 + x * z * 3) & 3;
                    if (hash != shadeIndex) continue;
                    double x0 = x + 0.02, x1 = x + 0.98;
                    double z0 = z + 0.02, z1 = z + 0.98;
                    double y = 0.035;
                    mesh.Positions.Add(new Point3D(x0, y, z0));
                    mesh.Positions.Add(new Point3D(x1, y, z0));
                    mesh.Positions.Add(new Point3D(x1, y, z1));
                    mesh.Positions.Add(new Point3D(x0, y, z1));
                    int n = mesh.Positions.Count;
                    mesh.TriangleIndices.Add(n - 4); mesh.TriangleIndices.Add(n - 2); mesh.TriangleIndices.Add(n - 3);
                    mesh.TriangleIndices.Add(n - 4); mesh.TriangleIndices.Add(n - 1); mesh.TriangleIndices.Add(n - 2);
                    for (int i = 0; i < 4; i++) mesh.Normals.Add(new Vector3D(0, 1, 0));
                }
            }
            if (mesh.Positions.Count == 0) return;
            mesh.Freeze();
            Material mat = Solid(color, 0);
            GeometryModel3D gm = new GeometryModel3D(mesh, mat);
            gm.BackMaterial = mat;
            ModelVisual3D host = new ModelVisual3D();
            host.Content = gm;
            parent.Children.Add(host);
        }

        private void BuildBackdrop()
        {
            ModelVisual3D backdrop = new ModelVisual3D();
            world.Children.Add(backdrop);
            StaticBatch batch = new StaticBatch();

            AddHill(batch, -30, 12, 34, 9);
            AddHill(batch, -26, 62, 30, 7);
            AddHill(batch, -32, 108, 36, 10);
            AddHill(batch, 126, 22, 32, 8);
            AddHill(batch, 130, 72, 34, 9);
            AddHill(batch, 124, 116, 30, 7);
            AddHill(batch, 18, -30, 34, 9);
            AddHill(batch, 66, -34, 30, 7);
            AddHill(batch, 112, -28, 32, 8);
            AddHill(batch, 24, 130, 36, 10);
            AddHill(batch, 74, 134, 32, 8);
            AddHill(batch, 120, 128, 34, 9);

            // Three staggered rows on every side of the map. They start far
            // enough out not to be sliced by the camera and overlap at the
            // corners, so the horizon reads as forest instead of gaps.
            Random rnd = new Random(1337);
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 30; i++)
                {
                    int side = (i + row) % 4;
                    double offset = 9 + row * 17 + rnd.Next(0, 11);
                    double along = -20 + rnd.Next(0, 141);
                    double x, z;
                    if (side == 0) { x = -offset; z = along; }
                    else if (side == 1) { x = 100 + offset; z = along; }
                    else if (side == 2) { z = -offset; x = along; }
                    else { z = 100 + offset; x = along; }
                    AddTree(batch, x, z, 1.0 + row * 0.22 + rnd.NextDouble() * 0.55);
                }
            }

            // A few blocky clouds give the horizon some depth without a
            // skybox or any texture loading.
            for (int i = 0; i < 9; i++)
            {
                double x = -45 + rnd.NextDouble() * 190;
                double z = -45 + rnd.NextDouble() * 190;
                double y = 22 + rnd.NextDouble() * 10;
                double s = 3.0 + rnd.NextDouble() * 5.0;
                batch.AddBox(new Point3D(x, y, z), new Vector3D(s * 2.2, s * 0.55, s),
                             Color.FromRgb(226, 242, 248), 10);
                batch.AddBox(new Point3D(x - s * 0.45, y + s * 0.25, z), new Vector3D(s * 1.2, s * 0.5, s * 0.8),
                             Color.FromRgb(242, 250, 255), 15);
                batch.AddBox(new Point3D(x + s * 0.55, y + s * 0.18, z + s * 0.1), new Vector3D(s * 0.9, s * 0.42, s * 0.7),
                             Color.FromRgb(236, 246, 252), 12);
            }

            batch.Flush(backdrop);
        }

        private static void AddFlower(StaticBatch batch, double x, double z, Random rnd)
        {
            Color[] petals = new Color[]
            {
                Color.FromRgb(255, 226, 112),
                Color.FromRgb(255, 170, 196),
                Color.FromRgb(198, 170, 255),
                Color.FromRgb(255, 245, 235)
            };
            Color petal = petals[rnd.Next(petals.Length)];
            batch.AddBox(new Point3D(x, 0.14, z), new Vector3D(0.035, 0.24, 0.035),
                         Color.FromRgb(64, 132, 64), 0);
            batch.AddBox(new Point3D(x, 0.28, z), new Vector3D(0.16, 0.09, 0.16), petal, 0);
            batch.AddBox(new Point3D(x, 0.29, z), new Vector3D(0.06, 0.10, 0.06),
                         Color.FromRgb(255, 250, 190), 0);
        }

        private static void AddRock(StaticBatch batch, double x, double z, Random rnd)
        {
            double s = 0.22 + rnd.NextDouble() * 0.38;
            batch.AddBox(new Point3D(x, s * 0.32, z), new Vector3D(s, s * 0.62, s * 0.8),
                         Color.FromRgb(112, 120, 108), 0);
            batch.AddBox(new Point3D(x + s * 0.18, s * 0.52, z - s * 0.12),
                         new Vector3D(s * 0.55, s * 0.32, s * 0.5),
                         Color.FromRgb(138, 146, 132), 0);
        }

        private static void AddHill(StaticBatch batch, double x, double z, double width, double height)
        {
            batch.AddBox(new Point3D(x, height * 0.18, z), new Vector3D(width, height * 0.36, width * 0.9),
                         Color.FromRgb(112, 166, 92), 0);
            batch.AddBox(new Point3D(x, height * 0.48, z), new Vector3D(width * 0.72, height * 0.34, width * 0.66),
                         Color.FromRgb(126, 184, 102), 0);
            batch.AddBox(new Point3D(x, height * 0.74, z), new Vector3D(width * 0.42, height * 0.28, width * 0.4),
                         Color.FromRgb(140, 200, 112), 0);
        }

        private static void AddTree(StaticBatch batch, double x, double z, double scale)
        {
            batch.AddBox(new Point3D(x, 0.055, z), new Vector3D(2.4 * scale, 0.02, 2.4 * scale),
                         Color.FromRgb(42, 78, 46), 0);
            batch.AddBox(new Point3D(x, 1.5 * scale, z), new Vector3D(0.55 * scale, 3 * scale, 0.55 * scale),
                         Color.FromRgb(118, 86, 56), 0);
            batch.AddBox(new Point3D(x, 3.2 * scale, z), new Vector3D(2.6 * scale, 2.1 * scale, 2.6 * scale),
                         Color.FromRgb(74, 142, 80), 0);
            batch.AddBox(new Point3D(x, 4.5 * scale, z), new Vector3D(2.1 * scale, 1.9 * scale, 2.1 * scale),
                         Color.FromRgb(94, 168, 92), 0);
            batch.AddBox(new Point3D(x, 5.5 * scale, z), new Vector3D(1.3 * scale, 1.3 * scale, 1.3 * scale),
                         Color.FromRgb(112, 188, 104), 0);
        }
    }
}

