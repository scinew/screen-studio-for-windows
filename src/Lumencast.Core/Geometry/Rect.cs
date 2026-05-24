namespace Lumencast.Core.Geometry;

public readonly record struct Rect(double X, double Y, double Width, double Height)
{
    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public Vec2 Center => new(X + Width * 0.5, Y + Height * 0.5);
    public Vec2 Size => new(Width, Height);

    public bool Contains(Vec2 p) => p.X >= Left && p.X < Right && p.Y >= Top && p.Y < Bottom;

    public Rect Inflate(double dx, double dy) => new(X - dx, Y - dy, Width + 2 * dx, Height + 2 * dy);

    public Rect ScaleAroundCenter(double s)
    {
        var c = Center;
        var w = Width * s;
        var h = Height * s;
        return new Rect(c.X - w * 0.5, c.Y - h * 0.5, w, h);
    }

    public Rect ClampInside(Rect bounds)
    {
        var x = Math.Max(bounds.Left, Math.Min(X, bounds.Right - Width));
        var y = Math.Max(bounds.Top, Math.Min(Y, bounds.Bottom - Height));
        return new Rect(x, y, Width, Height);
    }
}
