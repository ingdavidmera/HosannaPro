using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace Presentador.Controls;

internal enum WorkspaceIcon
{
    Play, Stop, Blackout, Monitor, Edit, Search, Folder, Settings, Import, ColorFilter,
    Translation, Check, Alert, Add, Up, Down, Save, Delete, Link, Unlink, Close, Chevron,
    HideLayer, Previous, Next, Playlist, AddSlide, Duplicate, Document, Info, Globe, Image, Clock, Chart,
    Audio, Pause, Subtitles, Star
}

internal static class WorkspaceIcons
{
    private static readonly ConcurrentDictionary<(WorkspaceIcon Icon, Color Color, int Size), Bitmap> Cache = new();

    public static Bitmap Get(WorkspaceIcon icon, Color color, int size = 40) =>
        Cache.GetOrAdd((icon, color, size), key => Draw(key.Icon, key.Color, key.Size));

    private static Bitmap Draw(WorkspaceIcon icon, Color color, int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.ScaleTransform(size / 24f, size / 24f);
        using var pen = new Pen(color, 1.75f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var fill = new SolidBrush(color);

        void Line(params PointF[] points) => graphics.DrawLines(pen, points);
        void Shape(params PointF[] points) => graphics.DrawPolygon(pen, points);
        void Box(float x, float y, float width, float height, float radius = 2)
        {
            using var path = new GraphicsPath();
            path.AddRoundedRectangle(new RectangleF(x, y, width, height), new SizeF(radius * 2, radius * 2));
            graphics.DrawPath(pen, path);
        }

        switch (icon)
        {
            case WorkspaceIcon.Play:
                PointF[] play = [new(7, 3.8f), new(20, 12), new(7, 20.2f)];
                graphics.FillPolygon(fill, play);
                break;
            case WorkspaceIcon.Pause:
                graphics.FillRectangle(fill, 6, 4, 4, 16);
                graphics.FillRectangle(fill, 14, 4, 4, 16);
                break;
            case WorkspaceIcon.Audio:
                Line(new(6, 16), new(6, 6), new(19, 3), new(19, 14));
                Line(new(6, 10), new(19, 7));
                graphics.FillEllipse(fill, 2, 15, 5, 4);
                graphics.FillEllipse(fill, 15, 13, 5, 4);
                break;
            case WorkspaceIcon.Subtitles:
                Box(3, 5, 18, 14);
                Line(new(6, 12), new(11, 12));
                Line(new(14, 12), new(18, 12));
                Line(new(6, 15), new(8, 15));
                Line(new(11, 15), new(18, 15));
                break;
            case WorkspaceIcon.Stop:
                Box(5, 5, 14, 14, 2.5f);
                break;
            case WorkspaceIcon.Blackout:
                using (var screen = new GraphicsPath())
                {
                    screen.AddRoundedRectangle(new RectangleF(3, 4, 18, 14), new SizeF(4, 4));
                    graphics.FillPath(fill, screen);
                }
                Line(new(9, 21), new(15, 21));
                break;
            case WorkspaceIcon.Monitor:
                Box(3, 4, 18, 13);
                Line(new(12, 17), new(12, 21));
                Line(new(8, 21), new(16, 21));
                break;
            case WorkspaceIcon.Edit:
                Shape(new(4, 20), new(5, 15), new(16, 4), new(20, 8), new(9, 19));
                Line(new(14, 6), new(18, 10));
                break;
            case WorkspaceIcon.Search:
                graphics.DrawEllipse(pen, 4, 4, 11, 11);
                Line(new(13.5f, 13.5f), new(20, 20));
                break;
            case WorkspaceIcon.Star:
                Shape(new(12, 3), new(14.8f, 9), new(21.5f, 9.8f), new(16.5f, 14.4f), new(17.8f, 21),
                    new(12, 17.7f), new(6.2f, 21), new(7.5f, 14.4f), new(2.5f, 9.8f), new(9.2f, 9));
                break;
            case WorkspaceIcon.Folder:
                Shape(new(3, 6), new(9, 6), new(11, 8), new(21, 8), new(21, 19), new(3, 19));
                break;
            case WorkspaceIcon.Settings:
                var teeth = Enumerable.Range(0, 32).Select(index =>
                {
                    var angle = (index - 1.5) * Math.PI / 16;
                    var radius = index % 4 is 1 or 2 ? 9.2f : 7.3f;
                    return new PointF(12 + radius * (float)Math.Cos(angle), 12 + radius * (float)Math.Sin(angle));
                }).ToArray();
                Shape(teeth);
                graphics.DrawEllipse(pen, 9, 9, 6, 6);
                break;
            case WorkspaceIcon.Import:
                Line(new(12, 3), new(12, 14));
                Line(new(8, 10), new(12, 14), new(16, 10));
                Line(new(4, 13), new(4, 20), new(20, 20), new(20, 13));
                break;
            case WorkspaceIcon.ColorFilter:
                graphics.DrawEllipse(pen, 8, 3, 8, 8);
                graphics.DrawEllipse(pen, 4, 10, 8, 8);
                graphics.DrawEllipse(pen, 12, 10, 8, 8);
                break;
            case WorkspaceIcon.Translation:
                Line(new(3, 6), new(12, 6));
                Line(new(7.5f, 4), new(7.5f, 6));
                graphics.DrawBezier(pen, 10, 6, 10, 10, 7, 13, 3, 15);
                graphics.DrawBezier(pen, 5, 8, 6, 11, 8, 13, 11, 14);
                Line(new(12, 20), new(16.5f, 10), new(21, 20));
                Line(new(13.7f, 16.5f), new(19.3f, 16.5f));
                break;
            case WorkspaceIcon.Check:
                graphics.DrawEllipse(pen, 3.5f, 3.5f, 17, 17);
                Line(new(7.5f, 12), new(10.5f, 15), new(16.5f, 9));
                break;
            case WorkspaceIcon.Alert:
                Shape(new(12, 3.5f), new(21, 20), new(3, 20));
                Line(new(12, 9), new(12, 13.5f));
                graphics.FillEllipse(fill, 11, 15.5f, 2, 2);
                break;
            case WorkspaceIcon.Add:
                Line(new(5, 12), new(19, 12));
                Line(new(12, 5), new(12, 19));
                break;
            case WorkspaceIcon.Up:
                Line(new(6, 11), new(12, 5), new(18, 11));
                Line(new(12, 5), new(12, 19));
                break;
            case WorkspaceIcon.Down:
                Line(new(6, 13), new(12, 19), new(18, 13));
                Line(new(12, 5), new(12, 19));
                break;
            case WorkspaceIcon.Save:
                Shape(new(4, 4), new(16, 4), new(20, 8), new(20, 20), new(4, 20));
                Line(new(8, 4), new(8, 9), new(15, 9));
                Line(new(8, 20), new(8, 14), new(16, 14), new(16, 20));
                break;
            case WorkspaceIcon.Delete:
                Line(new(4, 7), new(20, 7));
                Line(new(9, 7), new(9, 4), new(15, 4), new(15, 7));
                Line(new(6, 7), new(7, 20), new(17, 20), new(18, 7));
                Line(new(10, 11), new(10, 16));
                Line(new(14, 11), new(14, 16));
                break;
            case WorkspaceIcon.Link:
                graphics.DrawArc(pen, 3, 8, 11, 8, 44, 272);
                graphics.DrawArc(pen, 10, 8, 11, 8, 224, 272);
                Line(new(8, 12), new(16, 12));
                break;
            case WorkspaceIcon.Unlink:
                graphics.DrawArc(pen, 3, 8, 8, 8, 66, 238);
                graphics.DrawArc(pen, 13, 8, 8, 8, 246, 238);
                Line(new(8, 19), new(16, 5));
                break;
            case WorkspaceIcon.Close:
                Line(new(6, 6), new(18, 18));
                Line(new(18, 6), new(6, 18));
                break;
            case WorkspaceIcon.Chevron:
                Line(new(6, 9), new(12, 15), new(18, 9));
                break;
            case WorkspaceIcon.HideLayer:
                using (var eye = new GraphicsPath())
                {
                    eye.AddBezier(3, 12, 8, 5, 16, 5, 21, 12);
                    eye.AddBezier(21, 12, 16, 19, 8, 19, 3, 12);
                    graphics.DrawPath(pen, eye);
                }
                Line(new(5, 20), new(19, 4));
                break;
            case WorkspaceIcon.Previous:
                Line(new(11, 6), new(5, 12), new(11, 18));
                Line(new(5, 12), new(19, 12));
                break;
            case WorkspaceIcon.Next:
                Line(new(13, 6), new(19, 12), new(13, 18));
                Line(new(5, 12), new(19, 12));
                break;
            case WorkspaceIcon.Playlist:
                Line(new(4, 5), new(20, 5));
                Line(new(4, 10), new(20, 10));
                Line(new(4, 15), new(12, 15));
                graphics.FillPolygon(fill, [new(16, 13), new(21, 17), new(16, 21)]);
                break;
            case WorkspaceIcon.AddSlide:
                Box(3, 5, 18, 14);
                Line(new(8, 12), new(16, 12));
                Line(new(12, 8), new(12, 16));
                break;
            case WorkspaceIcon.Duplicate:
                Box(8, 8, 12, 12);
                Line(new(5, 16), new(4, 16), new(4, 4), new(16, 4), new(16, 5));
                break;
            case WorkspaceIcon.Document:
                Shape(new(5, 3), new(14, 3), new(19, 8), new(19, 21), new(5, 21));
                Line(new(14, 3), new(14, 8), new(19, 8));
                Line(new(8, 13), new(16, 13));
                Line(new(8, 17), new(16, 17));
                break;
            case WorkspaceIcon.Info:
                graphics.DrawEllipse(pen, 3.5f, 3.5f, 17, 17);
                graphics.FillEllipse(fill, 11, 7, 2, 2);
                Line(new(12, 11), new(12, 16));
                break;
            case WorkspaceIcon.Globe:
                graphics.DrawEllipse(pen, 3.5f, 3.5f, 17, 17);
                graphics.DrawEllipse(pen, 8, 3.5f, 8, 17);
                Line(new(4, 12), new(20, 12));
                break;
            case WorkspaceIcon.Image:
                Box(3, 4, 18, 16);
                graphics.FillEllipse(fill, 7, 7, 3, 3);
                Line(new(4, 17), new(10, 12), new(13, 15), new(17, 11), new(20, 14));
                break;
            case WorkspaceIcon.Clock:
                graphics.DrawEllipse(pen, 3.5f, 3.5f, 17, 17);
                Line(new(12, 7), new(12, 12), new(16, 14.5f));
                break;
            case WorkspaceIcon.Chart:
                Line(new(4, 4), new(4, 20), new(21, 20));
                Line(new(9, 16), new(9, 11));
                Line(new(14, 16), new(14, 7));
                Line(new(19, 16), new(19, 9));
                break;
        }

        return bitmap;
    }
}
