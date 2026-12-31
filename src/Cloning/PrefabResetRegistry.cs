// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;

namespace Stationeers.PrefabKit;

/// <summary>
/// Registry of cache-reset callbacks invoked during <see cref="PrefabCloneHelper.Reset"/>
/// so optional feature modules can register their own cleanup without coupling core cloning
/// code to every prefab subsystem.
/// </summary>
public static class PrefabResetRegistry {
	private static readonly object Gate = new();
	private static readonly List<Action> Callbacks = new();

	/// <summary>Registers a reset callback if not already present.</summary>
	public static void Register(Action callback) {
		if (callback == null) {
			return;
		}
		lock (Gate) {
			if (!Callbacks.Contains(callback)) {
				Callbacks.Add(callback);
			}
		}
	}

	/// <summary>Invokes all registered reset callbacks, continuing if any single callback throws.</summary>
	public static void ResetAll() {
		Action[] snapshot;
		lock (Gate) {
			if (Callbacks.Count == 0) {
				return;
			}
			snapshot = Callbacks.ToArray();
		}
		for (int i = 0; i < snapshot.Length; i++) {
			try {
				snapshot[i]();
			} catch {
				// Ensure one failing cache reset never blocks subsequent cleanup.
			}
		}
	}

	/// <summary>Removes all registered callbacks.</summary>
	public static void Clear() {
		lock (Gate) {
			Callbacks.Clear();
		}
	}
}
