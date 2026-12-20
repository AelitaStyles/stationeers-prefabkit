// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using System.Text;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class WavAudioDecoderTests {
	[Fact]
	public void Decode_Pcm16Mono_ReturnsExpectedSamples() {
		short[] pcm = { 0, 16384, -16384, 32767 };
		byte[] wav = BuildPcm16Wav(pcm, channels: 1, sampleRate: 44100);

		WavAudioData decoded = WavAudioDecoder.Decode(wav);

		Assert.Equal(1, decoded.Channels);
		Assert.Equal(44100, decoded.SampleRate);
		Assert.Equal(4, decoded.Samples.Length);
		Assert.Equal(0f, decoded.Samples[0], 4);
		Assert.Equal(0.5f, decoded.Samples[1], 4);
		Assert.Equal(-0.5f, decoded.Samples[2], 4);
		Assert.InRange(decoded.Samples[3], 0.999f, 1.0f);
	}

	[Fact]
	public void Decode_ImaAdpcmMono_DecodesPredictorAndNibbles() {
		// 1 block, mono, blockAlign = 8 (4-byte header + 4 data bytes = 1 + 8 = 9 samples).
		// Header: predictor = 1000, stepIndex = 0, reserved = 0.
		// Nibbles: all 0x00 -> small positive steps from stepIndex 0.
		byte[] block = new byte[8];
		block[0] = unchecked((byte)(1000 & 0xFF));
		block[1] = unchecked((byte)((1000 >> 8) & 0xFF));
		block[2] = 0; // stepIndex
		block[3] = 0;

		byte[] wav = BuildImaAdpcmWav(block, channels: 1, sampleRate: 22050, blockAlign: 8, samplesPerBlock: 9, factSamples: 9);

		WavAudioData decoded = WavAudioDecoder.Decode(wav);

		Assert.Equal(1, decoded.Channels);
		Assert.Equal(22050, decoded.SampleRate);
		Assert.Equal(9, decoded.Samples.Length);
		Assert.Equal(1000f / 32768f, decoded.Samples[0], 5);
		Assert.Equal(decoded.Samples[0], decoded.Samples[1], 5); // nibble 0 at stepIndex 0: diff = 7 >> 3 = 0
	}

	[Fact]
	public void Decode_ImaAdpcmStereo_InterleavesChannelsProperly() {
		// 1 block, stereo, blockAlign = 16 (8-byte header + 8 bytes = 1 + 8 = 9 frames = 18 samples).
		// Left predictor = 8192, Right predictor = -8192.
		byte[] block = new byte[16];
		BitConverter.GetBytes((short)8192).CopyTo(block, 0);
		BitConverter.GetBytes((short)-8192).CopyTo(block, 4);

		byte[] wav = BuildImaAdpcmWav(block, channels: 2, sampleRate: 44100, blockAlign: 16, samplesPerBlock: 9, factSamples: 9);

		WavAudioData decoded = WavAudioDecoder.Decode(wav);

		Assert.Equal(2, decoded.Channels);
		Assert.Equal(18, decoded.Samples.Length);
		Assert.Equal(0.25f, decoded.Samples[0], 5);
		Assert.Equal(-0.25f, decoded.Samples[1], 5);
	}

	[Fact]
	public void Decode_InvalidHeader_ThrowsFormatException() {
		Assert.Throws<FormatException>(() => WavAudioDecoder.Decode(new byte[64]));
	}

	[Fact]
	public void Decode_ExtensibleImaAdpcmStereo_UnwrapsSubFormatAndDecodes() {
		byte[] block = new byte[16];
		BitConverter.GetBytes((short)8192).CopyTo(block, 0);
		BitConverter.GetBytes((short)-8192).CopyTo(block, 4);

		byte[] wav = BuildExtensibleImaAdpcmWav(block, channels: 2, sampleRate: 96000, blockAlign: 16, samplesPerBlock: 9, factSamples: 9);

		WavAudioData decoded = WavAudioDecoder.Decode(wav);

		Assert.Equal(2, decoded.Channels);
		Assert.Equal(96000, decoded.SampleRate);
		Assert.Equal(18, decoded.Samples.Length);
		Assert.Equal(0.25f, decoded.Samples[0], 5);
		Assert.Equal(-0.25f, decoded.Samples[1], 5);
	}

	[Fact]
	public void Decode_OversizedDataChunkLength_ClampsWithoutSignedOverflow() {
		short[] pcm = { 0, 16384 };
		byte[] wav = BuildPcm16Wav(pcm, channels: 1, sampleRate: 44100);
		// Patch the "data" chunk size (offset 40) to 0x7FFFFFF0, which previously overflowed dataStart + chunkSize.
		BitConverter.GetBytes(0x7FFFFFF0u).CopyTo(wav, 40);

		WavAudioData decoded = WavAudioDecoder.Decode(wav);

		Assert.Equal(2, decoded.Samples.Length);
		Assert.Equal(0f, decoded.Samples[0], 4);
		Assert.Equal(0.5f, decoded.Samples[1], 4);
	}

	private static byte[] BuildPcm16Wav(short[] samples, int channels, int sampleRate) {
		int dataBytes = samples.Length * 2;
		using MemoryStream ms = new();
		using BinaryWriter bw = new(ms);
		bw.Write(Encoding.ASCII.GetBytes("RIFF"));
		bw.Write(36 + dataBytes);
		bw.Write(Encoding.ASCII.GetBytes("WAVE"));
		bw.Write(Encoding.ASCII.GetBytes("fmt "));
		bw.Write(16);
		bw.Write((ushort)1); // PCM
		bw.Write((ushort)channels);
		bw.Write(sampleRate);
		bw.Write(sampleRate * channels * 2);
		bw.Write((ushort)(channels * 2));
		bw.Write((ushort)16);
		bw.Write(Encoding.ASCII.GetBytes("data"));
		bw.Write(dataBytes);
		for (int i = 0; i < samples.Length; i++) {
			bw.Write(samples[i]);
		}
		return ms.ToArray();
	}

	private static byte[] BuildImaAdpcmWav(
		byte[] blockData,
		int channels,
		int sampleRate,
		int blockAlign,
		int samplesPerBlock,
		int factSamples
	) {
		using MemoryStream ms = new();
		using BinaryWriter bw = new(ms);
		int riffSize = 4 + (8 + 20) + (8 + 4) + (8 + blockData.Length);
		bw.Write(Encoding.ASCII.GetBytes("RIFF"));
		bw.Write(riffSize);
		bw.Write(Encoding.ASCII.GetBytes("WAVE"));
		bw.Write(Encoding.ASCII.GetBytes("fmt "));
		bw.Write(20);
		bw.Write((ushort)0x0011); // IMA-ADPCM
		bw.Write((ushort)channels);
		bw.Write(sampleRate);
		bw.Write(sampleRate * blockAlign / samplesPerBlock);
		bw.Write((ushort)blockAlign);
		bw.Write((ushort)4);
		bw.Write((ushort)2); // cbSize
		bw.Write((ushort)samplesPerBlock);
		bw.Write(Encoding.ASCII.GetBytes("fact"));
		bw.Write(4);
		bw.Write(factSamples);
		bw.Write(Encoding.ASCII.GetBytes("data"));
		bw.Write(blockData.Length);
		bw.Write(blockData);
		return ms.ToArray();
	}

	private static byte[] BuildExtensibleImaAdpcmWav(
		byte[] blockData,
		int channels,
		int sampleRate,
		int blockAlign,
		int samplesPerBlock,
		int factSamples
	) {
		using MemoryStream ms = new();
		using BinaryWriter bw = new(ms);
		int riffSize = 4 + (8 + 42) + (8 + 4) + (8 + blockData.Length);
		bw.Write(Encoding.ASCII.GetBytes("RIFF"));
		bw.Write(riffSize);
		bw.Write(Encoding.ASCII.GetBytes("WAVE"));
		bw.Write(Encoding.ASCII.GetBytes("fmt "));
		bw.Write(42);
		bw.Write((ushort)0xFFFE); // WAVE_FORMAT_EXTENSIBLE
		bw.Write((ushort)channels);
		bw.Write(sampleRate);
		bw.Write(sampleRate * blockAlign / samplesPerBlock);
		bw.Write((ushort)blockAlign);
		bw.Write((ushort)4);
		bw.Write((ushort)24); // cbSize (22 extensible + 2 extra samplesPerBlock)
		bw.Write((ushort)4); // wValidBitsPerSample
		bw.Write(0x00000003u); // dwChannelMask (L+R)
		bw.Write((ushort)0x0011); // SubFormat tag: IMA-ADPCM
		bw.Write(new byte[] { 0x00, 0x00, 0x00, 0x00, 0x10, 0x00, 0x80, 0x00, 0x00, 0xAA, 0x00, 0x38, 0x9B, 0x71 });
		bw.Write((ushort)samplesPerBlock);
		bw.Write(Encoding.ASCII.GetBytes("fact"));
		bw.Write(4);
		bw.Write(factSamples);
		bw.Write(Encoding.ASCII.GetBytes("data"));
		bw.Write(blockData.Length);
		bw.Write(blockData);
		return ms.ToArray();
	}
}
