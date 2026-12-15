using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foster.Framework.JsonConverters;

namespace Foster.Framework;

/// <summary>
/// A 2D Floating-Point Line Segment
/// </summary>
[StructLayout(LayoutKind.Sequential), JsonConverter(typeof(JsonConverter))]
public struct Line(Vector2 from, Vector2 to) : IConvexShape, IEquatable<Line>
{
	/// <summary>
	/// The First point of the Line
	/// </summary>
	public Vector2 From = from;

	/// <summary>
	/// The Second point of the Line
	/// </summary>
	public Vector2 To = to;

	/// <summary>
	/// The bounding rectangle of the Line
	/// </summary>
	public readonly Rect Bounds => Rect.Between(From, To);

	/// <summary>
	/// The center point of the Line
	/// </summary>
	public readonly Vector2 Center => (From + To) / 2;

	/// <summary>
	/// The length of the Line
	/// </summary>
	public readonly float Length => (To - From).Length();

	/// <summary>
	/// The length of the line, squared
	/// </summary>
	public readonly float LengthSquared => (To - From).LengthSquared();

	/// <summary>
	/// The normalized vector of the Line direction
	/// </summary>
	public readonly Vector2 Direction => (To - From).Normalized();

	public Line(float x1, float y1, float x2, float y2)
		: this(new(x1, y1), new Vector2(x2, y2))
	{

	}

	public Line(Vector2 from, float toX, float toY)
		: this(from, new(toX, toY))
	{

	}

	public Line(float fromX, float fromY, Vector2 to)
		: this(new(fromX, fromY), to)
	{

	}

	readonly int IConvexShape.Points => 2;
	readonly int IConvexShape.Axes => 1;

	readonly Vector2 IConvexShape.GetAxis(int index)
	{
		var axis = (To - From).Normalized();
		return new Vector2(axis.Y, -axis.X);
	}

	readonly Vector2 IConvexShape.GetPoint(int index)
		=> index switch
		{
			0 => From,
			1 => To,
			_ => throw new IndexOutOfRangeException()
		};

	/// <summary>
	/// Get a point along the line as a percent from <see cref="From"/> to <see cref="To"/>
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 On(float percent)
		=> Vector2.Lerp(From, To, percent);

	/// <summary>
	/// Get a point along the line as a percent from <see cref="From"/> to <see cref="To"/>, clamped from 0-1
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 OnClamped(float percent)
		=> Vector2.Lerp(From, To, Calc.Clamp(percent));

