// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;

namespace Stationeers.PrefabKit;

/// <summary>Decoded PCM audio data ready to upload to a Unity <c>AudioClip</c>.</summary>
internal sealed class WavAudioData {
	public float[] Samples;
	public int Channels;
	public int SampleRate;
}

/// <summary>
/// Pure-C# synchronous RIFF/WAVE decoder supporting uncompressed PCM (8-bit, 16-bit, 24-bit),
/// 4-bit Microsoft IMA-ADPCM (format tag <c>0x0011</c>, mono and stereo), and
/// <c>WAVE_FORMAT_EXTENSIBLE</c> (<c>0xFFFE</c>) wrappers around either format.
/// </summary>
internal static class WavAudioDecoder {
	private const ushort FormatPcm = 0x0001;
	private const ushort FormatImaAdpcm = 0x0011;
	private const ushort FormatExtensible = 0xFFFE;

	private static readonly int[] ImaIndexTable = {
		-1, -1, -1, -1, 2, 4, 6, 8,
		-1, -1, -1, -1, 2, 4, 6, 8
	};

	private static readonly int[] ImaStepTable = {
		7, 8, 9, 10, 11, 12, 13, 14, 16, 17,
		19, 21, 23, 25, 28, 31, 34, 37, 41, 45,
		50, 55, 60, 66, 73, 80, 88, 97, 107, 118,
		130, 143, 157, 173, 190, 209, 230, 253, 279, 307,
		337, 371, 408, 449, 494, 544, 598, 658, 724, 796,
		876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066,
		2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358,
		5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899,
		15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767
	};

	/// <summary>Parsed RIFF/WAVE <c>fmt</c>, <c>fact</c>, and <c>data</c> chunk metadata.</summary>
	private struct WavHeaderInfo {
		public ushort AudioFormat;
		public int Channels;
		public int SampleRate;
		public int BlockAlign;
		public int BitsPerSample;
		public int SamplesPerBlock;
		public bool FoundFmt;
		public int DataOffset;
		public int DataLength;
		public int FactSampleCount;
	}

	/// <summary>Decodes a RIFF/WAVE byte buffer into normalised <c>[-1, 1]</c> float samples.</summary>
	public static WavAudioData Decode(byte[] wavBytes) {
		if (wavBytes == null || wavBytes.Length < 44) {
			throw new FormatException("WAV data is too short.");
		}
		if (BinaryAssetHelper.ReadUInt32(wavBytes, 0) != 0x46464952 || BinaryAssetHelper.ReadUInt32(wavBytes, 8) != 0x45564157) {
			throw new FormatException("Invalid RIFF/WAVE header.");
		}

		WavHeaderInfo info = ParseChunks(wavBytes);
		if (!info.FoundFmt || info.DataOffset < 0 || info.Channels <= 0 || info.SampleRate <= 0) {
			throw new FormatException("WAV file is missing required fmt or data chunks.");
		}

		float[] samples = info.AudioFormat switch {
			FormatPcm => DecodePcm(wavBytes, info.DataOffset, info.DataLength, info.BitsPerSample),
			FormatImaAdpcm => DecodeImaAdpcm(wavBytes, info),
			_ => throw new FormatException($"Unsupported WAV audio format 0x{info.AudioFormat:X4}.")
		};

		return new WavAudioData {
			Samples = samples,
			Channels = info.Channels,
			SampleRate = info.SampleRate
		};
	}

	private static WavHeaderInfo ParseChunks(byte[] wavBytes) {
		WavHeaderInfo info = new() { DataOffset = -1, FactSampleCount = -1 };
		int pos = 12;
		while (pos + 8 <= wavBytes.Length) {
			uint chunkId = BinaryAssetHelper.ReadUInt32(wavBytes, pos);
			int chunkSize = ClampChunkSize(BinaryAssetHelper.ReadUInt32(wavBytes, pos + 4), pos + 8, wavBytes.Length);
			pos += 8;
			ProcessChunk(wavBytes, chunkId, pos, chunkSize, ref info);
			pos += chunkSize + (chunkSize & 1);
		}
		return info;
	}

	private static int ClampChunkSize(uint chunkSize, int dataStart, int totalLength) {
		long remaining = Math.Max(0, totalLength - dataStart);
		return chunkSize > (ulong)remaining ? (int)remaining : (int)chunkSize;
	}

