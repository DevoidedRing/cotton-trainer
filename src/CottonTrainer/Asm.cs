using System;
using System.Collections.Generic;

namespace CottonTrainer
{
    public class Asm
    {
        readonly List<byte> b = new List<byte>();
        readonly Dictionary<string, int> labels = new Dictionary<string, int>();
        readonly List<KeyValuePair<int, string>> fixups = new List<KeyValuePair<int, string>>();

        public Asm Raw(params byte[] bytes) { b.AddRange(bytes); return this; }
        public Asm Imm64(long v) { b.AddRange(BitConverter.GetBytes(v)); return this; }

        public Asm PushRax() { return Raw(0x50); }
        public Asm PopRax() { return Raw(0x58); }
        public Asm MovRaxImm(long v) { Raw(0x48, 0xB8); return Imm64(v); }
        public Asm MovRaxDerefRax() { return Raw(0x48, 0x8B, 0x00); }
        public Asm MovDerefRaxRdi() { return Raw(0x48, 0x89, 0x38); }
        public Asm TestRaxRax() { return Raw(0x48, 0x85, 0xC0); }
        public Asm CmpRaxR15(int disp) { Raw(0x49, 0x3B, 0x87); return Raw(BitConverter.GetBytes(disp)); }
        public Asm CmpRaxRbx(byte disp) { return Raw(0x48, 0x3B, 0x43, disp); }
        public Asm CmpDwordRaxZero() { return Raw(0x83, 0x38, 0x00); }
        public Asm MulssXmm6Rax() { return Raw(0xF3, 0x0F, 0x59, 0x30); }
        public Asm AddssXmm1Rax() { return Raw(0xF3, 0x0F, 0x58, 0x08); }
        public Asm MovssRaxDispXmm1(byte disp) { return Raw(0xF3, 0x0F, 0x11, 0x48, disp); }
        public Asm MovssRbxXmm8(byte disp) { return Raw(0xF3, 0x44, 0x0F, 0x11, 0x43, disp); }

        public Asm JmpAbs(long target) { Raw(0xFF, 0x25, 0, 0, 0, 0); return Imm64(target); }
        public Asm MovRdxImm(long v) { Raw(0x48, 0xBA); return Imm64(v); }
        public Asm MovssXmm6Rax() { return Raw(0xF3, 0x0F, 0x10, 0x30); }
        public Asm ComissXmm6Rax() { return Raw(0x0F, 0x2F, 0x30); }
        public Asm Jbe(string t) { return Jcc(0x76, t); }
        public Asm Jle(string t) { return Jcc(0x7E, t); }
        public Asm MeterSetMaxMinus()
        {
            return Raw(0x48, 0x83, 0xEC, 0x10)
                  .Raw(0x0F, 0x11, 0x04, 0x24)
                  .Raw(0x41, 0x0F, 0x28, 0xC0)
                  .Raw(0xF3, 0x0F, 0x5C, 0x00)
                  .Raw(0xF3, 0x0F, 0x11, 0x43, 0x28)
                  .Raw(0x0F, 0x10, 0x04, 0x24)
                  .Raw(0x48, 0x83, 0xC4, 0x10);
        }

        public Asm Label(string name) { labels[name] = b.Count; return this; }
        Asm Jcc(byte op, string target) { b.Add(op); fixups.Add(new KeyValuePair<int, string>(b.Count, target)); b.Add(0); return this; }
        public Asm Je(string t) { return Jcc(0x74, t); }
        public Asm Jne(string t) { return Jcc(0x75, t); }
        public Asm Jmp(string t) { return Jcc(0xEB, t); }
        public Asm Jb(string t) { return Jcc(0x72, t); }
        public Asm Jae(string t) { return Jcc(0x73, t); }

        readonly List<KeyValuePair<int, string>> fixups32 = new List<KeyValuePair<int, string>>();
        Asm Jcc32(byte[] op, string target) { b.AddRange(op); fixups32.Add(new KeyValuePair<int, string>(b.Count, target)); b.AddRange(new byte[4]); return this; }
        public Asm JeFar(string t) { return Jcc32(new byte[] { 0x0F, 0x84 }, t); }
        public Asm JneFar(string t) { return Jcc32(new byte[] { 0x0F, 0x85 }, t); }
        public Asm JmpFar(string t) { return Jcc32(new byte[] { 0xE9 }, t); }
        public Asm JleFar(string t) { return Jcc32(new byte[] { 0x0F, 0x8E }, t); }

        public byte[] Build()
        {
            byte[] r = b.ToArray();
            foreach (KeyValuePair<int, string> f in fixups)
            {
                if (!labels.ContainsKey(f.Value)) throw new Exception("missing label " + f.Value);
                int rel = labels[f.Value] - (f.Key + 1);
                if (rel < -128 || rel > 127) throw new Exception("jump too far to " + f.Value);
                r[f.Key] = (byte)(sbyte)rel;
            }
            foreach (KeyValuePair<int, string> f in fixups32)
            {
                if (!labels.ContainsKey(f.Value)) throw new Exception("missing label " + f.Value);
                int rel = labels[f.Value] - (f.Key + 4);
                Array.Copy(BitConverter.GetBytes(rel), 0, r, f.Key, 4);
            }
            return r;
        }
    }
}