	public readonly void Project(in Vector2 axis, out float min, out float max)
	{
		min = float.MaxValue;
		max = float.MinValue;

		var dot = From.X * axis.X + From.Y * axis.Y;
		min = Math.Min(dot, min);
		max = Math.Max(dot, max);
		dot = To.X * axis.X + To.Y * axis.Y;
		min = Math.Min(dot, min);
		max = Math.Max(dot, max);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float ClosestTUnclamped(in Vector2 to)
		=> Vector2.Dot(to - From, To - From) / (To - From).LengthSquared();

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float ClosestT(in Vector2 to)
		=> Calc.Clamp(ClosestTUnclamped(to));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 ClosestPoint(in Vector2 to)
		=> On(ClosestT(to));

	/// <summary>
	/// Get the closest points on each line
	/// </summary>
	public readonly (Vector2 A, Vector2 B) ClosestPoints(in Line other)
	{
		var v1 = To - From;
		var v2 = other.To - other.From;
		var w = From - other.From;

		float a = Vector2.Dot(v1, v1); // = to v1.LengthSquared()
		float b = Vector2.Dot(v1, v2);
		float c = Vector2.Dot(v2, v2); // = to v2.LengthSquared()
		float d = Vector2.Dot(v1, w);
		float e = Vector2.Dot(v2, w);

		float denominator = a * c - b * b;
		float s, t;

		if (denominator < 1e-8f)
		{
			// lines are parallel (within error), so default to endpoint
			s = 0;
			t = float.Clamp(e / c, 0, 1); // Project an endpoint onto the other segment
		}
		else
		{
			s = (b * e - c * d) / denominator;
			t = (a * e - b * d) / denominator;

			// Clamp 's' and 't' to the range [0, 1] to ensure points stay on the segments
			s = float.Clamp(s, 0, 1);
			t = float.Clamp(t, 0, 1);
		}

		var closest1 = From + s * v1;
		var closest2 = other.From + t * v2;
		return (closest1, closest2);
	}

	/// <summary>
	/// Create a <see cref="Quad"/> from this <see cref="Line"/>, with clockwise winding
	/// </summary>
	/// <param name="thickness">The width of the resulting <see cref="Quad"/> along the perpendicular of the <see cref="Line"/>'s direction</param>
	public readonly Quad ToQuad(float thickness)
	{
		var perp = Direction.TurnLeft() * thickness/2;
		return new(From + perp, To + perp, To - perp, From - perp);
	}

	/// <summary>
	/// Get the shortest distance between the two lines
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float ClosestDistance(in Line other)
	{
		var (a, b) = ClosestPoints(other);
		return Vector2.Distance(a, b);
	}

	/// <summary>
	/// Get the shortest distance squared between the two lines
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float ClosestDistanceSquared(in Line other)
	{
		var (a, b) = ClosestPoints(other);
		return Vector2.DistanceSquared(a, b);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquared(in Vector2 to)
		=> Vector2.DistanceSquared(ClosestPoint(to), to);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float Distance(in Vector2 to)
		=> Vector2.Distance(ClosestPoint(to), to);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Intersects(in Rect rect)
		=> rect.Overlaps(this);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Intersects(in Circle circle)
		=> circle.Overlaps(this);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Intersects(in Line other)
		=> Intersects(other, out _);

	/// <summary>
	/// Returns true if the Line intersects any of the edges of the Quad, and outputs the first intersection point.<br/>
	/// It is possible for the line to intersect multiple edges of the Quad, but these are ignored.
	/// </summary>
	public readonly bool Intersects(in Quad quad, out Vector2 point)
	{
		foreach (var line in quad.Lines)
			if (Intersects(line, out point))
				return true;

		point = default;
		return false;
	}

	/// <summary>
	/// Returns true if the Line intersects the Rectangle, and outputs the first intersection point.<br/>
	/// It is possible for the line to intersect multiple edges of the Rectangle, but these are ignored.
	/// </summary>
	public readonly bool Intersects(in Rect rect, out Vector2 point)
	{
		foreach (var line in rect.Edges)
			if (Intersects(line, out point))
				return true;

		// TODO: Noel: should this really return true?
		// It doesn't intersect the Rectangle... it's just inside it.
		if (rect.Contains(From))
		{
			point = From;
			return true;
		}
		else if (rect.Contains(To))
		{
			point = To;
			return true;
		}

		point = default;
		return false;
	}

	/// <summary>
	/// Returns true if the Line intersects another Line, and outputs the intersection point
	/// </summary>
    public readonly bool Intersects(in Line other, out Vector2 point)
    {
		point = default;

		var b = To - From;
		var d = other.To - other.From;
		var bDotDPerp = b.X * d.Y - b.Y * d.X;

		// if b dot d == 0, it means the lines are parallel so have infinite intersection points
		if (bDotDPerp == 0)
			return false;

		var c = other.From - From;
		var t = (c.X * d.Y - c.Y * d.X) / bDotDPerp;
		if (t is < 0 or > 1)
			return false;

		var u = (c.X * b.Y - c.Y * b.X) / bDotDPerp;
		if (u is < 0 or > 1)
			return false;

		point = From + b * t;
		return true;
    }

	public static Line operator +(Line a, Vector2 b) => new(a.From + b, a.To + b);
	public static Line operator -(Line a, Vector2 b) => new(a.From - b, a.To - b);
	public static bool operator ==(Line left, Line right) => left.Equals(right);
	public static bool operator !=(Line left, Line right) => !(left == right);

	public static implicit operator Line(LineInt l) => new(l.From, l.To);
	public static explicit operator LineInt(Line l) => new((Point2)l.From, (Point2)l.To);

	public bool Equals(Line other) => From.Equals(other.From) && To.Equals(other.To);
	public override bool Equals(object? obj) => obj is Line other && Equals(other);
	public override int GetHashCode() => HashCode.Combine(From, To);

	public class JsonConverter()
		: FloatVectorJsonConverter<Line>([["X1"], ["Y1"], ["X2"], ["Y2"]]);
}