	private static void ProcessChunk(byte[] wavBytes, uint chunkId, int pos, int chunkSize, ref WavHeaderInfo info) {
		if (chunkId == 0x20746D66 && chunkSize >= 16) { // "fmt "
			ParseFmtChunk(wavBytes, pos, chunkSize, ref info);
		} else if (chunkId == 0x74636166 && chunkSize >= 4) { // "fact"
			info.FactSampleCount = (int)BinaryAssetHelper.ReadUInt32(wavBytes, pos);
		} else if (chunkId == 0x61746164) { // "data"
			info.DataOffset = pos;
			info.DataLength = chunkSize;
		}
	}

	private static void ParseFmtChunk(byte[] wavBytes, int pos, int chunkSize, ref WavHeaderInfo info) {
		info.AudioFormat = BinaryAssetHelper.ReadUInt16(wavBytes, pos);
		info.Channels = BinaryAssetHelper.ReadUInt16(wavBytes, pos + 2);
		info.SampleRate = (int)BinaryAssetHelper.ReadUInt32(wavBytes, pos + 4);
		info.BlockAlign = BinaryAssetHelper.ReadUInt16(wavBytes, pos + 12);
		info.BitsPerSample = BinaryAssetHelper.ReadUInt16(wavBytes, pos + 14);
		if (info.AudioFormat == FormatExtensible && chunkSize >= 40) {
			info.AudioFormat = BinaryAssetHelper.ReadUInt16(wavBytes, pos + 24);
			if (info.AudioFormat == FormatImaAdpcm && chunkSize >= 42) {
				info.SamplesPerBlock = BinaryAssetHelper.ReadUInt16(wavBytes, pos + 40);
			}
		} else if (info.AudioFormat == FormatImaAdpcm && chunkSize >= 20) {
			info.SamplesPerBlock = BinaryAssetHelper.ReadUInt16(wavBytes, pos + 18);
		}
		info.FoundFmt = true;
	}

	private static float[] DecodePcm(byte[] data, int offset, int length, int bitsPerSample) {
		if (bitsPerSample is not (8 or 16 or 24)) {
			throw new FormatException($"Unsupported PCM bit depth {bitsPerSample}.");
		}
		int bytesPerSample = bitsPerSample / 8;

		int sampleCount = length / bytesPerSample;
		float[] output = new float[sampleCount];

		if (bytesPerSample == 1) {
			for (int i = 0; i < sampleCount; i++) {
				output[i] = (data[offset + i] - 128) / 128f;
			}
		} else if (bytesPerSample == 2) {
			for (int i = 0; i < sampleCount; i++) {
				short s = (short)(data[offset + i * 2] | (data[offset + i * 2 + 1] << 8));
				output[i] = s / 32768f;
			}
		} else {
			for (int i = 0; i < sampleCount; i++) {
				int b0 = data[offset + i * 3];
				int b1 = data[offset + i * 3 + 1];
				int b2 = (sbyte)data[offset + i * 3 + 2];
				int s = b0 | (b1 << 8) | (b2 << 16);
				output[i] = s / 8388608f;
			}
		}

		return output;
	}

	private static float[] DecodeImaAdpcm(byte[] data, WavHeaderInfo info) {
		int channels = info.Channels;
		int blockAlign = info.BlockAlign;
		if (channels is not (1 or 2)) {
			throw new FormatException($"Unsupported IMA-ADPCM channel count {channels}.");
		}
		if (blockAlign < channels * 4) {
			throw new FormatException($"Invalid IMA-ADPCM blockAlign {blockAlign}.");
		}

		int blockCount = info.DataLength / blockAlign;
		int samplesPerBlock = info.SamplesPerBlock > 0
			? info.SamplesPerBlock
			: ((blockAlign - 4 * channels) * 8) / (4 * channels) + 1;

		int totalFrames = ResolveImaTotalFrames(blockCount, samplesPerBlock, info.FactSampleCount);
		float[] output = new float[totalFrames * channels];
		int[] predictor = new int[channels];
		int[] stepIndex = new int[channels];
		int outFrame = 0;

		for (int b = 0; b < blockCount && outFrame < totalFrames; b++) {
			int blockPos = info.DataOffset + b * blockAlign;
			int blockEnd = blockPos + blockAlign;

			ReadImaBlockHeaders(data, blockPos, channels, predictor, stepIndex, output, outFrame);
			outFrame++;

			int cursor = blockPos + channels * 4;
			int blockFramesRemaining = Math.Min(samplesPerBlock - 1, totalFrames - outFrame);
			if (channels == 1) {
				outFrame = DecodeImaMonoBlock(data, cursor, blockEnd, blockFramesRemaining, predictor, stepIndex, output, outFrame);
			} else {
				outFrame = DecodeImaStereoBlock(data, cursor, blockEnd, blockFramesRemaining, predictor, stepIndex, output, outFrame);
			}
		}

		return output;
	}

