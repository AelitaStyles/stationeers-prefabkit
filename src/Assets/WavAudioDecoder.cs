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
/// Pure-C# synchronous RIFF/WAVE decoder supporting uncompressed PCM (8-bit, 16-bit, 24-bit)
/// and 4-bit Microsoft IMA-ADPCM (format tag <c>0x0011</c>, mono and stereo).
/// </summary>
internal static class WavAudioDecoder {
	private const ushort FormatPcm = 0x0001;
	private const ushort FormatImaAdpcm = 0x0011;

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

	/// <summary>Decodes a RIFF/WAVE byte buffer into normalised <c>[-1, 1]</c> float samples.</summary>
	public static WavAudioData Decode(byte[] wavBytes) {
		if (wavBytes == null || wavBytes.Length < 44) {
			throw new FormatException("WAV data is too short.");
		}
		if (ReadUInt32(wavBytes, 0) != 0x46464952 || ReadUInt32(wavBytes, 8) != 0x45564157) {
			throw new FormatException("Invalid RIFF/WAVE header.");
		}

		ushort audioFormat = 0;
		int channels = 0;
		int sampleRate = 0;
		int blockAlign = 0;
		int bitsPerSample = 0;
		int samplesPerBlock = 0;
		bool foundFmt = false;

		int dataOffset = -1;
		int dataLength = 0;
		int factSampleCount = -1;

		int pos = 12;
		while (pos + 8 <= wavBytes.Length) {
			uint chunkId = ReadUInt32(wavBytes, pos);
			int chunkSize = (int)ReadUInt32(wavBytes, pos + 4);
			pos += 8;
			if (chunkSize < 0 || pos + chunkSize > wavBytes.Length) {
				chunkSize = Math.Max(0, wavBytes.Length - pos);
			}

			if (chunkId == 0x20746D66 && chunkSize >= 16) { // "fmt "
				audioFormat = ReadUInt16(wavBytes, pos);
				channels = ReadUInt16(wavBytes, pos + 2);
				sampleRate = (int)ReadUInt32(wavBytes, pos + 4);
				blockAlign = ReadUInt16(wavBytes, pos + 12);
				bitsPerSample = ReadUInt16(wavBytes, pos + 14);
				if (audioFormat == FormatImaAdpcm && chunkSize >= 20) {
					samplesPerBlock = ReadUInt16(wavBytes, pos + 18);
				}
				foundFmt = true;
			} else if (chunkId == 0x74636166 && chunkSize >= 4) { // "fact"
				factSampleCount = (int)ReadUInt32(wavBytes, pos);
			} else if (chunkId == 0x61746164) { // "data"
				dataOffset = pos;
				dataLength = chunkSize;
			}

			pos += chunkSize + (chunkSize & 1);
		}

		if (!foundFmt || dataOffset < 0 || channels <= 0 || sampleRate <= 0) {
			throw new FormatException("WAV file is missing required fmt or data chunks.");
		}

		float[] samples = audioFormat switch {
			FormatPcm => DecodePcm(wavBytes, dataOffset, dataLength, bitsPerSample),
			FormatImaAdpcm => DecodeImaAdpcm(wavBytes, dataOffset, dataLength, channels, blockAlign, samplesPerBlock, factSampleCount),
			_ => throw new FormatException($"Unsupported WAV audio format 0x{audioFormat:X4}.")
		};

		return new WavAudioData {
			Samples = samples,
			Channels = channels,
			SampleRate = sampleRate
		};
	}

	private static float[] DecodePcm(byte[] data, int offset, int length, int bitsPerSample) {
		int bytesPerSample = bitsPerSample / 8;
		if (bytesPerSample is not (1 or 2 or 3)) {
			throw new FormatException($"Unsupported PCM bit depth {bitsPerSample}.");
		}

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

	private static float[] DecodeImaAdpcm(
		byte[] data,
		int offset,
		int length,
		int channels,
		int blockAlign,
		int samplesPerBlock,
		int factSampleCount
	) {
		if (channels is not (1 or 2)) {
			throw new FormatException($"Unsupported IMA-ADPCM channel count {channels}.");
		}
		if (blockAlign < channels * 4) {
			throw new FormatException($"Invalid IMA-ADPCM blockAlign {blockAlign}.");
		}

		int blockCount = length / blockAlign;
		if (samplesPerBlock <= 0) {
			samplesPerBlock = ((blockAlign - 4 * channels) * 8) / (4 * channels) + 1;
		}

		int totalFrames = blockCount * samplesPerBlock;
		if (factSampleCount > 0 && factSampleCount < totalFrames) {
			totalFrames = factSampleCount;
		}

		float[] output = new float[totalFrames * channels];
		int outFrame = 0;

		for (int b = 0; b < blockCount && outFrame < totalFrames; b++) {
			int blockPos = offset + b * blockAlign;
			int blockEnd = blockPos + blockAlign;

			int[] predictor = new int[channels];
			int[] stepIndex = new int[channels];
			for (int ch = 0; ch < channels; ch++) {
				int hdr = blockPos + ch * 4;
				predictor[ch] = (short)(data[hdr] | (data[hdr + 1] << 8));
				stepIndex[ch] = Clamp(data[hdr + 2], 0, 88);
				output[outFrame * channels + ch] = predictor[ch] / 32768f;
			}
			outFrame++;

			int cursor = blockPos + channels * 4;
			int blockFramesRemaining = Math.Min(samplesPerBlock - 1, totalFrames - outFrame);

			if (channels == 1) {
				while (blockFramesRemaining > 0 && cursor < blockEnd) {
					byte packed = data[cursor++];
					int lo = DecodeImaNibble(packed & 0x0F, ref predictor[0], ref stepIndex[0]);
					output[outFrame++] = lo / 32768f;
					blockFramesRemaining--;
					if (blockFramesRemaining > 0) {
						int hi = DecodeImaNibble((packed >> 4) & 0x0F, ref predictor[0], ref stepIndex[0]);
						output[outFrame++] = hi / 32768f;
						blockFramesRemaining--;
					}
				}
			} else {
				// Stereo IMA-ADPCM interleaves 4-byte (8-sample) chunks per channel.
				while (blockFramesRemaining > 0 && cursor + 8 <= blockEnd) {
					int chunkFrames = Math.Min(8, blockFramesRemaining);
					for (int ch = 0; ch < 2; ch++) {
						int chPos = cursor + ch * 4;
						for (int s = 0; s < chunkFrames; s++) {
							byte packed = data[chPos + (s >> 1)];
							int nibble = (s & 1) == 0 ? (packed & 0x0F) : ((packed >> 4) & 0x0F);
							int decoded = DecodeImaNibble(nibble, ref predictor[ch], ref stepIndex[ch]);
							output[(outFrame + s) * 2 + ch] = decoded / 32768f;
						}
					}
					outFrame += chunkFrames;
					blockFramesRemaining -= chunkFrames;
					cursor += 8;
				}
			}
		}

		return output;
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

	private static int Clamp(int value, int min, int max) =>
		value < min ? min : (value > max ? max : value);

	private static ushort ReadUInt16(byte[] data, int offset) =>
		(ushort)(data[offset] | (data[offset + 1] << 8));

	private static uint ReadUInt32(byte[] data, int offset) =>
		(uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
}
