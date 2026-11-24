using System;

namespace LastFleet.Mines
{
    /// <summary>
    /// The mines aboard a minelayer (designer: three fields per magazine). A field takes a fixed number
    /// of mines; the last field may come up short. Refilled in the hangar from the fleet's metal.
    /// </summary>
    public sealed class MineMagazine
    {
        public MineMagazine(int minesPerField, int fieldsPerMagazine)
        {
            if (minesPerField < 1 || fieldsPerMagazine < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(minesPerField), "A magazine holds at least one field of at least one mine.");
            }
            MinesPerField = minesPerField;
            Capacity = minesPerField * fieldsPerMagazine;
            Count = Capacity;
        }

        public int MinesPerField { get; }
        public int Capacity { get; }
        public int Count { get; private set; }
        public int Missing => Capacity - Count;
        public bool IsEmpty => Count == 0;

        /// <summary>Fields that can still be laid, the last one possibly short.</summary>
        public int FieldsLeft => (Count + MinesPerField - 1) / MinesPerField;

        /// <summary>Mines the next field gets: a full field, or what is left.</summary>
        public int NextFieldSize => Math.Min(MinesPerField, Count);

        public bool TryTake()
        {
            if (Count == 0)
            {
                return false;
            }
            Count--;
            return true;
        }

        /// <summary>Adds up to the given number of mines and returns how many fit.</summary>
        public int Refill(int mines)
        {
            if (mines < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(mines), "Cannot refill a negative number of mines.");
            }
            int added = Math.Min(mines, Missing);
            Count += added;
            return added;
        }
    }
}
