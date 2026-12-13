using System;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class BroadcastGame {
    bool printingLoop, cancelLoop;
    int loopFrame, loopFrames;
    const float LoopSeconds = 4f;

    void ExportLoop(ShotCard card) {
        if (printingLoop || card == null || record == null) return;
        StartCoroutine(PrintLoop(card));
    }

    IEnumerator PrintLoop(ShotCard card) {
        var tape = record;
        float originalTime = t;
        float end = tape.end > tape.start ? tape.end : Incident.Duration;
        float begin = Mathf.Clamp(card.time - LoopSeconds * .5f, tape.start, Mathf.Max(tape.start, end - LoopSeconds));
        int rate = tape.era == 1 ? 10 : 9;
        loopFrames = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(LoopSeconds, end - begin) * rate));
        int width = 320, height = Mathf.RoundToInt(width / (tape.era == 0 ? 1.37f : 1.33333f));
        printingLoop = true; cancelLoop = false; loopFrame = 0;
        PlayTape(tape, begin); sound.Pause(true);
        var afterRender = new WaitForEndOfFrame();
        try {
            using (var film = new AnimatedPrint(width, height, loopFrames, rate)) {
                for (loopFrame = 0; loopFrame < loopFrames && !cancelLoop; loopFrame++) {
                    t = begin + (float)loopFrame / rate;
                    world.Evaluate(t); SampleReplay(); stateDirty = true; CameraPose();
                    yield return afterRender;
                    if (!AppendExposure(film, width, height)) yield break;
                    // Give the presentation camera a complete new frame before the next exposure.
                    yield return null;
                }
                if (!cancelLoop) {
                    try { SaveMedia(film.Finish(), MediaName(card, ".png"), "image/apng", "Loop"); }
                    catch (Exception) { ExportNotice("The loop could not be saved"); }
                }
            }
        } finally {
            printingLoop = false; t = originalTime; room = Room.Contact; paused = false;
            sound.Pause(false); sound.StopCues(); sound.Bed(true); world.Live(false);
        }
    }

    bool AppendExposure(AnimatedPrint film, int width, int height) {
        Texture2D frame = null;
        try {
            frame = ReadPrint(width, height, Gate(), true);
            if (shutter > .35f) {
                var black = new Color32[width * height];
                frame.SetPixels32(black); frame.Apply(false);
            }
            film.Append(frame.EncodeToPNG()); return true;
        } catch (Exception e) {
            Debug.LogWarning("Press loop exposure: " + e.Message);
            ExportNotice("The loop could not be printed"); return false;
        } finally { if (frame) Destroy(frame); }
    }

    void PrintProgress() {
        float w = DeskWidth, h = DeskHeight;
        Block(new Rect(0, 0, w, h), ink); Station(Left, 34);
        float x = w * .5f - 220, y = h * .5f - 80;
        Label(x, y, 440, 61, "PRINTING YOUR LOOP", 48, paper, false, TextAnchor.MiddleCenter);
        float progress = Mathf.Clamp01((float)loopFrame / loopFrames);
        Block(new Rect(x, y + 78, 440, 4), rule); Block(new Rect(x, y + 78, progress * 440, 4), red);
        Label(x, y + 99, 440, 35, "4 SEC   /   SILENT ANIMATED PRINT", 16, amber, true, TextAnchor.MiddleCenter);
        if (Button(new Rect(x + 143, y + 150, 154, 48), "CANCEL", false, false, 14)) cancelLoop = true;
    }
}

// An APNG keeps the camera's full RGB image. Each Unity PNG supplies one independently
// compressed exposure. Reuse its IDAT stream and write the animation's sequence numbers.
sealed class AnimatedPrint : IDisposable {
    readonly MemoryStream data = new MemoryStream();
    readonly int width, height, count, rate;
    uint sequence;
    int written;
    static readonly uint[] crcTable = CrcTable();
    public AnimatedPrint(int width, int height, int count, int rate) {
        this.width = width; this.height = height; this.count = count; this.rate = rate;
    }
    static uint[] CrcTable() {
        var table = new uint[256];
        for (uint n = 0; n < table.Length; n++) {
            uint c = n;
            for (int bit = 0; bit < 8; bit++) c = (c & 1) == 0 ? c >> 1 : 0xedb88320u ^ (c >> 1);
            table[n] = c;
        }
        return table;
    }
    static void Put(byte[] b, int i, uint n) {
        b[i] = (byte)(n >> 24); b[i+1] = (byte)(n >> 16); b[i+2] = (byte)(n >> 8); b[i+3] = (byte)n;
    }
    static int Get(byte[] b, int i) => (b[i]<<24) | (b[i+1]<<16) | (b[i+2]<<8) | b[i+3];
    void Chunk(string type, byte[] body, int start, int length) {
        var header = new byte[8]; Put(header, 0, (uint)length);
        for (int i = 0; i < 4; i++) header[4+i] = (byte)type[i];
        data.Write(header, 0, 8); data.Write(body, start, length);
        uint crc = 0xffffffff;
        for (int i = 4; i < 8; i++) crc = crcTable[(crc ^ header[i]) & 255] ^ (crc >> 8);
        for (int i = start; i < start + length; i++) crc = crcTable[(crc ^ body[i]) & 255] ^ (crc >> 8);
        Put(header, 0, ~crc); data.Write(header, 0, 4);
    }
    public void Append(byte[] png) {
        if (written == 0) {
            data.Write(png, 0, 33);
            var animation = new byte[8]; Put(animation, 0, (uint)count); Chunk("acTL", animation, 0, 8);
        }
        var control = new byte[26]; Put(control, 0, sequence++); Put(control, 4, (uint)width); Put(control, 8, (uint)height);
        control[21] = 1; control[23] = (byte)rate; Chunk("fcTL", control, 0, control.Length);
        for (int i = 8; i + 12 <= png.Length;) {
            int size = Get(png, i);
            if (size < 0 || size > png.Length-i-12) throw new InvalidDataException("Incomplete exposure");
            if (Get(png, i + 4) == 0x49444154) {
                if (written == 0) Chunk("IDAT", png, i + 8, size);
                else {
                    var frame = new byte[size + 4]; Put(frame, 0, sequence++);
                    Buffer.BlockCopy(png, i + 8, frame, 4, size); Chunk("fdAT", frame, 0, frame.Length);
                }
            }
            i += size + 12;
        }
        written++;
    }
    public byte[] Finish() {
        if (written != count) throw new InvalidDataException("Incomplete loop");
        Chunk("IEND", Array.Empty<byte>(), 0, 0); return data.ToArray();
    }
    public void Dispose() => data.Dispose();
}
