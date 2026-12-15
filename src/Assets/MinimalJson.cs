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
			if (_pos < _s.Length && _s[_pos] == '}') {
				_pos++;
				return dict;
			}

			while (true) {
				SkipWhitespace();
				if (_pos >= _s.Length || _s[_pos] != '"') {
					throw new FormatException($"Expected string key at position {_pos}.");
				}
				string key = ReadString();
				SkipWhitespace();
				if (_pos >= _s.Length || _s[_pos] != ':') {
					throw new FormatException($"Expected ':' after key '{key}' at position {_pos}.");
				}
				_pos++;
				dict[key] = ReadValue();
				SkipWhitespace();
				if (_pos >= _s.Length) {
					throw new FormatException("Unterminated JSON object.");
				}
				if (_s[_pos] == '}') {
					_pos++;
					return dict;
				}
				if (_s[_pos] != ',') {
					throw new FormatException($"Expected ',' or '}}' at position {_pos}.");
				}
				_pos++;
			}
		}

		private List<object> ReadArray() {
			_pos++; // '['
			List<object> list = new();
			SkipWhitespace();
			if (_pos < _s.Length && _s[_pos] == ']') {
				_pos++;
				return list;
			}

			while (true) {
				list.Add(ReadValue());
				SkipWhitespace();
				if (_pos >= _s.Length) {
					throw new FormatException("Unterminated JSON array.");
				}
				if (_s[_pos] == ']') {
					_pos++;
					return list;
				}
				if (_s[_pos] != ',') {
					throw new FormatException($"Expected ',' or ']' at position {_pos}.");
				}
				_pos++;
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
				if (c == '\\') {
					if (_pos >= _s.Length) {
						throw new FormatException("Unterminated escape sequence in JSON string.");
					}
					char esc = _s[_pos++];
					switch (esc) {
						case '"': sb.Append('"'); break;
						case '\\': sb.Append('\\'); break;
						case '/': sb.Append('/'); break;
						case 'b': sb.Append('\b'); break;
						case 'f': sb.Append('\f'); break;
						case 'n': sb.Append('\n'); break;
						case 'r': sb.Append('\r'); break;
						case 't': sb.Append('\t'); break;
						case 'u':
							if (_pos + 4 > _s.Length) {
								throw new FormatException("Incomplete \\u escape in JSON string.");
							}
							int code = int.Parse(_s.Substring(_pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
							sb.Append((char)code);
							_pos += 4;
							break;
						default:
							throw new FormatException($"Unknown escape '\\{esc}' at position {_pos - 1}.");
					}
				} else {
					sb.Append(c);
				}
			}
			throw new FormatException("Unterminated JSON string.");
		}

		private double ReadNumber() {
			int start = _pos;
			if (_s[_pos] == '-') _pos++;
			while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
			if (_pos < _s.Length && _s[_pos] == '.') {
				_pos++;
				while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
			}
			if (_pos < _s.Length && (_s[_pos] == 'e' || _s[_pos] == 'E')) {
				_pos++;
				if (_pos < _s.Length && (_s[_pos] == '+' || _s[_pos] == '-')) _pos++;
				while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
			}
			string slice = _s.Substring(start, _pos - start);
			return double.Parse(slice, NumberStyles.Float, CultureInfo.InvariantCulture);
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
