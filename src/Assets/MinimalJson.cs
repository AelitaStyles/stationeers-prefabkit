// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Stationeers.PrefabKit;

/// <summary>
/// Minimal, zero-dependency JSON parser for reading glTF 2.0 metadata on <c>net48</c>.
/// Produces <see cref="Dictionary{TKey, TValue}"/>, <see cref="List{T}"/>, <see cref="string"/>,
/// <see cref="double"/>, <see cref="bool"/>, and <c>null</c>.
/// </summary>
internal static class MinimalJson {
	/// <summary>Parses a JSON document string into its root value.</summary>
	public static object Parse(string json) {
		if (string.IsNullOrEmpty(json)) {
			throw new FormatException("JSON input is empty.");
		}
		Parser parser = new(json);
		object value = parser.ReadValue();
		parser.SkipWhitespace();
		return value;
	}

	private sealed class Parser {
		private readonly string _s;
		private int _pos;

		public Parser(string s) {
			_s = s;
		}

		public object ReadValue() {
			SkipWhitespace();
			if (_pos >= _s.Length) {
				throw new FormatException("Unexpected end of JSON.");
			}

			char c = _s[_pos];
			return c switch {
				'{' => ReadObject(),
				'[' => ReadArray(),
				'"' => ReadString(),
				't' => ReadLiteral("true", true),
				'f' => ReadLiteral("false", false),
				'n' => ReadLiteral("null", null),
				_ when c == '-' || (c >= '0' && c <= '9') => ReadNumber(),
				_ => throw new FormatException($"Unexpected JSON token '{c}' at position {_pos}.")
			};
		}

		public void SkipWhitespace() {
			while (_pos < _s.Length) {
				char c = _s[_pos];
				if (c == ' ' || c == '\t' || c == '\r' || c == '\n') {
					_pos++;
				} else {
					break;
				}
			}
		}

		private Dictionary<string, object> ReadObject() {
			_pos++; // '{'
			Dictionary<string, object> dict = new(StringComparer.Ordinal);
			SkipWhitespace();
			if (TryConsume('}')) {
				return dict;
			}

			while (true) {
				ReadObjectProperty(dict);
				SkipWhitespace();
				if (TryConsume('}')) {
					return dict;
				}
				ExpectChar(',', "or '}'");
			}
		}

		private void ReadObjectProperty(Dictionary<string, object> dict) {
			SkipWhitespace();
			if (_pos >= _s.Length || _s[_pos] != '"') {
				throw new FormatException($"Expected string key at position {_pos}.");
			}
			string key = ReadString();
			SkipWhitespace();
			ExpectChar(':', $"after key '{key}'");
			dict[key] = ReadValue();
		}

		private bool TryConsume(char expected) {
			if (_pos < _s.Length && _s[_pos] == expected) {
				_pos++;
				return true;
			}
			return false;
		}

		private void ExpectChar(char expected, string context) {
			if (_pos >= _s.Length) {
				throw new FormatException("Unterminated JSON container.");
			}
			if (_s[_pos] != expected) {
				throw new FormatException($"Expected '{expected}' {context} at position {_pos}.");
			}
			_pos++;
		}

		private List<object> ReadArray() {
			_pos++; // '['
			List<object> list = new();
			SkipWhitespace();
			if (TryConsume(']')) {
				return list;
			}

			while (true) {
				list.Add(ReadValue());
				SkipWhitespace();
				if (TryConsume(']')) {
					return list;
				}
				ExpectChar(',', "or ']'");
			}
		}

		private string ReadString() {
			_pos++; // opening '"'
			StringBuilder sb = new();
			while (_pos < _s.Length) {
				char c = _s[_pos++];
				if (c == '"') {
					return sb.ToString();
				}
				sb.Append(c == '\\' ? ReadEscapeChar() : c);
			}
			throw new FormatException("Unterminated JSON string.");
		}

		private char ReadEscapeChar() {
			if (_pos >= _s.Length) {
				throw new FormatException("Unterminated escape sequence in JSON string.");
			}
			char esc = _s[_pos++];
			return esc switch {
				'"' => '"',
				'\\' => '\\',
				'/' => '/',
				'b' => '\b',
				'f' => '\f',
				'n' => '\n',
				'r' => '\r',
				't' => '\t',
				'u' => ReadUnicodeEscape(),
				_ => throw new FormatException($"Unknown escape '\\{esc}' at position {_pos - 1}.")
			};
		}

		private char ReadUnicodeEscape() {
			if (_pos + 4 > _s.Length) {
				throw new FormatException("Incomplete \\u escape in JSON string.");
			}
			int code = int.Parse(_s.Substring(_pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			_pos += 4;
			return (char)code;
		}

		private double ReadNumber() {
			int start = _pos;
			TryConsume('-');
			SkipDigits();
			if (TryConsume('.')) {
				SkipDigits();
			}
			SkipExponent();
			string slice = _s.Substring(start, _pos - start);
			return double.Parse(slice, NumberStyles.Float, CultureInfo.InvariantCulture);
		}

		private void SkipDigits() {
			while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') {
				_pos++;
			}
		}

		private void SkipExponent() {
			if (_pos >= _s.Length || (_s[_pos] != 'e' && _s[_pos] != 'E')) {
				return;
			}
			_pos++;
			if (_pos < _s.Length && (_s[_pos] == '+' || _s[_pos] == '-')) {
				_pos++;
			}
			SkipDigits();
		}

		private object ReadLiteral(string literal, object value) {
			if (_pos + literal.Length > _s.Length || string.CompareOrdinal(_s, _pos, literal, 0, literal.Length) != 0) {
				throw new FormatException($"Expected '{literal}' at position {_pos}.");
			}
			_pos += literal.Length;
			return value;
		}
	}
}
