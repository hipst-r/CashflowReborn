using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace CashflowReborn3D
{
    public partial class Scene3D
    {
        protected Viewport3D viewport;
        protected ModelVisual3D world;
        protected ModelVisual3D genLayer;
        protected ModelVisual3D effectLayer;
        protected ModelVisual3D groundLayer;
        protected ModelVisual3D playerVisual;
        protected ModelVisual3D playerShadowVisual;
        protected ModelVisual3D leftLegVisual;
        protected ModelVisual3D rightLegVisual;
        protected ModelVisual3D leftArmVisual;
        protected ModelVisual3D rightArmVisual;
        protected ModelVisual3D placementPreview;
        protected PerspectiveCamera camera;

        protected Dictionary<GeometryModel3D, string> modelToCell;
        protected Dictionary<string, string> noteTextCache;
        protected Dictionary<string, DateTime> noteRenderAt;
        protected Dictionary<string, ModelVisual3D> noteHosts;
        protected Dictionary<string, Model3D> noteModelCache;
        protected Dictionary<string, GeometryModel3D> genBlocks;
        protected Dictionary<string, int> effectTypes;
        protected Dictionary<int, BitmapImage> spriteImages;
        protected Dictionary<int, MeshGeometry3D> spriteMeshes;
        protected List<Spark> sparks;
        protected List<BurstParticle> bursts;
        protected double lastSparkColorAt;
        protected int lastRevision = -1;

        protected class BurstParticle
        {
            public ModelVisual3D Visual;
            public Brush Brush;
            public int Type;
            public double X, Y, Z;
            public double VX, VY, VZ;
            public double Life;
            public double MaxLife;
            public double Spin;
        }

        private Transform3DGroup playerTransform;
        private AxisAngleRotation3D playerAxis;
        private TranslateTransform3D playerTranslate;
        private TranslateTransform3D playerShadowTranslate;
        private Transform3DGroup leftLegTransform, rightLegTransform, leftArmTransform, rightArmTransform;
        private AxisAngleRotation3D leftLegAxis, rightLegAxis, leftArmAxis, rightArmAxis;
        private readonly Random burstRnd = new Random();

        protected class Spark
        {
            public ModelVisual3D Visual;
            public Brush Brush;
            public double BaseX, BaseZ;
            public double X, Y, Z;
            public double VX, VY, VZ;
            public double Life, MaxLife;
            public double Spin;
            public int Type;
        }

        protected double theta = 0;
        protected double phi = 80;
        protected double radius = 13.5;
        protected Point3D target = new Point3D(50, 1.1, 50);

        public Scene3D(Viewport3D vp)
        {
            viewport = vp;
            modelToCell = new Dictionary<GeometryModel3D, string>();
            noteTextCache = new Dictionary<string, string>();
            noteRenderAt = new Dictionary<string, DateTime>();
            noteHosts = new Dictionary<string, ModelVisual3D>();
            noteModelCache = new Dictionary<string, Model3D>(StringComparer.Ordinal);
            genBlocks = new Dictionary<string, GeometryModel3D>();
            effectTypes = new Dictionary<string, int>();
            spriteImages = new Dictionary<int, BitmapImage>();
            spriteMeshes = new Dictionary<int, MeshGeometry3D>();
            sparks = new List<Spark>();
            bursts = new List<BurstParticle>();

            world = new ModelVisual3D();
            viewport.Children.Add(world);

            camera = new PerspectiveCamera();
            camera.FieldOfView = 60;
            camera.NearPlaneDistance = 0.05;
            camera.FarPlaneDistance = 1000;
            viewport.Camera = camera;
            UpdateCamera();

            ModelVisual3D lights = new ModelVisual3D();
            AddLight(lights, new AmbientLight(Color.FromRgb(85, 95, 120)));
            AddLight(lights, new DirectionalLight(Color.FromRgb(255, 245, 225), new Vector3D(-0.5, -1, -0.3)));
            AddLight(lights, new DirectionalLight(Color.FromRgb(110, 170, 255), new Vector3D(0.7, -0.4, 0.6)));
            world.Children.Add(lights);

            BuildGrassWorld();
            BuildBackdrop();
            BuildPlayer();

            genLayer = new ModelVisual3D();
            world.Children.Add(genLayer);
            effectLayer = new ModelVisual3D();
            world.Children.Add(effectLayer);
            BuildPlacementPreview();
        }

        private static void AddLight(ModelVisual3D parent, Light light)
        {
            ModelVisual3D host = new ModelVisual3D();
            host.Content = light;
            parent.Children.Add(host);
        }

        // Adds one quad with four independent vertices and a proper face
        // normal. The old box builder gave every face an upward normal, which
        // made vertical walls look flat and wrongly lit.
        private static void AppendQuad(MeshGeometry3D mesh, Point3D a, Point3D b, Point3D c, Point3D d,
                                       Vector3D normal)
        {
            int n = mesh.Positions.Count;
            mesh.Positions.Add(a);
            mesh.Positions.Add(b);
            mesh.Positions.Add(c);
            mesh.Positions.Add(d);
            mesh.Normals.Add(normal);
            mesh.Normals.Add(normal);
            mesh.Normals.Add(normal);
            mesh.Normals.Add(normal);
            mesh.TriangleIndices.Add(n);
            mesh.TriangleIndices.Add(n + 1);
            mesh.TriangleIndices.Add(n + 2);
            mesh.TriangleIndices.Add(n);
            mesh.TriangleIndices.Add(n + 2);
            mesh.TriangleIndices.Add(n + 3);
        }

        protected static MeshGeometry3D BoxMesh(double sx, double sy, double sz)
        {
            MeshGeometry3D mesh = new MeshGeometry3D();
            double x = sx / 2.0, y = sy / 2.0, z = sz / 2.0;

            AppendQuad(mesh, new Point3D(-x, -y, -z), new Point3D(-x, y, -z),
                             new Point3D(x, y, -z), new Point3D(x, -y, -z), new Vector3D(0, 0, -1));
            AppendQuad(mesh, new Point3D(x, -y, z), new Point3D(x, y, z),
                             new Point3D(-x, y, z), new Point3D(-x, -y, z), new Vector3D(0, 0, 1));
            AppendQuad(mesh, new Point3D(-x, -y, -z), new Point3D(-x, -y, z),
                             new Point3D(-x, y, z), new Point3D(-x, y, -z), new Vector3D(-1, 0, 0));
            AppendQuad(mesh, new Point3D(x, -y, z), new Point3D(x, -y, -z),
                             new Point3D(x, y, -z), new Point3D(x, y, z), new Vector3D(1, 0, 0));
            AppendQuad(mesh, new Point3D(-x, -y, z), new Point3D(-x, -y, -z),
                             new Point3D(x, -y, -z), new Point3D(x, -y, z), new Vector3D(0, -1, 0));
            AppendQuad(mesh, new Point3D(-x, y, -z), new Point3D(-x, y, z),
                             new Point3D(x, y, z), new Point3D(x, y, -z), new Vector3D(0, 1, 0));

            mesh.Freeze();
            return mesh;
        }

        protected static MeshGeometry3D PlaneMeshXY(double w, double h)
        {
            MeshGeometry3D mesh = new MeshGeometry3D();
            double x = w / 2.0, y = h / 2.0;
            mesh.Positions.Add(new Point3D(-x, -y, 0));
            mesh.Positions.Add(new Point3D(x, -y, 0));
            mesh.Positions.Add(new Point3D(x, y, 0));
            mesh.Positions.Add(new Point3D(-x, y, 0));
            mesh.TriangleIndices.Add(0); mesh.TriangleIndices.Add(1); mesh.TriangleIndices.Add(2);
            mesh.TriangleIndices.Add(0); mesh.TriangleIndices.Add(2); mesh.TriangleIndices.Add(3);
            for (int i = 0; i < 4; i++) mesh.Normals.Add(new Vector3D(0, 0, 1));
            mesh.TextureCoordinates.Add(new Point(0, 1));
            mesh.TextureCoordinates.Add(new Point(1, 1));
            mesh.TextureCoordinates.Add(new Point(1, 0));
            mesh.TextureCoordinates.Add(new Point(0, 0));
            mesh.Freeze();
            return mesh;
        }

        protected static Material Solid(Color c, byte emissive)
        {
            // One opaque diffuse pass only. MaterialGroup with a second emissive
            // pass makes WPF 3D push objects through the translucent pipeline,
            // which breaks depth sorting. Brighten the base color instead.
            double k = 0.18 + (emissive / 255.0) * 0.45;
            Color b = Color.FromRgb(
                (byte)Math.Min(255, c.R + (255 - c.R) * k),
                (byte)Math.Min(255, c.G + (255 - c.G) * k),
                (byte)Math.Min(255, c.B + (255 - c.B) * k));
            SolidColorBrush brush = new SolidColorBrush(b);
            brush.Freeze();
            DiffuseMaterial material = new DiffuseMaterial(brush);
            material.Freeze();
            return material;
        }

        protected GeometryModel3D AddBox(ModelVisual3D parent, Point3D center, Vector3D size, Material mat)
        {
            GeometryModel3D gm = new GeometryModel3D(BoxMesh(size.X, size.Y, size.Z), mat);
            gm.BackMaterial = mat;
            Transform3DGroup t = new Transform3DGroup();
            t.Children.Add(new TranslateTransform3D(center.X, center.Y, center.Z));
            gm.Transform = t;
            ModelVisual3D host = new ModelVisual3D();
            host.Content = gm;
            parent.Children.Add(host);
            return gm;
        }

        // Static scenery is merged by material into a handful of meshes.
        // Hundreds of separate ModelVisual3D hosts are what kill software WPF 3D.
        protected sealed class StaticBatch
        {
            private sealed class Entry
            {
                public MeshGeometry3D Mesh = new MeshGeometry3D();
                public Color Color;
                public byte Emissive;
            }

            private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

            public void AddBox(Point3D center, Vector3D size, Color color, byte emissive)
            {
                string key = color.R + "_" + color.G + "_" + color.B + "_" + emissive;
                Entry e;
                if (!entries.TryGetValue(key, out e))
                {
                    e = new Entry { Color = color, Emissive = emissive };
                    entries[key] = e;
                }

                double x = size.X / 2.0, y = size.Y / 2.0, z = size.Z / 2.0;
                double x0 = center.X - x, x1 = center.X + x;
                double y0 = center.Y - y, y1 = center.Y + y;
                double z0 = center.Z - z, z1 = center.Z + z;

                AppendQuad(e.Mesh, new Point3D(x0, y0, z0), new Point3D(x0, y1, z0),
                                   new Point3D(x1, y1, z0), new Point3D(x1, y0, z0), new Vector3D(0, 0, -1));
                AppendQuad(e.Mesh, new Point3D(x1, y0, z1), new Point3D(x1, y1, z1),
                                   new Point3D(x0, y1, z1), new Point3D(x0, y0, z1), new Vector3D(0, 0, 1));
                AppendQuad(e.Mesh, new Point3D(x0, y0, z0), new Point3D(x0, y0, z1),
                                   new Point3D(x0, y1, z1), new Point3D(x0, y1, z0), new Vector3D(-1, 0, 0));
                AppendQuad(e.Mesh, new Point3D(x1, y0, z1), new Point3D(x1, y0, z0),
                                   new Point3D(x1, y1, z0), new Point3D(x1, y1, z1), new Vector3D(1, 0, 0));
                AppendQuad(e.Mesh, new Point3D(x0, y0, z1), new Point3D(x0, y0, z0),
                                   new Point3D(x1, y0, z0), new Point3D(x1, y0, z1), new Vector3D(0, -1, 0));
                AppendQuad(e.Mesh, new Point3D(x0, y1, z0), new Point3D(x0, y1, z1),
                                   new Point3D(x1, y1, z1), new Point3D(x1, y1, z0), new Vector3D(0, 1, 0));
            }

            public void Flush(ModelVisual3D parent)
            {
                foreach (KeyValuePair<string, Entry> kv in entries)
                {
                    Entry e = kv.Value;
                    if (e.Mesh.Positions.Count == 0) continue;
                    e.Mesh.Freeze();
                    Material mat = Solid(e.Color, e.Emissive);
                    GeometryModel3D gm = new GeometryModel3D(e.Mesh, mat);
                    gm.BackMaterial = mat;
                    ModelVisual3D host = new ModelVisual3D();
                    host.Content = gm;
                    parent.Children.Add(host);
                }
                entries.Clear();
            }

            public void Flush(Model3DGroup parent)
            {
                foreach (KeyValuePair<string, Entry> kv in entries)
                {
                    Entry e = kv.Value;
                    if (e.Mesh.Positions.Count == 0) continue;
                    e.Mesh.Freeze();
                    Material mat = Solid(e.Color, e.Emissive);
                    GeometryModel3D gm = new GeometryModel3D(e.Mesh, mat);
                    gm.BackMaterial = mat;
                    parent.Children.Add(gm);
                }
                entries.Clear();
            }
        }

        private void BuildFieldFrame()
        {
            groundLayer = new ModelVisual3D();
            world.Children.Add(groundLayer);

            Material frame = Solid(Color.FromRgb(55, 185, 215), 70);
            for (int y = 0; y <= 100; y += 100)
            {
                AddBox(groundLayer, new Point3D(50, y, 0), new Vector3D(100, 0.3, 0.3), frame);
                AddBox(groundLayer, new Point3D(50, y, 100), new Vector3D(100, 0.3, 0.3), frame);
                AddBox(groundLayer, new Point3D(0, y, 50), new Vector3D(0.3, 0.3, 100), frame);
                AddBox(groundLayer, new Point3D(100, y, 50), new Vector3D(0.3, 0.3, 100), frame);
            }
            AddBox(groundLayer, new Point3D(0, 50, 0), new Vector3D(0.3, 100, 0.3), frame);
            AddBox(groundLayer, new Point3D(100, 50, 0), new Vector3D(0.3, 100, 0.3), frame);
            AddBox(groundLayer, new Point3D(0, 50, 100), new Vector3D(0.3, 100, 0.3), frame);
            AddBox(groundLayer, new Point3D(100, 50, 100), new Vector3D(0.3, 100, 0.3), frame);

            Material floor = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(26, 44, 62)));
            AddBox(groundLayer, new Point3D(50, -0.25, 50), new Vector3D(100, 0.5, 100), floor);

            Material minor = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(85, 150, 175)));
            Material major = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(120, 215, 235)));
            for (int i = 0; i <= 100; i += 5)
            {
                Material m = (i % 10 == 0) ? major : minor;
                AddBox(groundLayer, new Point3D(i, 0.03, 50), new Vector3D(0.05, 0.05, 100), m);
                AddBox(groundLayer, new Point3D(50, 0.03, i), new Vector3D(100, 0.05, 0.05), m);
            }
        }

        private void BuildPlayer()
        {
            playerShadowVisual = new ModelVisual3D();
            playerShadowTranslate = new TranslateTransform3D();
            playerShadowVisual.Transform = playerShadowTranslate;
            AddBox(playerShadowVisual, new Point3D(0, 0.07, 0), new Vector3D(1.05, 0.025, 1.05),
                   Solid(Color.FromRgb(44, 78, 44), 0));
            world.Children.Add(playerShadowVisual);

            playerVisual = new ModelVisual3D();
            world.Children.Add(playerVisual);

            playerAxis = new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0);
            playerTranslate = new TranslateTransform3D();
            playerTransform = new Transform3DGroup();
            playerTransform.Children.Add(new RotateTransform3D(playerAxis));
            playerTransform.Children.Add(playerTranslate);
            playerVisual.Transform = playerTransform;

            // Torso, head and a small visor.
            AddBox(playerVisual, new Point3D(0, 0.92, 0), new Vector3D(0.86, 1.0, 0.62),
                   Solid(Color.FromRgb(90, 160, 255), 40));
            AddBox(playerVisual, new Point3D(0, 1.66, 0), new Vector3D(0.72, 0.62, 0.7),
                   Solid(Color.FromRgb(255, 220, 150), 40));
            AddBox(playerVisual, new Point3D(0, 1.7, 0.37), new Vector3D(0.5, 0.14, 0.05),
                   Solid(Color.FromRgb(40, 70, 110), 60));

            // Legs rotate around the hip. Boxes are offset down from the pivot.
            leftLegVisual = new ModelVisual3D();
            rightLegVisual = new ModelVisual3D();
            leftLegAxis = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            rightLegAxis = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            leftLegTransform = LimbTransform(-0.24, 0.62, leftLegAxis);
            rightLegTransform = LimbTransform(0.24, 0.62, rightLegAxis);
            leftLegVisual.Transform = leftLegTransform;
            rightLegVisual.Transform = rightLegTransform;
            AddBox(leftLegVisual, new Point3D(0, -0.32, 0), new Vector3D(0.26, 0.64, 0.3),
                   Solid(Color.FromRgb(62, 96, 170), 25));
            AddBox(rightLegVisual, new Point3D(0, -0.32, 0), new Vector3D(0.26, 0.64, 0.3),
                   Solid(Color.FromRgb(62, 96, 170), 25));
            playerVisual.Children.Add(leftLegVisual);
            playerVisual.Children.Add(rightLegVisual);

            leftArmVisual = new ModelVisual3D();
            rightArmVisual = new ModelVisual3D();
            leftArmAxis = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            rightArmAxis = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            leftArmTransform = LimbTransform(-0.53, 1.24, leftArmAxis);
            rightArmTransform = LimbTransform(0.53, 1.24, rightArmAxis);
            leftArmVisual.Transform = leftArmTransform;
            rightArmVisual.Transform = rightArmTransform;
            AddBox(leftArmVisual, new Point3D(0, -0.3, 0), new Vector3D(0.2, 0.6, 0.22),
                   Solid(Color.FromRgb(110, 180, 255), 30));
            AddBox(rightArmVisual, new Point3D(0, -0.3, 0), new Vector3D(0.2, 0.6, 0.22),
                   Solid(Color.FromRgb(110, 180, 255), 30));
            playerVisual.Children.Add(leftArmVisual);
            playerVisual.Children.Add(rightArmVisual);
        }

        private static Transform3DGroup LimbTransform(double x, double y, AxisAngleRotation3D axis)
        {
            Transform3DGroup g = new Transform3DGroup();
            g.Children.Add(new RotateTransform3D(axis));
            g.Children.Add(new TranslateTransform3D(x, y, 0));
            return g;
        }

        public Vector3D ForwardHorizontal()
        {
            double s = Math.Sin(theta * Math.PI / 180.0);
            double c = Math.Cos(theta * Math.PI / 180.0);
            Vector3D f = new Vector3D(-s, 0, -c);
            f.Normalize();
            return f;
        }

        public Vector3D RightHorizontal()
        {
            double s = Math.Sin(theta * Math.PI / 180.0);
            double c = Math.Cos(theta * Math.PI / 180.0);
            Vector3D r = new Vector3D(c, 0, -s);
            r.Normalize();
            return r;
        }

        protected void UpdateCamera()
        {
            double ph = phi * Math.PI / 180.0;
            double th = theta * Math.PI / 180.0;
            double px = target.X + radius * Math.Sin(ph) * Math.Sin(th);
            double py = target.Y + radius * Math.Cos(ph);
            double pz = target.Z + radius * Math.Sin(ph) * Math.Cos(th);
            camera.Position = new Point3D(px, py, pz);
            Vector3D look = new Vector3D(target.X - px, target.Y - py, target.Z - pz);
            camera.LookDirection = look;
            Vector3D right = Vector3D.CrossProduct(look, new Vector3D(0, 1, 0));
            if (right.Length > 0.001) camera.UpDirection = Vector3D.CrossProduct(right, look);
            else camera.UpDirection = new Vector3D(0, 1, 0);
        }

        public void Rotate(double dx, double dy)
        {
            theta -= dx * 0.32;
            phi = Math.Max(18, Math.Min(82, phi + dy * 0.26));
            UpdateCamera();
        }

        public void Zoom(double delta)
        {
            radius = Math.Max(5, Math.Min(22, radius - delta / 120.0 * 2.0));
            UpdateCamera();
        }

        public double CameraTheta { get { return theta; } }
        public double CameraPhi { get { return phi; } }
        public double CameraRadius { get { return radius; } }

        public void SetCamera(double th, double ph, double r)
        {
            theta = th;
            phi = Math.Max(18, Math.Min(82, ph));
            radius = Math.Max(5, Math.Min(22, r));
            UpdateCamera();
        }

        public void ResetCamera()
        {
            theta = 0;
            phi = 80;
            radius = 13.5;
            UpdateCamera();
        }
    }
}

