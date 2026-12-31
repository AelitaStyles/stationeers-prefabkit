// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Generates 3D vector triangle geometry in Stationeers' native <c>5x5</c> geometric block typeface
/// (matching vanilla <c>StructureLogicCompare</c>, <c>StructureLogicReader</c>, and <c>StructureLogicSelect</c>
/// silkscreen polygons).
/// </summary>
internal static class LogicUnitVectorFont {
	/// <summary>Standard glyph height in grid units.</summary>
	public const float GlyphHeightUnits = 5f;

	/// <summary>Horizontal spacing between adjacent characters in grid units.</summary>
	public const float CharSpacingUnits = 1f;

	/// <summary>Vertical spacing between lines in grid units.</summary>
	public const float LineSpacingUnits = 2f;

	/// <summary>Vertical anchor mode for laid-out vector text blocks.</summary>
	public enum VerticalAlign {
		/// <summary>Block is vertically centred on the anchor point.</summary>
		Middle,
		/// <summary>Top edge of the text block sits at the anchor point (grows downward).</summary>
		Top,
		/// <summary>Bottom edge of the text block sits at the anchor point (grows upward).</summary>
		Bottom
	}

	/// <summary>Advance width and triangulated 2D outline vertices for a single vector glyph.</summary>
	private readonly struct GlyphDef {
		public readonly float Width;
		public readonly Vector2[] TriVerts;

		public GlyphDef(float width, Vector2[] triVerts) {
			Width = width;
			TriVerts = triVerts;
		}
	}

	private static readonly Dictionary<char, GlyphDef> Glyphs = BuildGlyphTable();

	/// <summary>Measures the maximum line width (in grid units) of <paramref name="text"/>.</summary>
	public static float MeasureMaxLineUnits(string text) {
		if (string.IsNullOrEmpty(text)) {
			return 0f;
		}
		string[] lines = text.Split('\n');
		float max = 0f;
		for (int i = 0; i < lines.Length; i++) {
			float w = MeasureLineUnits(lines[i]);
			if (w > max) {
				max = w;
			}
		}
		return max;
	}

	/// <summary>
	/// Appends front-facing <c>+Z</c> vector triangles for <paramref name="text"/> onto <paramref name="positions"/>.
	/// On a <c>+Z</c> Stationeers faceplate, <c>+X</c> is visual left and <c>-X</c> is visual right.
	/// </summary>
	public static void AppendText(
		List<Vector3> positions,
		string text,
		Vector2 anchorChipPos,
		float cellSize,
		float surfaceZ,
		VerticalAlign verticalAlign = VerticalAlign.Middle
	) {
		if (positions == null || string.IsNullOrEmpty(text) || cellSize <= 0f) {
			return;
		}

		string[] lines = text.Split('\n');
		int lineCount = lines.Length;
		float blockHeightUnits = lineCount * GlyphHeightUnits + (lineCount - 1) * LineSpacingUnits;

		float topUnitOffset = verticalAlign switch {
			VerticalAlign.Top => 0f,
			VerticalAlign.Bottom => blockHeightUnits,
			_ => blockHeightUnits * 0.5f
		};

		for (int row = 0; row < lineCount; row++) {
			string line = lines[row];
			float lineUnits = MeasureLineUnits(line);
			if (lineUnits <= 0f) {
				continue;
			}

			float lineTopUnits = topUnitOffset - row * (GlyphHeightUnits + LineSpacingUnits);
			float lineBottomY = anchorChipPos.y + (lineTopUnits - GlyphHeightUnits) * cellSize;
			float leftChipX = anchorChipPos.x + 0.5f * lineUnits * cellSize;

			AppendLine(positions, line, leftChipX, lineBottomY, cellSize, surfaceZ);
		}
	}

	private static void AppendLine(
		List<Vector3> positions,
		string line,
		float leftChipX,
		float lineBottomY,
		float cellSize,
		float surfaceZ
	) {
		float cursorU = 0f;
		for (int i = 0; i < line.Length; i++) {
			char ch = char.ToUpperInvariant(line[i]);
			if (ch == '\r') {
				continue;
			}
			if (ch == ' ') {
				cursorU += 3f + CharSpacingUnits;
				continue;
			}
			if (!Glyphs.TryGetValue(ch, out GlyphDef glyph)) {
				cursorU += 3f + CharSpacingUnits;
				continue;
			}

			Vector2[] verts = glyph.TriVerts;
			for (int t = 0; t + 2 < verts.Length; t += 3) {
				EmitTriangle(positions, verts[t], verts[t + 1], verts[t + 2], cursorU, leftChipX, lineBottomY, cellSize, surfaceZ);
			}
			cursorU += glyph.Width + CharSpacingUnits;
		}
	}

