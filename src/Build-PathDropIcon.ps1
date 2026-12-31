# Standalone Windows PowerShell 5.1 icon build.
$ErrorActionPreference = 'Stop'
Add-Type -IgnoreWarnings -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class DrawPathDrop {
  static byte[] Draw(int n) {
    using (var b = new Bitmap(n,n,PixelFormat.Format32bppArgb))
    using (var g = Graphics.FromImage(b))
    using (var shape = new GraphicsPath())
    using (var gradient = new LinearGradientBrush(new Point(-1,-1), new Point(33,33),
      Color.FromArgb(10,139,130), Color.FromArgb(1,77,79)))
    using (var ms = new MemoryStream())
    using (var w = new BinaryWriter(ms)) {
      g.SmoothingMode = SmoothingMode.AntiAlias;
      g.PixelOffsetMode = PixelOffsetMode.Half;
      g.ScaleTransform(n/32f,n/32f);
      shape.AddArc(0,0,14,14,180,90);
      shape.AddArc(18,0,14,14,270,90);
      shape.AddArc(18,18,14,14,0,90);
      shape.AddArc(0,18,14,14,90,90);
      shape.CloseFigure();
      g.FillPath(gradient,shape);
      shape.Reset();
      shape.AddArc(4,7,5,5,180,90);
      shape.AddLine(6.5f,7,13,7);
      shape.AddLine(13,7,16,10);
      shape.AddArc(23,10,5,5,270,90);
      shape.AddArc(23,20,5,5,0,90);
      shape.AddArc(4,20,5,5,90,90);
      shape.CloseFigure();
      shape.AddPolygon(new PointF[] {
        new PointF(9,16), new PointF(18,16), new PointF(15.5f,13.5f),
        new PointF(17.5f,11.5f), new PointF(23.5f,17.5f), new PointF(17.5f,23.5f),
        new PointF(15.5f,21.5f), new PointF(18,19), new PointF(9,19)
      });
      g.FillPath(Brushes.White,shape);
      g.Flush();
      if (n == 256) b.Save(ms, ImageFormat.Png);
      else {
        w.Write(40); w.Write(n); w.Write(n*2); w.Write((short)1); w.Write((short)32);
        w.Write(0); w.Write(n*n*4); w.Write(new byte[16]);
        for(int y=n-1;y>=0;y--) for(int x=0;x<n;x++) w.Write(b.GetPixel(x,y).ToArgb());
        w.Write(new byte[((n+31)/32)*4*n]);
      }
      return ms.ToArray();
    }
  }
  public static void Build(string path) {
    int[] sizes = {16,20,24,32,40,48,64,96,128,256};
    var frames = Array.ConvertAll(sizes,Draw);
    using (var writer = new BinaryWriter(File.Create(path))) {
      writer.Write((short)0); writer.Write((short)1); writer.Write((short)sizes.Length);
      var pos = 6 + sizes.Length * 16;
      for (int i=0;i<sizes.Length;i++) {
        writer.Write((byte)sizes[i]); writer.Write((byte)sizes[i]);
        writer.Write((short)0); writer.Write((short)1); writer.Write((short)32);
        writer.Write(frames[i].Length); writer.Write(pos);
        pos += frames[i].Length;
      }
      foreach (var frame in frames) writer.Write(frame);
    }
    foreach (int n in sizes) {
      // Legacy Icon treats the 256 px size byte (0) as literal zero.
      if (n == 256) {
        using (var s = new MemoryStream(frames[frames.Length-1]))
        using (var png = Image.FromStream(s)) {
          if (png.Width != n || png.Height != n) throw new InvalidDataException("PNG size");
          Console.WriteLine("Valid {0} x {0} PNG",n);
        }
        continue;
      }
      using (var icon = new Icon(path,n,n)) {
        if (icon.Width != n || icon.Height != n)
          throw new InvalidDataException("Wrong icon size " + n);
        Console.WriteLine("Valid {0} x {0}", n);
      }
    }
  }
}
'@
[DrawPathDrop]::Build((Join-Path $PSScriptRoot 'PathDrop.ico'))