	private static int ResolveImaTotalFrames(int blockCount, int samplesPerBlock, int factSampleCount) {
		int totalFrames = blockCount * samplesPerBlock;
		return factSampleCount > 0 && factSampleCount < totalFrames ? factSampleCount : totalFrames;
	}

	private static void ReadImaBlockHeaders(
		byte[] data,
		int blockPos,
		int channels,
		int[] predictor,
		int[] stepIndex,
		float[] output,
		int outFrame
	) {
		for (int ch = 0; ch < channels; ch++) {
			int hdr = blockPos + ch * 4;
			predictor[ch] = (short)(data[hdr] | (data[hdr + 1] << 8));
			stepIndex[ch] = Clamp(data[hdr + 2], 0, 88);
			output[outFrame * channels + ch] = predictor[ch] / 32768f;
		}
	}

	private static int DecodeImaMonoBlock(
		byte[] data,
		int cursor,
		int blockEnd,
		int remaining,
		int[] predictor,
		int[] stepIndex,
		float[] output,
		int outFrame
	) {
		while (remaining > 0 && cursor < blockEnd) {
			byte packed = data[cursor++];
			int lo = DecodeImaNibble(packed & 0x0F, ref predictor[0], ref stepIndex[0]);
			output[outFrame++] = lo / 32768f;
			remaining--;
			if (remaining > 0) {
				int hi = DecodeImaNibble((packed >> 4) & 0x0F, ref predictor[0], ref stepIndex[0]);
				output[outFrame++] = hi / 32768f;
				remaining--;
			}
		}
		return outFrame;
	}

	private static int DecodeImaStereoBlock(
		byte[] data,
		int cursor,
		int blockEnd,
		int remaining,
		int[] predictor,
		int[] stepIndex,
		float[] output,
		int outFrame
	) {
		// Stereo IMA-ADPCM interleaves 4-byte (8-sample) chunks per channel.
		while (remaining > 0 && cursor + 8 <= blockEnd) {
			int chunkFrames = Math.Min(8, remaining);
			DecodeImaStereoChannel(data, cursor, 0, chunkFrames, ref predictor[0], ref stepIndex[0], output, outFrame);
			DecodeImaStereoChannel(data, cursor + 4, 1, chunkFrames, ref predictor[1], ref stepIndex[1], output, outFrame);
			outFrame += chunkFrames;
			remaining -= chunkFrames;
			cursor += 8;
		}
		return outFrame;
	}

	private static void DecodeImaStereoChannel(
		byte[] data,
		int chPos,
		int channel,
		int chunkFrames,
		ref int predictor,
		ref int stepIndex,
		float[] output,
		int outFrame
	) {
		for (int s = 0; s < chunkFrames; s++) {
			byte packed = data[chPos + (s >> 1)];
			int nibble = (s & 1) == 0 ? (packed & 0x0F) : ((packed >> 4) & 0x0F);
			int decoded = DecodeImaNibble(nibble, ref predictor, ref stepIndex);
			output[(outFrame + s) * 2 + channel] = decoded / 32768f;
		}
	}

	private static int DecodeImaNibble(int nibble, ref int predictor, ref int stepIndex) {
		int step = ImaStepTable[stepIndex];
		int diff = step >> 3;
		if ((nibble & 1) != 0) diff += step >> 2;
		if ((nibble & 2) != 0) diff += step >> 1;
		if ((nibble & 4) != 0) diff += step;
		if ((nibble & 8) != 0) {
			predictor -= diff;
		} else {
			predictor += diff;
		}
		predictor = Clamp(predictor, -32768, 32767);
		stepIndex = Clamp(stepIndex + ImaIndexTable[nibble], 0, 88);
		return predictor;
	}

	private static int Clamp(int value, int min, int max) {
		if (value < min) return min;
		if (value > max) return max;
		return value;
	}
}