	private static void EmitTriangle(
		List<Vector3> positions,
		Vector2 a,
		Vector2 b,
		Vector2 c,
		float cursorU,
		float leftChipX,
		float lineBottomY,
		float cellSize,
		float surfaceZ
	) {
		Vector3 pa = new(leftChipX - (cursorU + a.x) * cellSize, lineBottomY + a.y * cellSize, surfaceZ);
		Vector3 pb = new(leftChipX - (cursorU + b.x) * cellSize, lineBottomY + b.y * cellSize, surfaceZ);
		Vector3 pc = new(leftChipX - (cursorU + c.x) * cellSize, lineBottomY + c.y * cellSize, surfaceZ);

		// Ensure clockwise screen winding from +Z (cross.z > 0 in Unity left-handed coordinates).
		float crossZ = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x);
		if (Mathf.Abs(crossZ) < 1e-10f) {
			return;
		}
		positions.Add(pa);
		if (crossZ > 0f) {
			positions.Add(pb);
			positions.Add(pc);
		} else {
			positions.Add(pc);
			positions.Add(pb);
		}
	}

	private static float MeasureLineUnits(string line) {
		if (string.IsNullOrEmpty(line)) {
			return 0f;
		}
		float total = 0f;
		int count = 0;
		for (int i = 0; i < line.Length; i++) {
			char ch = char.ToUpperInvariant(line[i]);
			if (ch == '\r') {
				continue;
			}
			float w = 3f;
			if (ch != ' ' && Glyphs.TryGetValue(ch, out GlyphDef g)) {
				w = g.Width;
			}
			total += w;
			count++;
		}
		return count > 0 ? total + (count - 1) * CharSpacingUnits : 0f;
	}

	private static Dictionary<char, GlyphDef> BuildGlyphTable() {
		var map = new Dictionary<char, GlyphDef>(40);
		AddLettersAToM(map);
		AddLettersNToZ(map);
		AddDigitsAndPunctuation(map);
		return map;
	}

	private static void AddLettersAToM(Dictionary<char, GlyphDef> m) {
		m['A'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 4, 4, 5); b.Rect(1, 2, 4, 3); });
		m['B'] = Build(5f, b => {
			b.Rect(0, 0, 1, 5); b.Rect(1, 4, 4, 5); b.Rect(1, 2, 4, 3); b.Rect(1, 0, 4, 1);
			b.Rect(4, 3, 5, 4); b.Rect(4, 1, 5, 2);
		});
		m['C'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(1, 4, 5, 5); b.Rect(1, 0, 5, 1); });
		m['D'] = Build(5f, b => {
			b.Rect(0, 0, 1, 5); b.Rect(1, 4, 4, 5); b.Rect(1, 0, 4, 1); b.Rect(4, 1, 5, 4);
			b.Tri(4, 5, 5, 4, 4, 4); b.Tri(4, 1, 5, 1, 4, 0);
		});
		m['E'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(1, 4, 5, 5); b.Rect(1, 2, 3, 3); b.Rect(1, 0, 5, 1); });
		m['F'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(1, 4, 5, 5); b.Rect(1, 2, 3, 3); });
		m['G'] = Build(5f, b => {
			b.Rect(0, 0, 1, 5); b.Rect(1, 4, 5, 5); b.Rect(1, 0, 5, 1); b.Rect(4, 1, 5, 3); b.Rect(2, 2, 4, 3);
		});
		m['H'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 2, 4, 3); });
		m['I'] = Build(1f, b => b.Rect(0, 0, 1, 5));
		m['J'] = Build(5f, b => { b.Rect(4, 0, 5, 5); b.Rect(0, 0, 4, 1); b.Rect(0, 1, 1, 2); });
		m['K'] = Build(5f, b => {
			b.Rect(0, 0, 1, 5); b.Rect(1, 2, 2.2f, 3);
			b.Quad(2f, 3f, 4f, 5f, 5f, 5f, 2.9f, 2.5f);
			b.Quad(2f, 2f, 2.9f, 2.5f, 5f, 0f, 3.8f, 0f);
		});
		m['L'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(1, 0, 5, 1); });
		m['M'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(2, 0, 3, 4); b.Rect(4, 0, 5, 5); b.Rect(1, 4, 4, 5); });
	}

	private static void AddLettersNToZ(Dictionary<char, GlyphDef> m) {
		// Authentic Stationeers block-font 'N' (top-bridged arch matching vanilla UNIT / IN).
		m['N'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 4, 4, 5); });
		m['O'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 4, 4, 5); b.Rect(1, 0, 4, 1); });
		m['P'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(1, 4, 5, 5); b.Rect(1, 2, 5, 3); b.Rect(4, 3, 5, 4); });
		m['Q'] = Build(5f, b => {
			b.Rect(0, 1, 1, 5); b.Rect(4, 1, 5, 5); b.Rect(1, 4, 4, 5); b.Rect(1, 1, 4, 2); b.Rect(3, 0, 5, 1);
		});
		m['R'] = Build(5f, b => {
			b.Rect(0, 0, 1, 5); b.Rect(1, 4, 5, 5); b.Rect(1, 2, 5, 3); b.Rect(4, 3, 5, 4);
			b.Quad(1.7f, 2f, 3.0f, 2f, 4.5f, 0f, 3.3f, 0f);
		});
		m['S'] = Build(5f, b => {
			b.Rect(0, 4, 5, 5); b.Rect(0, 2, 5, 3); b.Rect(0, 0, 5, 1); b.Rect(0, 3, 1, 4); b.Rect(4, 1, 5, 2);
		});
		m['T'] = Build(5f, b => { b.Rect(0, 4, 5, 5); b.Rect(2, 0, 3, 4); });
		m['U'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 0, 4, 1); });
		m['V'] = Build(5f, b => {
			b.Rect(0, 2, 1, 5); b.Rect(4, 2, 5, 5);
			b.Quad(0, 2, 1, 2.3f, 2.4f, 1f, 2, 0);
			b.Quad(2, 0, 2.4f, 1f, 2.6f, 1f, 3, 0);
			b.Quad(3, 0, 2.6f, 1f, 4, 2.3f, 5, 2);
		});
		m['W'] = Build(5f, b => { b.Rect(0, 0, 1, 5); b.Rect(2, 1, 3, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 0, 4, 1); });
		m['X'] = Build(5f, b => {
			b.Quad(0, 5, 1.1f, 5, 5, 0, 3.9f, 0);
			b.Quad(3.9f, 5, 5, 5, 1.1f, 0, 0, 0);
		});
		m['Y'] = Build(5f, b => { b.Rect(0, 2, 1, 5); b.Rect(4, 2, 5, 5); b.Rect(1, 2, 4, 3); b.Rect(2, 0, 3, 2); });
		m['Z'] = Build(5f, b => { b.Rect(0, 4, 5, 5); b.Rect(0, 0, 5, 1); b.Quad(0, 1, 3.8f, 4, 5, 4, 1.2f, 1); });
	}

	private static void AddDigitsAndPunctuation(Dictionary<char, GlyphDef> m) {
		m['0'] = m['O'];
		m['1'] = Build(2f, b => { b.Rect(1, 0, 2, 5); b.Rect(0, 4, 1, 5); });
		m['2'] = Build(5f, b => {
			b.Rect(0, 4, 5, 5); b.Rect(4, 3, 5, 4); b.Rect(0, 2, 5, 3); b.Rect(0, 1, 1, 2); b.Rect(0, 0, 5, 1);
		});
		m['3'] = Build(5f, b => {
			b.Rect(0, 4, 5, 5); b.Rect(0, 2, 5, 3); b.Rect(0, 0, 5, 1); b.Rect(4, 1, 5, 4);
		});
		m['4'] = Build(5f, b => { b.Rect(0, 2, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 2, 4, 3); });
		m['5'] = m['S'];
		m['6'] = Build(5f, b => {
			b.Rect(0, 0, 1, 5); b.Rect(1, 4, 5, 5); b.Rect(1, 2, 5, 3); b.Rect(1, 0, 5, 1); b.Rect(4, 1, 5, 2);
		});
		m['7'] = Build(5f, b => { b.Rect(0, 4, 5, 5); b.Rect(4, 0, 5, 4); });
		m['8'] = Build(5f, b => {
			b.Rect(0, 0, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 4, 4, 5); b.Rect(1, 2, 4, 3); b.Rect(1, 0, 4, 1);
		});
		m['9'] = Build(5f, b => {
			b.Rect(0, 2, 1, 5); b.Rect(4, 0, 5, 5); b.Rect(1, 4, 4, 5); b.Rect(1, 2, 4, 3); b.Rect(0, 0, 4, 1);
		});
		m['.'] = Build(1f, b => b.Rect(0, 0, 1, 1));
		m['-'] = Build(3f, b => b.Rect(0, 2, 3, 3));
		m[':'] = Build(1f, b => { b.Rect(0, 1, 1, 2); b.Rect(0, 3, 1, 4); });
		m['/'] = Build(4f, b => b.Quad(0, 0, 1, 0, 4, 5, 3, 5));
	}

	private static GlyphDef Build(float width, Action<GlyphBuilder> build) {
		GlyphBuilder builder = new();
		build(builder);
		return new GlyphDef(width, builder.ToArray());
	}

	/// <summary>Accumulator for emitting triangulated 2D strokes while constructing a <see cref="GlyphDef"/>.</summary>
	private sealed class GlyphBuilder {
		private readonly List<Vector2> _verts = new(24);

		/// <summary>Appends an axis-aligned rectangle as two triangles.</summary>
		public void Rect(float x0, float y0, float x1, float y1) =>
			Quad(x0, y0, x0, y1, x1, y1, x1, y0);

		/// <summary>Appends a quad defined by four 2D corners as two triangles.</summary>
		public void Quad(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy) {
			Tri(ax, ay, bx, by, cx, cy);
			Tri(ax, ay, cx, cy, dx, dy);
		}

		/// <summary>Appends a single 2D triangle.</summary>
		public void Tri(float ax, float ay, float bx, float by, float cx, float cy) {
			_verts.Add(new Vector2(ax, ay));
			_verts.Add(new Vector2(bx, by));
			_verts.Add(new Vector2(cx, cy));
		}

		/// <summary>Returns the accumulated triangle vertex list as an array.</summary>
		public Vector2[] ToArray() => _verts.ToArray();
	}
}
