using System;
using System.Collections.Generic;

namespace FamilyPortrait.Combat
{
    // One bit per existing pickup. A tap (Delay or Octaver) captures its input, not its own output.
    [Flags]
    internal enum Pedal : ushort
    {
        None = 0, Distortion = 1, Fuzz = 2, Overdrive = 4, Mute = 8, Chorus = 16,
        Feedback = 32, Delay = 64, Octaver = 128, Resonance = 256
    }

    internal readonly struct PedalSignal
    {
        internal readonly Pedal Stages;
        internal readonly bool ClippedFuzz, SharedDetune, ChargedPierce, BankLink, GatedFuzz;

        internal bool Has(Pedal pedal) => (Stages & pedal) != 0;

        internal PedalSignal(PedalSignal input, Pedal stage)
        {
            Stages = input.Stages | stage;
            ClippedFuzz = input.ClippedFuzz || stage == Pedal.Distortion && input.Has(Pedal.Fuzz);
            SharedDetune = input.SharedDetune || stage == Pedal.Chorus && input.Has(Pedal.Fuzz);
            ChargedPierce = input.ChargedPierce || stage == Pedal.Distortion && input.Has(Pedal.Overdrive);
            BankLink = input.BankLink || stage == Pedal.Resonance && input.Has(Pedal.Feedback);
            GatedFuzz = input.GatedFuzz || stage == Pedal.Mute && input.Has(Pedal.Fuzz);
        }

        internal float Detune => (ClippedFuzz ? .55f : 1f) * (GatedFuzz ? .48f : 1f);
    }

    // Only the two taps can add voices. Neither calls the board recursively.
    internal sealed class PedalBoard
    {
        private readonly List<string> slots = new(9);
        internal IReadOnlyList<string> Slots => slots;
        internal PedalSignal Main { get; private set; }
        internal PedalSignal Echo { get; private set; }
        internal PedalSignal Bass { get; private set; }

        internal static string Title(string id) => Stage(id) switch
        {
            Pedal.Distortion => "Искажение", Pedal.Fuzz => "Фузз", Pedal.Chorus => "Хор",
            Pedal.Overdrive => "Перегруз", Pedal.Delay => "Эхо", Pedal.Feedback => "Обратная связь",
            Pedal.Octaver => "Октавер", Pedal.Resonance => "Резонанс", Pedal.Mute => "Мьют", _ => ""
        };

        internal static Pedal Stage(string id) => id switch
        {
            RunItemLoadout.Distortion => Pedal.Distortion, RunItemLoadout.Fuzz => Pedal.Fuzz,
            RunItemLoadout.Chorus => Pedal.Chorus, RunItemLoadout.Overdrive => Pedal.Overdrive,
            RunItemLoadout.Delay => Pedal.Delay, RunItemLoadout.Feedback => Pedal.Feedback,
            RunItemLoadout.Octaver => Pedal.Octaver, RunItemLoadout.Resonance => Pedal.Resonance,
            RunItemLoadout.Mute => Pedal.Mute, _ => Pedal.None
        };

        internal void Add(string id)
        {
            if (Stage(id) == Pedal.None) return;
            slots.Add(id);
            Connect();
        }

        internal void Remove(string id)
        {
            if (slots.Remove(id)) Connect();
        }

        internal void Clear()
        {
            slots.Clear();
            Connect();
        }

        internal bool Swap(int a, int b)
        {
            if (a == b || (uint)a >= slots.Count || (uint)b >= slots.Count) return false;
            (slots[a], slots[b]) = (slots[b], slots[a]);
            Connect();
            return true;
        }

        private void Connect()
        {
            Main = Echo = Bass = default;
            foreach (string id in slots)
            {
                Pedal stage = Stage(id);
                if (stage == Pedal.Delay) Echo = Main;
                if (stage == Pedal.Octaver) Bass = Main;
                Main = new PedalSignal(Main, stage);
            }
        }

        // Keep the existing save format. Only the relative order of pedal IDs is meaningful.
        // Never introduce a mid-fight pickup into the last safe checkpoint.
        internal bool WriteOrder(string[] items)
        {
            if (items == null) return false;
            int count = 0;
            foreach (string id in items)
            {
                if (Stage(id) == Pedal.None) continue;
                if (!slots.Contains(id)) return false;
                ++count;
            }
            if (count != slots.Count) return false;
            int index = 0;
            for (int i = 0; i < items.Length; i++)
                if (Stage(items[i]) != Pedal.None)
                    items[i] = slots[index++];
            return true;
        }
    }

    internal readonly struct PedalVoice
    {
        internal readonly PedalSignal Signal;
        internal readonly bool IsEcho, StrongClip;
        internal readonly int Side;
        internal PedalVoice(PedalSignal signal, bool echo, bool charged, int side)
        {
            Signal = signal;
            Side = side;
            IsEcho = echo;
            StrongClip = charged && signal.ChargedPierce;
        }
    }
}
